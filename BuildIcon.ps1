Add-Type -AssemblyName System.Drawing
$bytes=[Convert]::FromBase64String((Get-Content "$PSScriptRoot/icon.b64" -Raw))
$stream=New-Object IO.MemoryStream(,$bytes)
$img=[Drawing.Image]::FromStream($stream)
$bmp=New-Object Drawing.Bitmap($img,64,64)
$h=$bmp.GetHicon()
$icon=[Drawing.Icon]::FromHandle($h)
$f=[IO.File]::Create("$PSScriptRoot/ABCInput.ico")
try{$icon.Save($f)}finally{$f.Dispose();$icon.Dispose();$bmp.Dispose();$img.Dispose();$stream.Dispose()}
