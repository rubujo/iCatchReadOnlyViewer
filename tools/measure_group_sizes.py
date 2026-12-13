#!/usr/bin/env python3
"""唯讀量測 iCatch 硬碟上「封包群組」的大小分布，並估算全碟掃描的重疊視窗會漏掉多少。

用途：確認 README 所述「全碟掃描 16 MiB 步進、18 MiB 緩衝區」的限制，在你的實機資料上是否真的會發生。
全碟掃描只會收錄「起點在該 16 MiB 區塊內、且結尾不超過該區塊起點 + 18 MiB」的群組；
本指令碼逐一量測每個群組，統計有多少群組、多少個小時會因此被漏掉。

只讀取、不寫入來源。可用於映像檔（.img）、Linux 區塊裝置（/dev/sdX）或 Windows 實體磁碟（\\\\.\\PhysicalDriveN，需系統管理員）。

用法：
    python3 measure_group_sizes.py <來源> [--limit-gib N] [--tsv 輸出.tsv]

    --limit-gib N   只掃描前 N GiB（先抽樣看看，可大幅縮短時間）
    --tsv 路徑      另外輸出「會被漏掉的群組」清單（起點、大小、小時）
"""
import argparse
import datetime as dt
import os
import stat
import struct
import subprocess
import sys

MIB = 1 << 20
MAGIC = b"\x34\x12\x00\x00"
ANNEX = b"\x00\x00\x00\x01"
STEP = 16 * MIB          # 與程式相同：全碟掃描步進
WINDOW = 18 * MIB        # 與程式相同：每次讀取的緩衝區長度
READ = 16 * MIB          # 本指令碼每次讀取長度（需為磁區倍數）
MAX_GROUP = 256 * MIB    # 超過此大小視為誤判，不當成群組
ZONE = dt.timezone(dt.timedelta(hours=8))
BUCKETS = [(0.25, "<= 0.25 MiB"), (0.5, "<= 0.5 MiB"), (1, "<= 1 MiB"), (2, "<= 2 MiB"),
           (4, "<= 4 MiB"), (8, "<= 8 MiB"), (16, "<= 16 MiB"), (1e9, "> 16 MiB")]


def require_readonly(path):
    """Linux 區塊裝置必須是唯讀（blockdev --getro = 1）才執行，與 gen_candidates_tsv.py 一致。"""
    if os.name != "posix":
        return
    try:
        if stat.S_ISBLK(os.stat(path).st_mode):
            ro = subprocess.check_output(["blockdev", "--getro", path]).strip()
            if ro != b"1":
                raise SystemExit(f"拒絕執行：{path} 不是唯讀 (RO=1)，請先執行 blockdev --setro {path}")
    except FileNotFoundError:
        pass


