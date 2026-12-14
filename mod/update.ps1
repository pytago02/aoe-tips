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
    foreach ($f in 'aoe_tips.txt', 'aoe_tips_nguoimoi.txt', 'aoe_tips_nangcao.txt', 'aoe_tips_doithu.txt', 'aoe_tips_en.txt', 'aoe_tips_en_beginner.txt', 'aoe_tips_en_advanced.txt', 'aoe_tips_en_enemy.txt') { Copy-Item (Join-Path $here $f) (Join-Path $g $f) -Force }
    # giữ aoe_tips.ini của người dùng (mod tự dùng giá trị mặc định cho khoá còn thiếu)
    'OK'
} catch { "LOI: $($_.Exception.Message)" }
Stop-Transcript | Out-Null
