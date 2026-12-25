Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$script:xmlDirAR = "$PSScriptRoot\text\AR"
$script:xmlDirEN = "$PSScriptRoot\text\EN"
$script:is_english = $false
$script:is_loading_from_xml = $false

# Create text directories if they don't exist
if (-not (Test-Path $script:xmlDirAR)) {
    New-Item -ItemType Directory -Path $script:xmlDirAR | Out-Null
}
if (-not (Test-Path $script:xmlDirEN)) {
    New-Item -ItemType Directory -Path $script:xmlDirEN | Out-Null
}

$form = New-Object System.Windows.Forms.Form
$form.Text = "الردود التلقائية"
$icon_path = "$PSScriptRoot\ico\icon.ico"
$form.Icon = [System.Drawing.Icon]::ExtractAssociatedIcon($icon_path)
$background_image_path = "$PSScriptRoot\ico\Background.png"
$form.BackgroundImage = [system.drawing.image]::FromFile($background_image_path)
$form.BackgroundImageLayout = "Stretch"
$form.TopMost = $true
$form.StartPosition = 'Manual'
$form.FormBorderStyle = "None"
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$form.Width = 200
$form.Height = $screen.Height
$form.Left = $screen.Width - $form.Width
$form.Top = 0

$padding = 10

$close_button = New-Object System.Windows.Forms.Button
$close_button.Text = "X"
$close_button.Width = ($form.Width - ($padding * 4)) / 3
$close_button.Height = ($form.Width - ($form.Width / 4)) / 4
$close_button.Top = $padding
$close_button.Left = $form.Width - $close_button.Width - $padding
$close_button.BackColor = 'White'
$close_button.ForeColor = 'IndianRed'
$close_button.Font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Bold)
$close_button.Add_Click({ $form.Close() })
$form.Controls.Add($close_button)

$minimize_button = New-Object System.Windows.Forms.Button
$minimize_button.Text = "-"
$minimize_button.Width = ($form.Width - ($padding * 4)) / 3
$minimize_button.Height = ($form.Width - ($form.Width / 4)) / 4
$minimize_button.Top = $padding
$minimize_button.Left = ($form.Width / 2) - ($minimize_button.Width / 2)
$minimize_button.BackColor = 'White'
$minimize_button.Font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$minimize_button.Add_Click({ $form.WindowState = 'Minimized' })
$form.Controls.Add($minimize_button)

$add_button = New-Object System.Windows.Forms.Button
$add_button.Text = "+"
$add_button.Width = ($form.Width - ($padding * 4)) / 3
$add_button.Height = ($form.Width - ($form.Width / 4)) / 4
$add_button.Top = $form.Height - $add_button.Height - 10
$add_button.Left = ($form.Width / 2) - ($add_button.Width / 2)
$add_button.BackColor = 'White'
$add_button.Font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$add_button.Add_Click({ 
    Show-PhraseForm
})
$form.Controls.Add($add_button)

$form_title = New-Object System.Windows.Forms.Label
$form_title.Text = "فريق الدعم الفني"
$form_title.BackColor = 'Transparent'
$form_title.ForeColor = 'White'
$form_title.Font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$form_title.Width = $form_title.Text.Length * 12
$form_title.TextAlign = 'MiddleCenter'
$form_title.Height = 30
$form_title.Top = $form.Height / 15
$form_title.Left = ($form.Width / 2) - ($form_title.Width / 2)
$form.Controls.Add($form_title)

$panel_AR = New-Object System.Windows.Forms.FlowLayoutPanel
$panel_AR.Width = $form.Width + 20
$panel_AR.Height = $form.Height - ($form.Height / 6)
$panel_AR.Left = 5
$panel_AR.Top = $form.Height / 10
$panel_AR.BackColor = 'Transparent'
$panel_AR.Visible = $true
$panel_AR.AutoScroll = $true

$panel_EN = New-Object System.Windows.Forms.FlowLayoutPanel
$panel_EN.Width = $form.Width + 20
$panel_EN.Height = $form.Height - ($form.Height / 6)
$panel_EN.Left = 5
$panel_EN.Top = $form.Height / 10
$panel_EN.BackColor = 'Transparent'
$panel_EN.AutoScroll = $true
$panel_EN.Visible = $false

$form.Controls.Add($panel_AR)
$form.Controls.Add($panel_EN)

