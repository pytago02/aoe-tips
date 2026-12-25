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
    # file tips theo cây <luật>\<ngôn ngữ>\*.txt (d3kt|tudo \ vi|en), chép phẳng vào thư mục game
    foreach ($s in Get-ChildItem (Join-Path $here 'd3kt'), (Join-Path $here 'tudo') -Recurse -Filter 'aoe_tips*.txt') { Copy-Item $s.FullName (Join-Path $g $s.Name) -Force }
    # giữ aoe_tips.ini của người dùng (mod tự dùng giá trị mặc định cho khoá còn thiếu)
    'OK'
} catch { "LOI: $($_.Exception.Message)" }
Stop-Transcript | Out-Null
