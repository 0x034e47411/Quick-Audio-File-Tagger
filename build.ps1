Push-Location $PSScriptRoot
try {
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /r:System.Web.Extensions.dll /r:vendor\NAudio.dll /r:vendor\NVorbis.dll /resource:vendor\NAudio.dll,NAudio.dll /resource:vendor\NVorbis.dll,NVorbis.dll /resource:vendor\NAudio.LICENSE.txt /resource:vendor\NVorbis.LICENSE.txt *.cs
 if($LASTEXITCODE){throw "Compile failed"}
} finally {Pop-Location}

