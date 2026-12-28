# Biên dịch bộ cài. -Preview: bản KHÔNG đòi quyền Admin (để chụp giao diện khi kiểm tra).
param([switch]$Preview)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Copy-Item ..\mod\dsound.dll aoetips_mod.dll -Force
# file tips nằm theo cây mod\<luật>\<ngôn ngữ>\*.txt (luật: d3kt, tudo · ngôn ngữ: vi, en);
# nhúng theo tên file, vì trong thư mục game các file nằm phẳng
$tips = Get-ChildItem ..\mod\d3kt, ..\mod\tudo -Recurse -Filter 'aoe_tips*.txt'
if ($tips.Count -ne 16) { throw "Can 16 file tips trong mod\d3kt va mod\tudo, thay $($tips.Count)" }
$res = @('/resource:aoetips_mod.dll,aoetips_mod.dll')
foreach ($t in $tips) { $f = $t.Name; Copy-Item $t.FullName $f -Force; $res += "/resource:$f,$f" }
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
# ten file kem phien ban, lay tu Mod.Version trong Installer.cs
$ver = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\Installer.cs"), 'const string Version = "([0-9.]+)"').Groups[1].Value
if (-not $ver) { throw 'Khong tim thay Version trong Installer.cs' }
$man = 'app.manifest'; $out = "AoE-Tips-Mod-Setup-v$ver.exe"
if ($Preview) { (Get-Content app.manifest -Raw).Replace('requireAdministrator', 'asInvoker') | Set-Content preview.manifest; $man = 'preview.manifest'; $out = 'preview.exe' }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico @res `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "/win32manifest:$man" "/out:$out" Installer.cs Settings.cs Fluent.cs Stats.cs
if ($LASTEXITCODE) { throw "csc loi $LASTEXITCODE" }
"OK: $out"