def plausible_first_record(buf, p):
    """群組標頭（288 位元組）之後第一筆記錄的標頭需合理，降低隨機位元組誤判。"""
    if p + 332 + 4 > len(buf):
        return True  # 資料不足以判斷，交給呼叫端稍後重試
    cam, _w, _h, _fps, _lo, _hi, ch, _x, ln, pad = struct.unpack_from("<10I", buf, p + 292)
    if ln == 0 or ln > pad or pad > ln + 3 or cam >= 32:
        return False
    if ch in (2, 3):
        return buf[p + 332:p + 336] == ANNEX
    return ch in (128, 129)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("source")
    ap.add_argument("--limit-gib", type=float, default=0)
    ap.add_argument("--tsv", default="")
    a = ap.parse_args()
    require_readonly(a.source)
    limit = int(a.limit_gib * (1 << 30)) if a.limit_gib > 0 else 0

    sizes_hist = [0] * len(BUCKETS)
    total = 0
    biggest = []           # (size, abs_start, hour)
    hours = {}             # hour -> [groups, lost]
    lost_rows = []
    truncated = 0
    maxsize = 0

    with open(a.source, "rb", buffering=0) as f:
        buf = b""
        base = 0           # buf[0] 在來源中的絕對位移
        eof = False
        last_report = -1
        while not eof:
            chunk = f.read(READ)
            if not chunk:
                eof = True
            buf += chunk
            cur = 0
            while True:
                p = buf.find(MAGIC, cur)
                if p < 0:
                    cur = max(cur, len(buf) - 3)
                    break
                if p + 337 > len(buf):
                    if eof:
                        cur = len(buf)
                    else:
                        cur = p
                    break
                ts, tz, _, sz = struct.unpack_from("<IiII", buf, p + 12)
                glen = 288 + sz
                ok = (1_500_000_000 <= ts <= 2_100_000_000 and tz % 900 == 0
                      and -43200 <= tz <= 50400 and 332 <= glen <= MAX_GROUP
                      and plausible_first_record(buf, p))
                if not ok:
                    cur = p + 4
                    continue
                if p + glen > len(buf):
                    if not eof:
                        cur = p      # 還沒讀完整個群組，保留並讀下一段
                        break
                    truncated += 1
                    cur = len(buf)
                    break
                start = base + p
                end = start + glen
                hour = ts - ts % 3600
                total += 1
                maxsize = max(maxsize, glen)
                mib = glen / MIB
                for i, (lim, _name) in enumerate(BUCKETS):
                    if mib <= lim:
                        sizes_hist[i] += 1
                        break
                h = hours.setdefault(hour, [0, 0])
                h[0] += 1
                # 與程式一致：起點所在 16 MiB 區塊的緩衝區終點 = 區塊起點 + 18 MiB
                if end > (start // STEP) * STEP + WINDOW:
                    h[1] += 1
                    lost_rows.append((start, glen, hour))
                biggest.append((glen, start, hour))
                if len(biggest) > 400:
                    biggest.sort(reverse=True)
                    del biggest[20:]
                cur = p + glen
            buf = buf[cur:]
            base += cur
            if limit and base >= limit:
                break
            if base // (1 << 30) != last_report:
                last_report = base // (1 << 30)
                print(f"已掃描 {last_report} GiB，群組 {total:,}", file=sys.stderr, flush=True)

    biggest.sort(reverse=True)
    lost = len(lost_rows)
    missed_hours = [hr for hr, (n, l) in hours.items() if n > 0 and l == n]
    print()
    print(f"掃描範圍：{base / (1 << 30):.2f} GiB　群組總數：{total:,}　最大群組：{maxsize / MIB:.2f} MiB　尾端被截斷的群組：{truncated}")
    print("\n群組大小分布：")
    for (lim, name), n in zip(BUCKETS, sizes_hist):
        print(f"  {name:>12}  {n:>12,}  {n * 100 / total:6.2f}%" if total else f"  {name:>12}  {n:>12,}")
    print(f"\n會被全碟掃描漏掉的群組（結尾超出 16 MiB 區塊起點 + 18 MiB）：{lost:,}"
          + (f"（{lost * 100 / total:.4f}%）" if total else ""))
    print(f"整個小時完全沒有被收錄（該小時所有群組都被漏掉）的小時數：{len(missed_hours)} / {len(hours):,}")
    for hr in sorted(missed_hours)[:20]:
        print("   ", dt.datetime.fromtimestamp(hr, ZONE).strftime("%Y-%m-%d %H:00 (UTC+8)"), hours[hr])
    print("\n最大的 10 個群組：")
    for glen, start, hr in biggest[:10]:
        print(f"  {glen / MIB:8.2f} MiB  位移 {start:,}  {dt.datetime.fromtimestamp(hr, ZONE):%Y-%m-%d %H:00}")
    if a.tsv:
        with open(a.tsv, "w", encoding="utf-8", newline="\n") as out:
            out.write("offset\tsize_bytes\thour_taipei\n")
            for start, glen, hr in lost_rows:
                out.write(f"{start}\t{glen}\t{dt.datetime.fromtimestamp(hr, ZONE).isoformat()}\n")
        print(f"\n已輸出被漏掉的群組清單：{a.tsv}")
    print("\n判讀：若『最大群組』明顯小於 2 MiB，漏掉的數量必為 0，不需要修改程式；"
          "若『整個小時完全沒有被收錄』大於 0，才表示有時段真的受影響。")


if __name__ == "__main__":
    main()
