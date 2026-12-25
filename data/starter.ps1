$scriptFolder = Split-Path -Parent $MyInvocation.MyCommand.Path
$start_file = "$scriptFolder\writer.ps1"
Start-Process -FilePath powershell.exe `
    -ArgumentList "-WindowStyle Hidden -NoProfile -ExecutionPolicy Bypass -File `"$start_file`"" `
    -NoNewWindow