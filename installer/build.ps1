# Biên dịch bộ cài. -Preview: bản không đòi quyền Admin (để chụp giao diện khi kiểm tra).
param([switch]$Preview)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Copy-Item ..\mod\dsound.dll aoetips_mod.dll -Force
foreach ($f in 'aoe_tips.txt', 'aoe_tips_nguoimoi.txt', 'aoe_tips_nangcao.txt') { Copy-Item "..\mod\$f" $f -Force }
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$man = 'app.manifest'; $out = 'AoE-Tips-Mod-Setup.exe'
if ($Preview) { (Get-Content app.manifest -Raw).Replace('requireAdministrator', 'asInvoker') | Set-Content preview.manifest; $man = 'preview.manifest'; $out = 'preview.exe' }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico `
    '/resource:aoetips_mod.dll,aoetips_mod.dll' '/resource:aoe_tips.txt,aoe_tips.txt' `
    '/resource:aoe_tips_nguoimoi.txt,aoe_tips_nguoimoi.txt' '/resource:aoe_tips_nangcao.txt,aoe_tips_nangcao.txt' `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "/win32manifest:$man" "/out:$out" Installer.cs Settings.cs
if ($LASTEXITCODE) { throw "csc loi $LASTEXITCODE" }
"OK: $out"
