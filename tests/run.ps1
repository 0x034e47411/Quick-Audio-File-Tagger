$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot
$run=New-Item -ItemType Directory (Join-Path (Get-Location).Path ("AudioTaggerTest-"+[guid]::NewGuid()))
Write-Output $run.FullName
Push-Location $run.FullName
try {
 New-Item -ItemType Directory sample/sub | Out-Null
 Copy-Item "$base/QuickAudioFileTagger.exe" sample
 foreach($file in 'play.wav','sub/play.wav','a.mp3','b.ogg','c.flac'){
  & ffmpeg -nostdin -v error -f lavfi -i sine=duration=0.4 "sample/$file"
  if($LASTEXITCODE){throw 'fixture generation failed'}
 }
 $files=Get-ChildItem sample -File -Recurse
 $hashes=($files|Get-FileHash).Hash
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo (Join-Path $base "tests\check.cs")
 if($LASTEXITCODE){throw 'test compile failed'}
 $p=Start-Process ./check.exe -WindowStyle Hidden -PassThru -ArgumentList 'sample\QuickAudioFileTagger.exe sample' -RedirectStandardOutput log.txt -RedirectStandardError err.txt
 if(!$p.WaitForExit(20000)){$p.Kill();throw 'test timeout'}
 Get-Content log.txt
 if((Get-Content log.txt -Tail 1) -ne 'DONE'){Get-Content err.txt;throw 'test failed'}
 if(Compare-Object $hashes ($files|Get-FileHash).Hash){throw 'input changed'}
 $rows=Import-Csv verify.csv
 $json=Get-Content verify.json -Raw -Encoding UTF8 | ConvertFrom-Json
 if($rows.Count -ne 6 -or @($rows|Where-Object seconds -eq '0.125').Count -ne 5 -or @($rows|Where-Object scope -eq 'file').Count -ne 1 -or $json.files.Count -ne 5 -or $json.files[-1].markDetails.Count -ne 2){throw 'export mismatch'}
 $saved=Get-Content sample/.quick-audio/marks.json -Raw -Encoding UTF8|ConvertFrom-Json
 if($saved.files[0].markDetails[0].timeSeconds -ne 0.12 -or !$saved.files[1].markDetails[0].whole -or $saved.files[-1].markDetails[-1].note -ne 'test'){throw 'legacy mismatch'}
 if(!(Test-Path sample/.quick-audio/marks.json.bak)){throw 'no backup'}
 'PASS hashes, CSV, JSON, legacy values, backup'
}finally{Pop-Location}