$delete_button = New-Object System.Windows.Forms.Button
$delete_button.Text = "حذف"
$delete_button.Width = ($form.Width - ($padding * 4)) / 3
$delete_button.Height = ($form.Width - ($form.Width / 4)) / 4
$delete_button.Left = $form.Width - $delete_button.Width - $padding
$delete_button.Top = $form.Height - $delete_button.Height - 10
$delete_button.BackColor = 'White'
$delete_button.Font = New-Object System.Drawing.Font("Segoe UI", 8, [System.Drawing.FontStyle]::Bold)
$delete_button.Add_Click({
    $delete_form = New-Object System.Windows.Forms.Form
    $delete_form.Text = if ($script:is_english) { "Select XML file to delete" } else { "اختر ملف XML لحذفه" }
    $delete_form.icon = $form.Icon
    $delete_form.Size = New-Object System.Drawing.Size(400, 300)
    $delete_form.StartPosition = "CenterScreen"
    $delete_form.TopMost = $true

    $listBox = New-Object System.Windows.Forms.ListBox
    $listBox.Location = New-Object System.Drawing.Point(10, 10)
    $listBox.Size = New-Object System.Drawing.Size(360, 200)
    $listBox.DisplayMember = "Name"

    $deleteButton = New-Object System.Windows.Forms.Button
    $deleteButton.Text = if ($script:is_english) { "Delete" } else { "حذف" }
    $deleteButton.Location = New-Object System.Drawing.Point(10, 220)
    $deleteButton.Size = New-Object System.Drawing.Size(360, 30)

    $currentXmlDir = if ($script:is_english) { $script:xmlDirEN } else { $script:xmlDirAR }
    $currentPanel = if ($script:is_english) { $panel_EN } else { $panel_AR }

    if (Test-Path $currentXmlDir) {
        Get-ChildItem -Path $currentXmlDir -Filter *.xml | Sort-Object CreationTime | ForEach-Object {
            $listBox.Items.Add([PSCustomObject]@{
                Name = $_.BaseName
                FullPath = $_.FullName
            })
        }
    }

    $deleteButton.Add_Click({
        if ($listBox.SelectedItem) {
            $selectedItem = $listBox.SelectedItem
            $pathToDelete = $selectedItem.FullPath
            try {
                $fileName = [System.IO.Path]::GetFileNameWithoutExtension($pathToDelete)
                $buttonToRemove = $currentPanel.Controls | Where-Object { $_.Text -eq $fileName }
                
                if ($buttonToRemove) {
                    $currentPanel.Controls.Remove($buttonToRemove)
                    $currentPanel.BeginInvoke([Action]{ 
                        $currentPanel.Invalidate()
                        $currentPanel.Update()
                        $currentPanel.Refresh()
                    })
                } else {
                    [System.Windows.Forms.MessageBox]::Show("لم يتم العثور على زر مطابق!", "تنبيه", "OK", "Warning")
                }

                Remove-Item $pathToDelete -Force
                $listBox.Items.Remove($selectedItem)
                $form.BeginInvoke([Action]{ $form.Refresh() })
            } catch {
                [System.Windows.Forms.MessageBox]::Show("فشل الحذف: $_", "خطأ", "OK", "Error")
            }
        } else {
            [System.Windows.Forms.MessageBox]::Show("اختر ملف أولًا", "تنبيه", "OK", "Warning")
        }
    })

    $delete_form.Controls.Add($listBox)
    $delete_form.Controls.Add($deleteButton)
    $delete_form.ShowDialog()
})
$form.Controls.Add($delete_button)

$language_button = New-Object System.Windows.Forms.Button
$language_button.Text = "EN"
$language_button.Width = ($form.Width - ($padding * 4)) / 3
$language_button.Height = ($form.Width - ($form.Width / 4)) / 4
$language_button.Left = $padding
$language_button.Top = $padding
$language_button.BackColor = 'White'
$language_button.Font = New-Object System.Drawing.Font("Segoe UI", 9, [System.Drawing.FontStyle]::Bold)
$language_button.Add_Click({
    $script:is_english = -not $script:is_english
    $panel_AR.Visible = -not $panel_AR.Visible
    $panel_EN.Visible = -not $panel_EN.Visible
    if ($script:is_english) {
        $language_button.Text = "AR"
        $form_title.Text = "UHB Support Team"
        $delete_button.Text = "Delete"
    } else {
        $language_button.Text = "EN"
        $form_title.Text = "فريق الدعم الفني"
        $delete_button.Text = "حذف"
    }
})
$form.Controls.Add($language_button)
$form.Controls.SetChildIndex($language_button, 0)

