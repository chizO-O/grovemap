$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
$bin=Join-Path $PSScriptRoot '../iMPrints.WinForms/bin/Debug/net481'
foreach($file in 'Newtonsoft.Json.dll','iMPrints.Domain.dll','iMPrints.WinForms.exe'){
    $asm=[Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $bin $file)).Path)
}
[Windows.Forms.Application]::EnableVisualStyles()
function Read-ControlField($form,$name){
    $form.GetType().GetField($name,[Reflection.BindingFlags]'NonPublic,Instance').GetValue($form)
}
function Show-TestWindow($form){
    $form.ShowInTaskbar=$false
    $form.Opacity=0
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    if(!$form.Visible -or !$form.IsHandleCreated){throw 'No native form'}
}
$login=New-Object iMPrints.WinForms.Forms.LoginForm
try{ Show-TestWindow $login; 'PASS native login window' }finally{$login.Dispose()}
$order=New-Object iMPrints.WinForms.Forms.PrintOrderManagementForm
try{
    $tabs=Read-ControlField $order tabs
    if($tabs.TabPages.Text -notcontains 'Quotations' -or $tabs.TabPages.Text -notcontains 'Delivery'){throw 'Order tools missing'}
    'PASS order tab construction'
}finally{$order.Dispose()}
$request=New-Object iMPrints.WinForms.Models.InsightRequest
$request.Title="Order value"
$request.Code="G1"
$request.Key="P50"
$request.SnapshotJson='{"Code":"G1","Kind":"G","Title":"Median","FinalValue":"42","SelectionValue":42,"RowCount":1,"Columns":[{"Name":"OrderId","Header":"Order"}],"Rows":[{"Cells":{"OrderId":"42"}}]}'
$insight=New-Object iMPrints.WinForms.Forms.Dialogs.InsightDialog -ArgumentList $request
try{
    Show-TestWindow $insight
    $route=Read-ControlField $insight route
    $tabs=Read-ControlField $insight tabs
    if(!$route.Visible -or !$route.Enabled){throw "Drill link missing $($route.Text)"}
    $route.PerformClick()
    if($tabs.SelectedTab.Name -ne 'tabReport'){throw 'Point did not open records'}
    if((Read-ControlField $insight dgvReport).Rows.Count -lt 1){throw 'Missing records'}
    (Read-ControlField $insight back).PerformClick()
    if($tabs.SelectedTab.Name -ne 'tabAnalysis'){throw 'Back failed'}
    'PASS snapshot point to records and back'
}finally{$insight.Dispose()}
$request.Key=''
$insight=New-Object iMPrints.WinForms.Forms.Dialogs.InsightDialog -ArgumentList $request
try{
    Show-TestWindow $insight
    (Read-ControlField $insight route).PerformClick()
    if((Read-ControlField $insight tabs).SelectedTab.Name -ne 'tabHow'){throw 'Summary did not open derivation'}
    'PASS snapshot summary to derivation'
}finally{$insight.Dispose()}
