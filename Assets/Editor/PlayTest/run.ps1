# Chạy bot từ ngoài Unity (dòng lệnh). Trong Unity thì dùng menu Shadow Warrior > Play Test.
param(
  [string]$copy = "swcopy",
  [string]$mode = "campaign",
  [hashtable]$vars = @{},
  [switch]$graphics,
  [switch]$detach,
  [int]$timeoutSec = 540,
  [int]$tail = 80,
  [switch]$nosync,
  # mặc định test chạy câm (không ra loa); -sound để nghe
  [switch]$sound,
  # thư mục chứa các bản sao của project
  [string]$root = (Join-Path $env:LOCALAPPDATA "ShadowWarriorPlayTest")
)
# Đồng bộ code/tài nguyên từ project thật sang bản sao rồi chạy Unity batchmode với SW_MODE.
$proj = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path
$cp = Join-Path $root $copy
New-Item -ItemType Directory -Force $cp | Out-Null
Set-Content (Join-Path $cp "playtest_copy.txt") "Play-test copy. Safe to delete." -Encoding ascii
if (-not $nosync) {
  foreach ($d in "Assets", "Packages", "ProjectSettings") { robocopy "$proj\$d" "$cp\$d" /MIR /NJH /NJS /NFL /NDL | Out-Null }
  # FMOD trong Editor đọc bank thẳng từ FMODProject/Build
  if (Test-Path "$proj\FMODProject\Build") { robocopy "$proj\FMODProject\Build" "$cp\FMODProject\Build" /MIR /NJH /NJS /NFL /NDL | Out-Null }
}
$report = "$cp\smoke_report.txt"
if (Test-Path $report) { Remove-Item $report }
if (Test-Path "$cp\captures") { Remove-Item "$cp\captures\*" -Force -ErrorAction SilentlyContinue }
$env:SW_MODE = $mode
$env:SW_REPORT = $report
$env:SW_PRODUCT = "SW_" + $copy
$env:SW_DEADLINE = [string]($timeoutSec + 60)
$env:SW_SOUND = $(if ($sound) { "1" } else { "0" })
foreach ($k in @("SW_PROFILE","SW_WEAPON","SW_FROM","SW_TO","SW_SPEED","SW_ATTEMPTS","SW_KEEPSAVE","SW_ARG","SW_ARG2","SW_REPLAY","SW_DIFF")) { Remove-Item "Env:\$k" -ErrorAction SilentlyContinue }
foreach ($k in $vars.Keys) { Set-Item "Env:\$k" ([string]$vars[$k]) }
$a = "-batchmode " + $(if ($graphics) { "" } else { "-nographics " }) + "-projectPath `"$cp`" -executeMethod SmokeRunner.Run -logFile `"$cp\smoke.log`""
# cửa sổ ẩn: chạy -graphics không bật cửa sổ đè lên game / Editor người dùng đang dùng
$p = Start-Process "D:\Unity\6000.0.73f1\Editor\Unity.exe" -ArgumentList $a -PassThru -WindowStyle Hidden
# Người canh: Unity đôi khi không tự thoát sau khi chạy xong (kẹt vòng lặp "Directory monitor buffer overflow" và ghi log hàng GB).
# Chỉ dừng đúng tiến trình vừa mở ở trên khi report đã có DONE hơn 30 giây, hoặc log vượt 300 MB.
$watch = "`$pid0=$($p.Id); `$rep='$report'; `$log='$cp\smoke.log'; `$done=`$null; while (Get-Process -Id `$pid0 -ErrorAction SilentlyContinue) { Start-Sleep 5; if ((Test-Path `$log) -and (Get-Item `$log).Length -gt 300MB) { Stop-Process -Id `$pid0 -Force; break }; if (-not `$done -and (Test-Path `$rep) -and (Select-String -Path `$rep -Pattern '^DONE' -Quiet)) { `$done=Get-Date }; if (`$done -and ((Get-Date) - `$done).TotalSeconds -gt 30) { Stop-Process -Id `$pid0 -Force; break } }"
Start-Process powershell -ArgumentList "-NoProfile","-WindowStyle","Hidden","-Command",$watch | Out-Null
if ($detach) { "started pid $($p.Id) -> $report"; return }
if (-not $p.WaitForExit($timeoutSec * 1000)) { $p.Kill(); "KILLED (timeout ${timeoutSec}s)" }
if (Test-Path $report) { Get-Content $report -Encoding UTF8 | Select-Object -Last $tail }
if (-not (Test-Path $report) -or -not (Select-String -Path $report -Pattern "^DONE" -Quiet)) {
  "--- log errors:"; Select-String -Path "$cp\smoke.log" -Pattern "error CS|Exception|SMOKE: watchdog" | Select-Object -First 12 | ForEach-Object { $_.Line }
}
