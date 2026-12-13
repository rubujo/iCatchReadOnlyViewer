# iCatch DVR 唯讀檢視器

唯讀開啟 iCatch DVR 的錄影硬碟（映像檔、實體硬碟、遠端 Linux 磁碟），依日期與小時瀏覽、多格同步播放，並匯出為標準 MP4。
**全程不會寫入來源硬碟。**

Windows 10 / 11（x64）桌面程式，.NET 11 + WinForms，介面語言為正體中文與英文（可在程式內切換）。

> **非官方專案**：本程式為獨立開發的工具，與 iCatch（可取）及其製造商、代理商無任何隸屬、贊助或背書關係。「iCatch」等名稱與標誌屬於其各自權利人，這裡僅用來說明相容的設備與格式。錄影格式是依據從 DVR 硬碟讀取的資料觀察、推斷而得，並非依據廠商文件；專案作者未分析、也未使用任何韌體或廠商程式。開發方式：作者掛載自己的 DVR 硬碟，藉由 AI 輔助工具檢視硬碟上的資料，並以 FFmpeg 驗證資料能否轉成可播放的 MP4。不保證相容所有韌體版本。

## 適用型號

| 項目 | 內容 |
|---|---|
| 已驗證機型 | **iCATCH KMQ-0428**（4 路、500 萬畫素、H.265 / H.264 DVR） |
| 識別方式 | 並非以型號判斷，而是依硬碟內的 iCatch 錄影格式辨識 |

程式依下列特徵辨識資料，符合者才可讀取；這是格式相容性，不代表每個型號都已實測：

- 資料封包標頭魔術字 `34 12 00 00`，並含 `HOUR_nnnnn:nn` 小時索引。
- 視訊：H.264 或 H.265 (HEVC) 的 Annex-B 串流。
- 音訊：AAC (ADTS) 或 WAVE PCM。
- 攝影機編號 1～32（主畫面預設為 CAM 01～04 四格，可切換為單路放大）。

## 功能

- **來源**：`.img` 映像、`.json` 虛擬索引（小時 → 位移，可在程式內匯出）、`.tsv` 全碟掃描結果（`candidates.tsv`，補回索引缺少的小時）、MP4 資料夾、Windows 實體硬碟（需系統管理員）、SSH 遠端磁碟（需先把該碟設為唯讀）。
- **瀏覽與播放**：月曆選日期、依小時選時段、多格同步播放（依鏡頭數自動排列）、放大單路、倍速、跳轉時間（台北時間）、事件片段清單。
- **匯出**：整小時或指定區間輸出 MP4；快速封裝（不重新編碼）或重新編碼；可含或不含音訊；可略過低影格率填充串流。
- **批次匯出佇列**：多段排程、磁碟使用率上限保護；佇列可存成清單檔再匯入。個別片段殘缺無法解碼時會略過並在結果中列出。
- **FFmpeg 設定**：自動偵測（程式資料夾、PATH、winget），也可手動指定。
- 主題：跟隨系統 / 淺色 / 深色。支援高 DPI（PerMonitorV2）。

## candidates.tsv

`.tsv` 是 Tab 分隔的文字檔，用來補回硬碟索引中缺少的小時。本程式只匯入，不產生此檔。

### 產生方式

在**接有該硬碟的 Linux 主機**（例如 PVE）上執行 `tools/gen_candidates_tsv.py`（Python 3，只用標準函式庫）：

```bash
blockdev --setro /dev/sdc          # 必須先把硬碟設為唯讀，否則指令碼拒絕執行
python3 tools/gen_candidates_tsv.py /dev/sdc /var/tmp/candidates.tsv
```

兩個參數依序為裝置與輸出檔，預設分別是 `/dev/sdc` 與 `/var/tmp/candidates.tsv`。完成後把輸出檔複製到 Windows，用程式的「開啟 .img / .json / .tsv」載入。

指令碼做的事：

