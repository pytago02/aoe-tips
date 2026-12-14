# Cài / gỡ mod AoE Tips. Chạy qua CAI_MOD.bat / GO_MOD.bat (tự xin quyền Administrator).
#   Cài : powershell -ExecutionPolicy Bypass -File install.ps1 [-GameDir "D:\...\AoE-HD"]
#   Gỡ  : powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall
param([switch]$Uninstall, [string]$GameDir = "")
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

function Test-GameDir($d) {
    $d -and (Test-Path (Join-Path $d 'EMPIRESX.EXE')) -and (Test-Path (Join-Path $d 'data'))
}

function Find-GameDir {
    # Cách 2: bộ cài nằm trong thư mục game (hoặc trong thư mục con của nó)
    $p = $here
    for ($i = 0; $i -lt 3 -and $p; $i++) {
        if (Test-GameDir $p) { return $p }
        $p = Split-Path -Parent $p
    }
    # Cách 1: cho người dùng chọn thư mục game; gợi ý sẵn nếu đoán được
    $guess = $null
    Get-Process -Name 'EMPIRESX*' -ErrorAction SilentlyContinue | ForEach-Object {
        try { if (-not $guess) { $guess = Split-Path -Parent $_.Path } } catch {}
    }
    if (-not $guess) {
        foreach ($drv in (Get-PSDrive -PSProvider FileSystem | ForEach-Object { $_.Root })) {
            foreach ($sub in 'Program Files\XArena\Game\AoE-HD', 'Program Files (x86)\XArena\Game\AoE-HD', 'XArena\Game\AoE-HD') {
                $d = Join-Path $drv $sub
                if (-not $guess -and (Test-GameDir $d)) { $guess = $d }
            }
        }
    }
    Add-Type -AssemblyName System.Windows.Forms
    while ($true) {
        $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
        $dlg.Description = 'Chọn thư mục game AoE-HD (thư mục có file EMPIRESX.EXE), rồi bấm OK.'
        $dlg.ShowNewFolderButton = $false
        if ($guess) { $dlg.SelectedPath = $guess }
        if ($dlg.ShowDialog() -ne 'OK') { return $null }
        if (Test-GameDir $dlg.SelectedPath) { return $dlg.SelectedPath }
        [System.Windows.Forms.MessageBox]::Show("Thư mục này không có EMPIRESX.EXE:`n$($dlg.SelectedPath)`n`nHãy chọn lại thư mục game AoE-HD.", 'AoE Tips mod') | Out-Null
        $guess = $dlg.SelectedPath
    }
}

try {
    if (-not $GameDir) { $GameDir = Find-GameDir }
    if (-not (Test-GameDir $GameDir)) { throw "Chưa chọn đúng thư mục game (cần có EMPIRESX.EXE và thư mục data)." }
    "Thư mục game: $GameDir"
    $data = Join-Path $GameDir 'data'
    $orig = Join-Path $data 'dsound_o.dll'
    $target = Join-Path $data 'dsound.dll'
    $running = [bool](Get-Process -Name 'EMPIRESX*', 'empires' -ErrorAction SilentlyContinue)

    if ($Uninstall) {
        if (-not (Test-Path $orig)) { throw "Không thấy bản gốc data\dsound_o.dll, có thể mod chưa được cài." }
        if ($running) { throw "Hãy thoát game trước khi gỡ mod." }
        Copy-Item $orig $target -Force
        Remove-Item $orig -Force
        Remove-Item (Join-Path $data 'dsound_mod_cu.dll') -Force -ErrorAction SilentlyContinue
        $keep = (Resolve-Path $here).Path -eq $GameDir   # bộ cài nằm trong thư mục game: giữ aoe_tips.txt của gói
        foreach ($f in 'aoe_tips.txt', 'aoe_tips.txt.bak', 'aoe_tips_nguoimoi.txt', 'aoe_tips_nguoimoi.txt.bak', 'aoe_tips_nangcao.txt', 'aoe_tips_nangcao.txt.bak', 'aoe_tips_doithu.txt', 'aoe_tips_doithu.txt.bak', 'aoe_tips_en.txt', 'aoe_tips_en.txt.bak', 'aoe_tips_en_beginner.txt', 'aoe_tips_en_beginner.txt.bak', 'aoe_tips_en_advanced.txt', 'aoe_tips_en_advanced.txt.bak', 'aoe_tips_en_enemy.txt', 'aoe_tips_en_enemy.txt.bak', 'aoe_tips.ini', 'aoe_tips.log') {
            if ($keep -and $f -eq 'aoe_tips.txt') { continue }
            Remove-Item (Join-Path $GameDir $f) -Force -ErrorAction SilentlyContinue
        }
        "Đã gỡ mod và khôi phục data\dsound.dll gốc."
    } else {
        $modDll = Join-Path $here 'aoetips_mod.dll'
        if (-not (Test-Path $modDll)) { throw "Thiếu file aoetips_mod.dll cạnh bộ cài. Hãy giải nén lại đủ các file của mod." }
        if (-not (Test-Path $target)) { throw "Không thấy data\dsound.dll trong thư mục game. Bản game này không hợp với mod." }
        if (-not (Test-Path $orig)) {
            Copy-Item $target $orig          # sao lưu dsound.dll gốc (chỉ lần đầu)
        }
        # DLL đang được game nạp thì không ghi đè được, nhưng đổi tên được
        $cu = Join-Path $data 'dsound_mod_cu.dll'
        Remove-Item $cu -Force -ErrorAction SilentlyContinue
        Rename-Item $target 'dsound_mod_cu.dll'
        Copy-Item $modDll $target -Force
        foreach ($name in 'aoe_tips.txt', 'aoe_tips_nguoimoi.txt', 'aoe_tips_nangcao.txt', 'aoe_tips_doithu.txt', 'aoe_tips_en.txt', 'aoe_tips_en_beginner.txt', 'aoe_tips_en_advanced.txt', 'aoe_tips_en_enemy.txt') {
            $tips = Join-Path $GameDir $name
            $newTips = Join-Path $here $name
            if (-not (Test-Path $newTips)) { continue }
            if ((Resolve-Path $newTips).Path -ne $tips) {   # bộ cài nằm ngay thư mục game thì file đã đúng chỗ
                if (Test-Path $tips) { Copy-Item $tips "$tips.bak" -Force }
                Copy-Item $newTips $tips -Force
            }
        }
        $ini = Join-Path $GameDir 'aoe_tips.ini'
        if (-not (Test-Path $ini)) {
            Set-Content -Path $ini -Value 'corner=1', 'font=0', 'visible=1', 'auto_f4=1', 'auto_f11=1' -Encoding ascii
        }
        "Đã cài mod."
        if ($running) { "Game đang mở: hãy thoát và mở lại game để mod có hiệu lực." }
        ""
        "Vào trận, tips hiện ở góc trên bên phải. Phím tắt trong trận:"
        "  F7: ẩn/hiện tips     F9: đổi góc     Shift+F9: đổi cấp độ hướng dẫn"
        "  F8 / Shift+F8: xem tips dân tộc khác     F6: về dân tộc của bạn"
    }
} catch {
    "LỖI: $($_.Exception.Message)"
}
""
Read-Host "Nhấn Enter để đóng"
