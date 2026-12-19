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

$http=[iMPrints.WinForms.Services.ApiClient].GetField('Http',[Reflection.BindingFlags]'NonPublic,Static').GetValue($null)
$http.BaseAddress=[uri]$env:IMPRINTS_TEST_URL
$main.Size=[Drawing.Size]::new(1366,768)
$nav=(fld $main _items)[[iMPrints.Domain.Security.Modules]::ReportingAnalytics]
$nav.GetType().GetMethod('OnClick',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($nav,@([EventArgs]::Empty))
$report=$hostPanel.Controls[0]
$limit=[datetime]::Now.AddSeconds(10)
while(!(fld $report model) -and [datetime]::Now -lt $limit){[Windows.Forms.Application]::DoEvents();Start-Sleep -Milliseconds 20}
if(!(fld $report model)){throw 'Reporting route did not load'}
"PASS navigation $($report.GetType())"
shot $main liveRoute
$chart=fld $report card8
$hit=(fld $chart hits)[0].Item1
$point=[Windows.Forms.MouseEventArgs]::new("Left",1,[int](($hit.X+3)*(fld $chart sx)),[int](($hit.Y+4)*(fld $chart sy)),0)
$timer=New-Object Windows.Forms.Timer
$timer.Interval=240
$script:checked=$false
$timer.add_Tick({
    $opened=[Windows.Forms.Application]::OpenForms | Where-Object Name -eq 'EvidenceForm' | Select-Object -First 1
    if($opened){
        $timer.Stop()
        try{
            $opened.WindowState='Normal'
            $opened.Size=[Drawing.Size]::new(1366,768)
            $script:checked=((fld $opened report).SelectionLabel -eq 'top' -and (fld $opened grid).Rows.Count -eq 25 -and (fld $opened create).Visible)
        }finally{$opened.Close()}
    }
})
$timer.Start()
$chart.GetType().GetMethod('OnMouseClick',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($chart,@($point.psobject.BaseObject))
$limit=[datetime]::Now.AddSeconds(12)
while(!$script:checked -and [datetime]::Now -lt $limit){[Windows.Forms.Application]::DoEvents();Start-Sleep -Milliseconds 20}
$timer.Dispose()
if(!$script:checked){throw 'Chart click failed'}
'PASS live WinForms point click, evidence key, matching rows and campaign access'
$http.Dispose()
[Windows.Forms.Application]::DoEvents()
$main.Dispose()
[Threading.SynchronizationContext]::SetSynchronizationContext($null)
'PASS disposed UI'