$direction_button = New-Object System.Windows.Forms.Button
$direction_button.Text = "<"
$direction_button.Width = ($form.Width - ($padding * 4)) / 3
$direction_button.Height = ($form.Width - ($form.Width / 4)) / 4
$direction_button.Left = $padding
$direction_button.Top = $form.Height - $direction_button.Height - 10
$direction_button.BackColor = 'White'
$direction_button.Font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$direction_button.Add_Click({
    if ($form.Left -eq $screen.Width - $form.Width) {
        $form.Left = 0
        $direction_button.Text = ">"
        $delete_button.Left = $padding
        $direction_button.Left = $form.Width - $direction_button.Width - $padding
    } else {
        $form.Left = $screen.Width - $form.Width
        $direction_button.Text = "<"
        $delete_button.Left = $form.Width - $delete_button.Width - $padding
        $direction_button.Left = $padding
    }
})
$form.Controls.Add($direction_button)

$tooltip = New-Object System.Windows.Forms.ToolTip

function Show-PhraseForm {
    $phrase_form = New-Object System.Windows.Forms.Form
    $phrase_form.Text = if ($script:is_english) { "Add Text" } else { "إضافة نص" }
    $phrase_form.Width = 500
    $phrase_form.Height = 285
    $phrase_form.FormBorderStyle = 'FixedDialog'
    $phrase_form.MaximizeBox = $false
    $phrase_form.MinimizeBox = $false
    $phrase_form.StartPosition = 'CenterScreen'
    $phrase_form.BackColor = 'White'

    $buttons_name_label = New-Object System.Windows.Forms.Label
    $buttons_name_label.Text = if ($script:is_english) { "Enter Button's Name" } else { "ادخل اسم زر النص" }
    $buttons_name_label.Font = New-Object System.Drawing.Font("Arial", 12, [System.Drawing.FontStyle]::Bold)
    $buttons_name_label.Width = 440
    $buttons_name_label.TextAlign = if (-not $script:is_english) { 'MiddleRight' } else { 'MiddleLeft' }
    $buttons_name_label.Top = 20
    $buttons_name_label.Left = 20
    $phrase_form.Controls.Add($buttons_name_label)

    $buttons_name_textbox = New-Object System.Windows.Forms.TextBox
    $buttons_name_textbox.Width = $buttons_name_label.Width
    $buttons_name_textbox.Top = $buttons_name_label.Bottom
    $buttons_name_textbox.Left = $buttons_name_label.Left
    $buttons_name_textbox.Font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Regular)
    $buttons_name_textbox.RightToLeft = if (-not $script:is_english) { 'Yes' } else { 'No' }
    $phrase_form.Controls.Add($buttons_name_textbox)

    $texts_label = New-Object System.Windows.Forms.Label
    $texts_label.Text = if ($script:is_english) { "Enter Texts" } else { "ادخل النص" }
    $texts_label.Font = New-Object System.Drawing.Font("Arial", 12, [System.Drawing.FontStyle]::Bold)
    $texts_label.Width = 440
    $texts_label.TextAlign = if (-not $script:is_english) { 'MiddleRight' } else { 'MiddleLeft' }
    $texts_label.Top = 100
    $texts_label.Left = 20
    $phrase_form.Controls.Add($texts_label)

    $texts_textbox = New-Object System.Windows.Forms.TextBox
    $texts_textbox.Width = $texts_label.Width
    $texts_textbox.Height = 60
    $texts_textbox.Top = $texts_label.Bottom
    $texts_textbox.Left = $texts_label.Left
    $texts_textbox.Font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Regular)
    $texts_textbox.Multiline = $true
    $texts_textbox.RightToLeft = if (-not $script:is_english) { 'Yes' } else { 'No' }
    $phrase_form.Controls.Add($texts_textbox)

    $ok_button = New-Object System.Windows.Forms.Button
    $ok_button.Text = if ($script:is_english) { "Save" } else { "حفظ" }
    $ok_button.Width = 100
    $ok_button.Top = $texts_textbox.Bottom + 20
    $ok_button.Left = $texts_textbox.Left
    $ok_button.DialogResult = 'OK'
    $ok_button.Add_Click({
        if ([string]::IsNullOrWhiteSpace($buttons_name_textbox.Text) -or [string]::IsNullOrWhiteSpace($texts_textbox.Text)) {
            [System.Windows.Forms.MessageBox]::Show("Please fill in both fields.", "Error", 'OK', 'Error')
            return
        }
        $name = $buttons_name_textbox.Text
        # تنظيف اسم الملف من الأحرف غير الصالحة
        $safeName = $name -replace '[\/:*?"<>|]', '_'
        if ($script:is_english) {
            Add-Button -name $name -tag $texts_textbox.Text -panel $panel_EN -fileName $safeName
        } else {
            Add-Button -name $name -tag $texts_textbox.Text -panel $panel_AR -fileName $safeName
        }
        $phrase_form.Close()
    })
    $phrase_form.Controls.Add($ok_button)

    $cancel_button = New-Object System.Windows.Forms.Button
    $cancel_button.Text = if ($script:is_english) { "Cancel" } else { "إلغاء" }
    $cancel_button.Width = 100
    $cancel_button.Top = $ok_button.Top
    $cancel_button.Left = $ok_button.Left + $ok_button.Width + 20
    $cancel_button.DialogResult = 'Cancel'
    $cancel_button.Add_Click({ $phrase_form.Close() })
    $phrase_form.Controls.Add($cancel_button)

    $phrase_form.ShowDialog()
}

