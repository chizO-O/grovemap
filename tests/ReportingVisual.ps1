$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms,System.Drawing,System.Windows.Forms.DataVisualization
$bin='iMPrints.WinForms/bin/Debug/net481'
foreach($file in 'Newtonsoft.Json.dll','iMPrints.Domain.dll','iMPrints.WinForms.exe'){$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $bin $file)).Path)}
[Windows.Forms.Application]::EnableVisualStyles()
function fld($o,$s){$o.GetType().GetField($s,[Reflection.BindingFlags]'NonPublic,Instance').GetValue($o)}
function callMethod($o,$s){$o.GetType().GetMethod($s,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($o,$null)}
function shot($o,$s){[Windows.Forms.Application]::DoEvents(); $bmp=[Drawing.Bitmap]::new($o.Width,$o.Height);$o.DrawToBitmap($bmp,[Drawing.Rectangle]::new(0,0,$o.Width,$o.Height));$bmp.Save("$env:IMPRINTS_RENDER_PATH/$s.png",[Drawing.Imaging.ImageFormat]::Png);$bmp.Dispose()}
$login=New-Object iMPrints.Domain.Dtos.LoginResponse
$login.FullName='Test Operator'
$login.Token='fixture'
$login.Modules=[Collections.Generic.List[string]]::new()
foreach($name in 'CustomerManagement','PrintOrderManagement','LeadPipelineManagement','PromotionsRetentionsManagement','ReportingAnalytics','ProductInventoryManagement','EquipmentManagement'){$login.Modules.Add([iMPrints.Domain.Security.Modules]::$name)}
[iMPrints.WinForms.Services.Session]::Start($login)
$main=New-Object iMPrints.WinForms.Forms.MainForm
$main.Opacity=0;$main.ShowInTaskbar=$false;$main.WindowState='Normal';$main.FormBorderStyle='None';$main.Size=[Drawing.Size]::new(1366,768);$main.Show()
$hostPanel=fld $main pnlContent
$hostPanel.Controls.Clear()
$data=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$env:IMPRINTS_RENDER_PATH/overview.json"),[iMPrints.Domain.Dtos.ReportOverview])
$detail=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$env:IMPRINTS_RENDER_PATH/group.json"),[iMPrints.Domain.Dtos.DashboardDrilldownDto])
$report=New-Object iMPrints.WinForms.Forms.OverviewForm
$report.Bind($data,$detail.From,$detail.To)
(fld $main pnlTop).Visible=$false
(fld $main _items)[[iMPrints.Domain.Security.Modules]::ReportingAnalytics].Active=$true
$hostPanel.Controls.Add($report)
$report.Dock='Fill'
$report.Show()
$main.WindowState="Normal"
$main.Size=[Drawing.Size]::new(1366,768)
shot $main dash
$chart=fld $report card8
$hit=(fld $chart hits)[0].Item1
$point=[Windows.Forms.MouseEventArgs]::new("Left",1,[int](($hit.X+3)*(fld $chart sx)),[int](($hit.Y+4)*(fld $chart sy)),0)
$key=$chart.GetType().GetMethod("At",[Reflection.BindingFlags]'NonPublic,Instance').Invoke($chart,@($point)).EvidenceKey
if($key -ne $detail.SelectionLabel){throw 'Incorrect Pareto selection'}
"PASS Selected Pareto $key"
$view=[iMPrints.WinForms.Forms.Dialogs.EvidenceForm]::new($detail,$false)
$view.WindowState='Normal'
$view.FormBorderStyle='None'
$view.ShowInTaskbar=$false
$view.Opacity=0
$view.Show()
$view.Size=[Drawing.Size]::new(1366,768)
shot $view detail
"PASS rendered $($main.Size) $($view.Size)"
foreach($size in @(@(1366,768),@(1600,900),@(1920,1080))){
    $width=$size[0];$height=$size[1]
    foreach($window in @($main,$view)){
        $window.MaximumSize=[Drawing.Size]::new(2400,1500)
        $window.MinimumSize=[Drawing.Size]::new($width,$height)
        $window.Size=[Drawing.Size]::new($width,$height)
        [Windows.Forms.Application]::DoEvents()
        if($window.Width -ne $width -or $window.Height -ne $height){throw "Size mismatch $($window.Size)"}
    }
    $grid=fld $view grid
    if($grid.Rows.Count -ne $detail.RowCount){throw 'Incorrect row count'}
    $grid.FirstDisplayedScrollingRowIndex=$grid.Rows.Count-1
    if(!$grid.Rows[$grid.Rows.Count-1].Displayed){throw 'Last customer inaccessible'}
    $grid.FirstDisplayedScrollingRowIndex=0
    $footer=fld $view footer
    if(!$footer.ClientRectangle.Contains((fld $view create).Bounds)){throw 'Footer clipped'}
    $surface=fld $report surface
    foreach($card in $surface.Controls){
        if(!$surface.ClientRectangle.Contains($card.Bounds)){throw "Clipped $($card.Name) at $width"}
        foreach($other in $surface.Controls){
            if($other -ne $card -and $card.Bounds.IntersectsWith($other.Bounds)){throw "Bounds collision $($card.Name) $($other.Name)"}
        }
    }
    shot $main "dash$width"
    shot $view "detail$width"
    "PASS $width x $height, $($main.DeviceDpi) DPI, full matrix, last row and footer"
}
$draft=New-Object iMPrints.Domain.Dtos.PromotionDto
$draft.BiEvidenceJson=[IO.File]::ReadAllText("$env:IMPRINTS_RENDER_PATH/group.json")
$draft.Problem=$detail.AnalysisText
$draft.Solution=$detail.RecommendedAction
$draft.ReasonText=$detail.ImplicationText
$draft.TriggerKpiCode='M3'
$draft.BasisKey='V3'
$draft.EvidenceFrom=$detail.From
$draft.EvidenceTo=$detail.To
$editor=[iMPrints.WinForms.Forms.Dialogs.PromotionEditorForm]::new($draft,$true)
$editor.Opacity=0;$editor.ShowInTaskbar=$false;$editor.Show()
shot $editor campaign
$editor.Dispose()
$view.Dispose()
$main.Dispose()