1. 檢查 `blockdev --getro` 為 1（唯讀），否則中止。
2. 讀取前 16 MiB 的索引區，取得**已有索引**的小時。
3. 從位移 0 起（索引區後半段也可能存有影像封包），以 32 MiB 為一個區塊（尾端多讀 8 MiB）循序讀完整顆硬碟；在每個區塊找封包魔術字 `34 12 00 00`，驗證時區後解析封包內的視訊記錄（H.265 / H.264，開頭須為 Annex-B 起始碼 `00 00 00 01`）。
4. 時間以視訊記錄的微秒時間戳為準；所屬小時**不在索引內**的記錄才會輸出，`reason` 固定為 `absent_hour`。
5. 同一區塊內，相同「小時 × 攝影機 × 編碼 × 解析度 × fps」合併成一列，因此同一小時通常有多列（跨越多個區塊時每個區塊一列）；匯入時會再合併。

這會**循序讀取整顆硬碟**，耗時取決於硬碟容量與速度；執行中每處理 64 個區塊印出一次進度百分比。指令碼只讀取來源、只寫入輸出檔。

### 欄位

每列代表一個區塊內的「一個小時 × 一路攝影機 × 一種影像規格」：

| 欄位 | 內容 | 匯入時 |
|---|---|---|
| `reason` | 列入原因。`absent_hour`＝該小時不在硬碟索引內；`outside_export_window`＝該小時落在該次掃描設定的匯出時間窗之外（依該次掃描的摘要；`tools/gen_candidates_tsv.py` 不會輸出此值） | 忽略 |
| `hour_taipei` | 該小時，台北時間 ISO 8601，例如 `2023-12-28T11:00:00+08:00` | 備用 |
| `camera` | 攝影機編號（從 1 起） | 忽略 |
| `codec` | 視訊編碼：`2` = H.265 (HEVC)、`3` = H.264 | 忽略 |
| `width`、`height`、`fps` | 影像規格 | 忽略 |
| `range_start`、`range_end` | 該列資料在硬碟上的位元組範圍 | **必要** |
| `first_timestamp_us`、`last_timestamp_us` | 範圍內第一個／最後一個畫面的 Unix 時間，單位微秒 | `first_timestamp_us` 用於判定所屬小時 |
| `frames` | 畫面數 | 忽略 |

匯入時，同一小時的所有列取最小 `range_start` 與最大 `range_end` 合併成一個範圍。以一份實際的檔案測試匯入：523,818 列、12,606 個小時，約 2.6 秒，成功補入 12,605 個小時。

### 最低格式

自行產生時只需要下列欄位，其餘可省略；欄位順序不限、名稱不分大小寫、編碼 UTF-8、第一行為欄位名稱。

| 用途 | 可用的欄位名稱（擇一） | 內容 |
|---|---|---|
| 區段起點（必要） | `range_start`、`start_offset`、`offset` | 位元組位移（十進位整數），須 ≥ 0 |
| 區段終點（必要） | `range_end`、`end_offset` | 位元組位移，須大於起點 |
| 所屬小時（二選一） | `first_timestamp_us`、`start_us` | Unix 時間，微秒 |
| | `hour`、`hour_label`、`taipei_hour` | 台北時間的日期時間，例如 `2026-05-27_11:00` 或 `2026-05-27 11:00` |

兩種時間欄位都有時以 `first_timestamp_us` 為準。匯入規則：索引中已有的小時略過；空白行、欄位不足、數字無法解析、起點為負數、終點不大於起點、小時超出合理範圍（約 2017～2036 年）的資料列會被靜默略過；必要欄位缺少時整個檔案不載入。

## 需求