function Add-Button {
    param (
        [string]$name,
        [string]$tag,
        [System.Windows.Forms.FlowLayoutPanel]$panel,
        [string]$fileName
    )

    $writing_button = New-Object System.Windows.Forms.Button
    $writing_button.Text = $name
    $writing_button.Font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Regular)
    $writing_button.Width = $panel.Width - 35
    $writing_button.Height = 40
    $writing_button.Tag = $tag
    $writing_button.Name = $fileName
    $tooltip.SetToolTip($writing_button, $tag)

    $writing_button.Add_Click({
        $form.Visible = $false
        Start-Sleep -Milliseconds 20
        foreach ($char in $this.Tag.ToCharArray()) {
            [System.Windows.Forms.SendKeys]::SendWait($char)
            Start-Sleep -Milliseconds 20
        }
        Start-Sleep -Milliseconds 20
        $form.Visible = $true
    })

    $panel.Controls.Add($writing_button)

    if (-not $script:is_loading_from_xml) {
        $language = if ($panel -eq $panel_AR) { "AR" } else { "EN" }
        Save-ButtonToXml -name $name -tag $tag -language $language -fileName $fileName
    }
}

function Save-ButtonToXml {
    param (
        [string]$name,
        [string]$tag,
        [string]$language,
        [string]$fileName
    )

    [xml]$xml = '<?xml version="1.0" encoding="utf-8"?><Button></Button>'
    $button = $xml.DocumentElement
    $displayNameElement = $xml.CreateElement("DisplayName")
    $displayNameElement.InnerText = $name
    $button.AppendChild($displayNameElement) | Out-Null
    $tagElement = $xml.CreateElement("Tag")
    $tagElement.InnerText = $tag
    $button.AppendChild($tagElement) | Out-Null
    $langElement = $xml.CreateElement("Language")
    $langElement.InnerText = $language
    $button.AppendChild($langElement) | Out-Null

    $xmlDir = if ($language -eq "AR") { $script:xmlDirAR } else { $script:xmlDirEN }
    if (-not (Test-Path $xmlDir)) {
        New-Item -ItemType Directory -Path $xmlDir | Out-Null
    }
    $xmlPath = Join-Path -Path $xmlDir -ChildPath "$fileName.xml"
    $xml.Save($xmlPath)
}

function Load-ButtonsFromXml {
    if (-not (Test-Path $script:xmlDirAR)) { New-Item -ItemType Directory -Path $script:xmlDirAR | Out-Null }
    if (-not (Test-Path $script:xmlDirEN)) { New-Item -ItemType Directory -Path $script:xmlDirEN | Out-Null }

    $script:is_loading_from_xml = $true

    # Load Arabic buttons, sorted by CreationTime
    Get-ChildItem -Path $script:xmlDirAR -Filter "*.xml" | Sort-Object CreationTime | ForEach-Object {
        [xml]$xml = Get-Content $_.FullName
        $displayName = $xml.Button.DisplayName
        if (-not $displayName) {
            $displayName = $xml.Button.Name
        }
        $tag = $xml.Button.Tag
        $fileName = [System.IO.Path]::GetFileNameWithoutExtension($_.FullName)
        Add-Button -name $displayName -tag $tag -panel $panel_AR -fileName $fileName
    }

    # Load English buttons, sorted by CreationTime
    Get-ChildItem -Path $script:xmlDirEN -Filter "*.xml" | Sort-Object CreationTime | ForEach-Object {
        [xml]$xml = Get-Content $_.FullName
        $displayName = $xml.Button.DisplayName
        if (-not $displayName) {
            $displayName = $xml.Button.Name
        }
        $tag = $xml.Button.Tag
        $fileName = [System.IO.Path]::GetFileNameWithoutExtension($_.FullName)
        Add-Button -name $displayName -tag $tag -panel $panel_EN -fileName $fileName
    }

    $script:is_loading_from_xml = $false
}

Load-ButtonsFromXml
[void]$form.ShowDialog()