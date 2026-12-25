# A plain window with a text box. Mirrors what it receives into $Out so insert.ps1 can check it.
param([string]$Out)
Add-Type -AssemblyName System.Windows.Forms
$form = New-Object System.Windows.Forms.Form -Property @{ Text = 'Smoke target'; Width = 500; Height = 400; StartPosition = 'Manual' }
$box = New-Object System.Windows.Forms.TextBox -Property @{ Multiline = $true; Dock = 'Fill'; AcceptsTab = $true }
$box.Add_TextChanged({ [IO.File]::WriteAllText($Out, $box.Text) })
$form.Controls.Add($box)
$form.Add_Shown({ $form.Activate(); $box.Focus(); [IO.File]::WriteAllText("$Out.ready", '') })
[void]$form.ShowDialog()
