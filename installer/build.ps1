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
# thư viện WebView2 của Microsoft (cho dải quảng cáo, xem AdBar.cs): tải gói NuGet một lần vào lib\webview2, nhúng vào exe
$wvVer = '1.0.4443.33'; $wv = "$PSScriptRoot\lib\webview2"
if (-not (Test-Path "$wv\Microsoft.Web.WebView2.WinForms.dll")) {
    New-Item -ItemType Directory -Force $wv | Out-Null
    $zip = "$wv\pkg.zip"
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$wvVer/microsoft.web.webview2.$wvVer.nupkg" -OutFile $zip
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $z = [IO.Compression.ZipFile]::OpenRead($zip)
    $want = @{ 'lib/net462/Microsoft.Web.WebView2.Core.dll' = 'Microsoft.Web.WebView2.Core.dll'; 'lib/net462/Microsoft.Web.WebView2.WinForms.dll' = 'Microsoft.Web.WebView2.WinForms.dll'
               'runtimes/win-x86/native/WebView2Loader.dll' = 'WebView2Loader.x86.dll'; 'runtimes/win-x64/native/WebView2Loader.dll' = 'WebView2Loader.x64.dll' }
    foreach ($e in $z.Entries) { if ($want.ContainsKey($e.FullName)) { [IO.Compression.ZipFileExtensions]::ExtractToFile($e, "$wv\$($want[$e.FullName])", $true) } }
    $z.Dispose(); Remove-Item $zip
    foreach ($f in $want.Values) { if ((Get-AuthenticodeSignature "$wv\$f").Status -ne 'Valid') { throw "Chu ky so khong hop le: $f" } }
}
foreach ($f in 'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.x86.dll', 'WebView2Loader.x64.dll') { $res += "/resource:$wv\$f,$f" }
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
# ten file kem phien ban, lay tu Mod.Version trong Installer.cs
$ver = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\Installer.cs"), 'const string Version = "([0-9.]+)"').Groups[1].Value
if (-not $ver) { throw 'Khong tim thay Version trong Installer.cs' }
$man = 'app.manifest'; $out = "AoE-Tips-Mod-Setup-v$ver.exe"
if ($Preview) { (Get-Content app.manifest -Raw).Replace('requireAdministrator', 'asInvoker') | Set-Content preview.manifest; $man = 'preview.manifest'; $out = 'preview.exe' }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico @res `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$wv\Microsoft.Web.WebView2.Core.dll" "/r:$wv\Microsoft.Web.WebView2.WinForms.dll" "/win32manifest:$man" "/out:$out" Installer.cs Settings.cs Fluent.cs Stats.cs Sponsor.cs AdBar.cs
if ($LASTEXITCODE) { throw "csc loi $LASTEXITCODE" }
"OK: $out"
