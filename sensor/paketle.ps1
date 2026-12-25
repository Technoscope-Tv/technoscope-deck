# sensor.zip'i hazırlar: okuyucu (Sensor.cs), kullandığı kütüphaneler ve PawnIO kurulum dosyası.
# Sürümler sabittir ve her indirilen dosyanın SHA256'sı denetlenir. Çağrı: sensor\paketle.ps1 <csc.exe> <.NET klasörü>
param([string]$csc, [string]$fw)
$ErrorActionPreference = "Stop"
$ara = Join-Path ([IO.Path]::GetTempPath()) "deck-sensor"; $paket = Join-Path $ara "paket"
Remove-Item -Recurse -Force $ara -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $paket | Out-Null
function Indir($adres, $dosya, $ozet) {
  for ($i = 1; ; $i++) { try { Invoke-WebRequest -UseBasicParsing $adres -OutFile $dosya; break } catch { if ($i -ge 4) { throw }; Start-Sleep (3 * $i) } }
  $h = (Get-FileHash -Algorithm SHA256 $dosya).Hash
  if ($h -ne $ozet) { throw "SHA256 uymuyor: $adres $h" }
}
$paketler = @(
    @("librehardwaremonitorlib", "0.9.6", "runtimes/win-x64/lib/net472/LibreHardwareMonitorLib.dll", "60DB5E0D9135F4658B385CAE139D3B9EAEAC0A8E867D322D20B5DBE4C4039197"),
    @("diskinfotoolkit", "1.1.2", "lib/net472/DiskInfoToolkit.dll", "A997F0B3701E20B2AB9296E07EE4F74F877E75015277FB6BD314ADE1E2C4DB13"),
    @("ramspdtoolkit-ndd", "1.4.2", "lib/net472/RAMSPDToolkit-NDD.dll", "57C893824A68C71538055F242586616D4205A671C300897C21B2A6F88270CE64"),
    @("blacksharp.core", "1.0.7", "lib/net472/BlackSharp.Core.dll", "4F713FE18EE7C85A7C49F28309ADAA815714333326AA81FD4D4A81619ECAA0AB"),
    @("hidsharp", "2.6.4", "lib/netstandard2.0/HidSharp.dll", "CF55D4B4D7B42DC1D8496B7B592BA00D1ECD48A70BC07BD8DABD3E9976D108E7"),
    @("system.memory", "4.6.3", "lib/net462/System.Memory.dll", "26078AEB758C9AE985E8BF851F973026061DA6A5EB4837204D0C2D2204C72955"),
    @("system.buffers", "4.6.1", "lib/net462/System.Buffers.dll", "B00451E91D016FBEC091AD1E361F3A7015E1D91D4047F7E48A74455B2A673D79"),
    @("system.numerics.vectors", "4.6.1", "lib/net462/System.Numerics.Vectors.dll", "2BC500A86DCB02F2032D6D877F9E2D6E9E4A79080E57239B4198679D4031F2C7"),
    @("system.runtime.compilerservices.unsafe", "6.1.2", "lib/net462/System.Runtime.CompilerServices.Unsafe.dll", "5F6A7F53AF3465F92BEB6DA873EBE0E496206C313313B98BADEE4355A6B25937")
)
foreach ($p in $paketler) {
  $z = Join-Path $ara "$($p[0]).zip"; $k = Join-Path $ara $p[0]
  Indir "https://api.nuget.org/v3-flatcontainer/$($p[0])/$($p[1])/$($p[0]).$($p[1]).nupkg" $z $p[3]
  Expand-Archive $z $k
  Copy-Item (Join-Path $k $p[2]) $paket
}
Indir "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe" (Join-Path $paket "PawnIO_setup.exe") "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032"
Copy-Item (Join-Path $PSScriptRoot "LISANSLAR.txt") $paket
& $csc /nologo /target:winexe /platform:x64 /optimize+ /langversion:7.3 /codepage:65001 "/lib:$fw" /r:System.dll /r:System.Core.dll "/r:$paket\LibreHardwareMonitorLib.dll" `
  "/win32icon:$(Join-Path $PSScriptRoot '..\app.ico')" "/out:$paket\TechnoscopeSensor.exe" (Join-Path $PSScriptRoot "Sensor.cs")
if ($LASTEXITCODE -ne 0) { throw "Sensör okuyucu derlenemedi" }
$cikti = Join-Path (Get-Location) "sensor.zip"; Remove-Item $cikti -ErrorAction SilentlyContinue
Compress-Archive -Path "$paket\*" -DestinationPath $cikti
"sensor.zip: $((Get-Item $cikti).Length) bayt"
