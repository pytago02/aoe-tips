# Cập nhật nhanh mod (chạy được cả khi game đang mở). Cần quyền Administrator.
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Start-Transcript -Path (Join-Path $here 'update_log.txt') -Force | Out-Null
try {
    $g = 'C:\Program Files\XArena\Game\AoE-HD'
    $d = Join-Path $g 'data'
    if (-not (Test-Path (Join-Path $d 'dsound_o.dll'))) { throw 'Chưa cài mod (thiếu dsound_o.dll). Chạy CAI_MOD.bat trước.' }
    Remove-Item (Join-Path $d 'dsound_mod_cu.dll') -Force -ErrorAction SilentlyContinue
    Rename-Item (Join-Path $d 'dsound.dll') 'dsound_mod_cu.dll'
    Copy-Item (Join-Path $here 'dsound.dll') (Join-Path $d 'dsound.dll') -Force
    Copy-Item (Join-Path $here 'aoe_tips.txt') (Join-Path $g 'aoe_tips.txt') -Force
    Set-Content -Path (Join-Path $g 'aoe_tips.ini') -Value 'corner=1','font=0','visible=1','auto_f4=1','auto_f11=1' -Encoding ascii
    'OK'
} catch { "LOI: $($_.Exception.Message)" }
Stop-Transcript | Out-Null
