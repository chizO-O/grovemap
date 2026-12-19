$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms,System.Windows.Forms.DataVisualization
$bin=Join-Path $PSScriptRoot '../iMPrints.WinForms/bin/Debug/net481'
foreach($file in 'Newtonsoft.Json.dll','iMPrints.Domain.dll','iMPrints.WinForms.exe'){
    $asm=[Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $bin $file)).Path)
}
$method=$asm.GetType('iMPrints.WinForms.Forms.ReportingAnalyticsForm').GetMethod('BuildChart',[Reflection.BindingFlags]'NonPublic,Static')
foreach($kind in 'BoxPlot','Histogram','Line','Area','Funnel','StackedBar'){
    $graph=New-Object iMPrints.Domain.Dtos.DashboardGraphDto
    $graph.ChartType=$kind
    foreach($v in 0,25,50,75,90,99,100){
        $point=New-Object iMPrints.Domain.Dtos.DashboardPointDto
        $point.Label="P$v"
        $point.Value=$v
        $point.SecondaryValue=$v
        $point.EvidenceKey="D$v"
        $point.Band=if($kind -eq 'Histogram' -and $v -ge 50){'Percentile'}else{'Count'}
        $graph.Points.Add($point)
    }
    $chart=New-Object Windows.Forms.DataVisualization.Charting.Chart
    $chart.Size=[Drawing.Size]::new(570,320)
    $label=New-Object Windows.Forms.Label
    $stream=[IO.MemoryStream]::new()
    try{
        $method.Invoke($null,@($chart.psobject.BaseObject,$graph.psobject.BaseObject,$label.psobject.BaseObject,[Drawing.Color]::SteelBlue))
        $chart.SaveImage($stream,[Windows.Forms.DataVisualization.Charting.ChartImageFormat]::Png)
        if($stream.Length -lt 1000){throw 'Empty plot'}
        foreach($s in $chart.Series){foreach($pt in $s.Points){if(!$pt.Tag){throw 'Unbound point'}}}
        "PASS $kind"
    }finally{$stream.Dispose();$chart.Dispose();$label.Dispose()}
}