param([string]$DatabasePath, [string]$OutputPath)
$ErrorActionPreference = 'Stop'
$access = New-Object -ComObject Access.Application
try {
    $access.AutomationSecurity = 3
    $access.OpenCurrentDatabase($DatabasePath)
    $name = 'rpt(briefing)Branco_Folha1'
    $access.DoCmd.OpenReport($name, 1)
    $report = $access.Reports.Item($name)
    $controls = @()
    foreach ($control in $report.Controls) {
        $item = [ordered]@{}
        try { $item['ParentVisible'] = $control.Parent.Visible } catch { }
        foreach ($property in @('Name','ControlType','Section','Left','Top','Width','Height','Caption','ControlSource','FontName','FontSize','FontWeight','TextAlign','BackStyle','BackColor','ForeColor','BorderColor','BorderWidth','BorderStyle','Visible','SourceObject','Format')) {
            try { $item[$property] = $control.Properties.Item($property).Value } catch { }
        }
        $controls += $item
    }
    $sections = @()
    foreach ($index in @(1,3,0,4,2)) {
        try { $section=$report.Section($index); $sections += @{ Id=$index; Height=$section.Height; Visible=$section.Visible } } catch { }
    }
    @{ Width=$report.Width; Sections=$sections; Controls=$controls } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8
} finally {
    $access.Quit(2)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($access)
}
