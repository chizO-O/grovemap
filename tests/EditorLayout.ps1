$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
$bin=Join-Path $PSScriptRoot '../iMPrints.WinForms/bin/Debug/net481'
foreach($file in 'Newtonsoft.Json.dll','iMPrints.Domain.dll','iMPrints.WinForms.exe'){
    $asm=[Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $bin $file)).Path)
}
[Windows.Forms.Application]::EnableVisualStyles()
foreach($name in 'Promotion','Retention'){
    $type=$asm.GetType("iMPrints.WinForms.Forms.Dialogs.${name}EditorForm",$true)
    foreach($new in $true,$false){
        if($name -eq 'Retention'){
            $form=[iMPrints.WinForms.Forms.Dialogs.RetentionEditorForm]::new($null,$new,[iMPrints.Domain.Dtos.CustomerLookupDto[]]@(),[iMPrints.Domain.Dtos.PromotionDto[]]@())
        }else{$form=[Activator]::CreateInstance($type,@($null,$new))}
        try {
            function Get-FieldControl($key){$type.GetField($key,'NonPublic,Instance').GetValue($form)}
            $grid=Get-FieldControl table
            $footer=Get-FieldControl pnlButtons
            $save=Get-FieldControl btnSave
            $cancel=Get-FieldControl btnCancel
            $form.ShowInTaskbar=$false
            $form.Opacity=0
            $form.Show()
            [Windows.Forms.Application]::DoEvents()
            if(!$form.Visible){throw 'Window failed to open'}
            foreach($size in @(@(920,720),@(700,540),@(1210,810))){
                $form.Size=[Drawing.Size]::new($size[0],$size[1])
                $form.PerformLayout()
                $grid.PerformLayout()
                $footer.PerformLayout()
                if(!$footer.ClientRectangle.Contains($save.Bounds) -or !$footer.ClientRectangle.Contains($cancel.Bounds) -or $save.Bounds.IntersectsWith($cancel.Bounds)){throw "Footer clipped $name $size $($save.Bounds) $($cancel.Bounds)"}
                $errorLabel=Get-FieldControl lblError
                if(!$errorLabel.Visible -or $errorLabel.Height -lt 32 -or $errorLabel.Bottom -gt $footer.Top -or $errorLabel.Top -lt $grid.Bottom){throw 'Validation clipped'}
                if($grid.Bottom -gt $footer.Top -or $grid.Top -lt (Get-FieldControl lblTitle).Bottom){throw 'Docking collision'}
                foreach($key in 'btnSuggest','lblReasonCount','lblKpi','txtReason','dtpFrom','dtpTo','txtEvidence'){
                    $control=Get-FieldControl $key
                    if($control.Parent -ne $grid -or $control.Height -lt 16 -or $control.Width -lt 50){throw "Missing $name $key $($control.Bounds)"}
                }
                foreach($c in $grid.Controls){
                    foreach($other in $grid.Controls){
                        if($c -ne $other -and $c.Bounds.IntersectsWith($other.Bounds)){throw "Overlapping $($c.Text) $($other.Text)"}
                    }
                }
                $image=[Drawing.Bitmap]::new($form.Width,$form.Height)
                try {$form.DrawToBitmap($image,[Drawing.Rectangle]::new(0,0,$image.Width,$image.Height))
                    if($env:IMPRINTS_TEST_RENDER -and $new -and $size[0] -eq 920){$image.Save((Join-Path $env:IMPRINTS_TEST_RENDER "$name.png"),[Drawing.Imaging.ImageFormat]::Png)}
                } finally {$image.Dispose()}
                "PASS $name new=$new size=$size"
            }
        } finally {$form.Dispose()}
    }
}
