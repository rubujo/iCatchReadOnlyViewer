import datetime as dt, re, struct, subprocess, sys

DEV = sys.argv[1] if len(sys.argv) > 1 else "/dev/sdc"
OUT = sys.argv[2] if len(sys.argv) > 2 else "/var/tmp/candidates.tsv"
if subprocess.check_output(["blockdev", "--getro", DEV]).strip() != b"1":
    raise SystemExit(f"拒絕執行：{DEV} 不是唯讀 (RO=1)，請先執行 blockdev --setro {DEV}")

M = 1 << 20
STEP, OVERLAP = 32 * M, 8 * M
ZONE = dt.timezone(dt.timedelta(hours=8))
MAGIC = b"\x34\x12\x00\x00"
ANNEX = b"\x00\x00\x00\x01"

with open(DEV, "rb", buffering=0) as f:
    size = f.seek(0, 2)
    f.seek(0)
    idx_buf = f.read(16 * M)
    indexed = set()
    for m in re.finditer(rb"HOUR_([0-9]{5}):([0-9]{2})", idx_buf):
        p = m.start()
        if p + 68 <= len(idx_buf) and int(m[2]) < 24:
            ts = struct.unpack_from("<I", idx_buf, p + 52)[0]
            if ts > 0:
                indexed.add(ts - (ts % 3600))

    with open(OUT, "w", encoding="utf-8") as out:
        out.write("reason\thour_taipei\tcamera\tcodec\twidth\theight\tfps\trange_start\trange_end\tfirst_timestamp_us\tlast_timestamp_us\tframes\n")
        for pos in range(0, size, STEP):
            f.seek(pos)
            buf = f.read(min(STEP + OVERLAP, size - pos))
            owned = min(STEP, len(buf))
            runs = {}
            cur = 0
            while True:
                p = buf.find(MAGIC, cur, owned)
                if p < 0 or p + 337 > len(buf):
                    break
                ts, tz, _, gsz = struct.unpack_from("<IiII", buf, p + 12)
                end = p + 288 + gsz
                if tz % 900 == 0 and -43200 <= tz <= 50400 and p + 332 < end <= len(buf):
                    i = p + 332
                    while i + 5 <= end:
                        cam, w, h, fps, us_lo, us_hi, ch, _, ln, pad = struct.unpack_from("<10I", buf, i - 40)
                        if ln == 0 or ln > pad or pad > ln + 3 or i + pad > end:
                            break
                        if ch in (2, 3) and ln >= 6 and buf[i:i+4] == ANNEX and cam < 32:
                            us = (us_hi << 32) | us_lo
                            sec = us // 1_000_000
                            if 1_500_000_000 <= sec <= 2_100_000_000:
                                hu = sec - (sec % 3600)
                                if hu not in indexed:
                                    k = (hu, cam + 1, ch, w, h, fps)
                                    abs_s, abs_e = pos + p, pos + end
                                    if k not in runs:
                                        runs[k] = [abs_s, abs_e, us, us, 1]
                                    else:
                                        r = runs[k]
                                        r[0] = min(r[0], abs_s); r[1] = max(r[1], abs_e)
                                        r[2] = min(r[2], us);    r[3] = max(r[3], us)
                                        r[4] += 1
                        i += pad
                    cur = end
                else:
                    cur = p + 4
            for (hu, cam, ch, w, h, fps), (rs, re_, f0, f1, fr) in runs.items():
                ht = dt.datetime.fromtimestamp(hu, ZONE).isoformat()
                out.write(f"absent_hour\t{ht}\t{cam}\t{ch}\t{w}\t{h}\t{fps}\t{rs}\t{re_}\t{f0}\t{f1}\t{fr}\n")
            if (pos // STEP) % 64 == 0:
                print(f"{pos * 100 // max(1, size)}%", flush=True)
print("DONE:", OUT)
