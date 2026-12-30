# End-to-end check on real Windows: start the app beside another window, press Enter in the
# search box, and expect the first reply in that window and the old clipboard content restored,
# including formats that belong to one program and the mark Explorer leaves on a file that was cut.
# Uses a throwaway data folder, so running it locally does not touch your replies.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing

function Fail($message) { Write-Host "::error::$message"; exit 1 }
function WaitFor([scriptblock]$condition, [int]$seconds) {
    $end = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $end) { if (& $condition) { return $true }; Start-Sleep -Milliseconds 200 }
    return $false
}

$work = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid())
$data = New-Item -ItemType Directory "$work\AutoReplyTyper"
# Built from code points so the script does not depend on the encoding PowerShell assumes.
$arabic = -join [char[]](0x0633, 0x0637, 0x0631)
$expected = "50% + (a) {b} ~ ^ [1]`r`n$arabic $([char]::ConvertFromUtf32(0x1F44D))`r`n`tEND"
$json = @{ replies = @(@{ title = 'T'; body = $expected; language = 'Ar' }) } | ConvertTo-Json -Depth 5
[IO.File]::WriteAllText("$data\replies.json", $json)
$before = New-Object System.Windows.Forms.DataObject
$before.SetText('before')
foreach ($format in 'Preferred DropEffect', 'Smoke.Private') {
    $before.SetData($format, (New-Object IO.MemoryStream (, [byte[]](2, 0, 0, 0))))
}
[System.Windows.Forms.Clipboard]::SetDataObject($before, $true)

$out = "$work\out.txt"
$target = Start-Process powershell -PassThru -ArgumentList '-NoProfile', '-Sta', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSScriptRoot\target.ps1`"", '-Out', "`"$out`""
if (-not (WaitFor { Test-Path "$out.ready" } 30)) { Fail 'The target window did not open.' }

$app = Start-Process (Resolve-Path $Exe) -PassThru -ArgumentList '--data', "`"$data`""
try {
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen
    $shot = New-Object System.Drawing.Bitmap $screen.Bounds.Width, $screen.Bounds.Height
    $graphics = [System.Drawing.Graphics]::FromImage($shot)
    # The header must actually be painted, at the right edge of the screen.
    $painted = WaitFor {
        $graphics.CopyFromScreen(0, 0, 0, 0, $shot.Size)
        $pixel = $shot.GetPixel($screen.WorkingArea.Right - 100, 4)
        ('{0:X2}{1:X2}{2:X2}' -f $pixel.R, $pixel.G, $pixel.B) -in '8C3120', '6E2517'
    } 40
    if (-not $painted) { $shot.Save("$PWD\smoke.png"); Fail 'The panel was not painted.' }
    Start-Sleep 1

    [System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
    $null = WaitFor { (Test-Path $out) -and [IO.File]::ReadAllText($out) -ceq $expected } 10
    Start-Sleep 1
    $graphics.CopyFromScreen(0, 0, 0, 0, $shot.Size)
    $shot.Save("$PWD\smoke.png")

    if ($app.HasExited) { Fail "The app exited with code $($app.ExitCode)." }
    if (Test-Path "$data\error.log") { Fail ((Get-Content "$data\error.log" -Raw) -replace '\r?\n', '%0A') }
    if (-not (Test-Path $out)) { Fail 'Nothing was inserted.' }
    $actual = [IO.File]::ReadAllText($out)
    if ($actual -cne $expected) { Fail "The inserted text differs: $($actual | ConvertTo-Json)" }
    $null = WaitFor { [System.Windows.Forms.Clipboard]::GetText() -ceq 'before' } 5
    $clipboard = [System.Windows.Forms.Clipboard]::GetDataObject()
    if ($clipboard.GetData('UnicodeText') -cne 'before') { Fail "The clipboard was not restored: '$($clipboard.GetData('UnicodeText'))'" }
    foreach ($format in 'Preferred DropEffect', 'Smoke.Private') {
        $data = $clipboard.GetData($format)
        if (-not $data -or $data.ReadByte() -ne 2) { Fail "The clipboard lost '$format'." }
    }
    if (-not $clipboard.GetDataPresent('ExcludeClipboardContentFromMonitorProcessing')) { Fail 'The restored content would enter the clipboard history.' }
    Write-Host 'Inserted exactly, clipboard restored.'
}
finally {
    $app, $target | Where-Object { -not $_.HasExited } | Stop-Process -Force
}
