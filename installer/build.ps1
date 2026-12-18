# Biên dịch bộ cài. -Preview: bản không đòi quyền Admin (để chụp giao diện khi kiểm tra).
param([switch]$Preview)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Copy-Item ..\mod\dsound.dll aoetips_mod.dll -Force
$tips = 'aoe_tips.txt', 'aoe_tips_nguoimoi.txt', 'aoe_tips_nangcao.txt', 'aoe_tips_doithu.txt',
        'aoe_tips_en.txt', 'aoe_tips_en_beginner.txt', 'aoe_tips_en_advanced.txt', 'aoe_tips_en_enemy.txt'
$res = @('/resource:aoetips_mod.dll,aoetips_mod.dll')
foreach ($f in $tips) { Copy-Item "..\mod\$f" $f -Force; $res += "/resource:$f,$f" }
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
# ten file kem phien ban, lay tu Mod.Version trong Installer.cs
$ver = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\Installer.cs"), 'const string Version = "([0-9.]+)"').Groups[1].Value
if (-not $ver) { throw 'Khong tim thay Version trong Installer.cs' }
$man = 'app.manifest'; $out = "AoE-Tips-Mod-Setup-v$ver.exe"
if ($Preview) { (Get-Content app.manifest -Raw).Replace('requireAdministrator', 'asInvoker') | Set-Content preview.manifest; $man = 'preview.manifest'; $out = 'preview.exe' }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico @res `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "/win32manifest:$man" "/out:$out" Installer.cs Settings.cs Fluent.cs
if ($LASTEXITCODE) { throw "csc loi $LASTEXITCODE" }
"OK: $out"