- Windows 10 或 11，x64。
- 匯出 MP4 需要 [FFmpeg](https://ffmpeg.org/)（程式不內附；找不到時會提示）。
- 播放使用內建的 LibVLC，不需另外安裝。
- 讀取 Windows 實體硬碟需以系統管理員身分執行；其餘來源不需要。

## 安全設計

- 所有來源皆以唯讀方式開啟；SSH 來源會先確認遠端裝置是唯讀。
- SSH 密碼可選擇「記住」，以 Windows DPAPI 加密後存在本機設定檔，不以明文儲存。
- 設定檔位置：`%LOCALAPPDATA%\iCatchDvrViewer\settings.json`。

## 建置與執行

需要 .NET SDK 11。

```powershell
dotnet build iCatchReadOnlyViewer.slnx -c Release
dotnet test iCatchReadOnlyViewer.slnx -c Release
dotnet run --project src/iCatchReadOnlyViewer -c Release
```

發布（自含 + ReadyToRun，輸出到 `artifacts/publish/win-x64/`）：

```powershell
dotnet publish src/iCatchReadOnlyViewer/iCatchReadOnlyViewer.csproj -p:PublishProfile=win-x64-scd-r2r
```

不使用 trim（WinForms 不支援）；LibVLC 原生元件隨程式資料夾一起散佈，不打包成單一檔案。

## 專案結構

| 路徑 | 說明 |
|---|---|
| `src/iCatchReadOnlyViewer/` | 主程式（Forms、Parsing、Disk、Media、Settings、Theme、Resources） |
| `tests/iCatchReadOnlyViewer.Tests/` | xUnit 單元測試 |
| `THIRD-PARTY-NOTICES.txt` | 第三方元件授權聲明（含 LGPL 2.1 全文） |
| `tools/gen_candidates_tsv.py` | 在 Linux 主機上掃描整顆硬碟、產生 `candidates.tsv` |
| `tools/measure_group_sizes.py` | 唯讀量測硬碟上封包群組的大小分布，並估算全碟掃描的重疊視窗會漏掉多少 |

## 授權

[CC0 1.0 Universal](LICENSE)（公眾領域貢獻宣告）。

CC0 只涵蓋本專案自己的程式碼，**不涵蓋第三方元件**：LibVLC / LibVLCSharp（LGPL 2.1 或更新）、SSH.NET 與 BouncyCastle（MIT）、.NET 執行階段（MIT）各自維持原授權。授權聲明與 LGPL 原始碼取得方式見 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)，發布時會一併放進程式資料夾。FFmpeg 不隨程式散佈。

**專利聲明**：H.265 (HEVC) 與 H.264 是受專利保護的影片編碼。CC0 只放棄著作權，**不包含也不授予任何專利授權**；本程式內附的 LibVLC 含這些編碼的軟體解碼器。是否需要取得專利授權，取決於您的使用與散佈方式（個人自用與公開、商業散佈的情形不同），請自行評估，必要時諮詢專業人士。本專案作者不對此作任何保證。

**非官方聲明與圖示**：本專案與 iCatch（可取）無關，不代表、也未獲其授權。程式圖示（`icatch-dvr.ico`）由 AI 繪圖工具產生，並非取自 iCatch 或其他第三方的官方圖像；AI 產生圖像的著作權歸屬在各地法律下可能不明確，專案作者以 CC0 盡可能放棄可能擁有的權利，但不作任何保證。詳見 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) 第 9 節。

## 量測全碟掃描的重疊視窗限制

全碟掃描以 16 MiB 為步進、每次讀 18 MiB；起點在該 16 MiB 內、但結尾超出 18 MiB 的群組不會被收錄。若某小時**只有**這種群組，整個小時會被漏掉。實際會不會發生，取決於真實群組有多大：

```
python3 tools/measure_group_sizes.py /dev/sdc --limit-gib 50      # 先抽樣前 50 GiB
python3 tools/measure_group_sizes.py disk.img --tsv lost.tsv      # 整個映像，另輸出被漏掉的群組清單
```

指令碼只讀取、不寫入；已用映像檔測試，Linux 區塊裝置與 Windows 實體磁碟（`\\.\PhysicalDriveN`，需系統管理員）用同樣的讀取方式但尚未實測；Linux 區塊裝置必須已設為唯讀（`blockdev --setro`）。輸出包含群組大小分布、會被漏掉的群組數、完全沒被收錄的小時數與最大的 10 個群組。若「最大群組」小於 2 MiB，就不會有任何漏掉。
