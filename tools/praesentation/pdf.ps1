<#
.SYNOPSIS
    Speichert die Präsentationen als PDF neben die pptx (PowerPoint muss installiert sein). Die PDFs verlinkt README.md weit oben.
.EXAMPLE
    .\tools\praesentation\pdf.ps1                       # alle drei Präsentationen
.EXAMPLE
    .\tools\praesentation\pdf.ps1 docs\praesentation\woche\woche.pptx
#>
param([string[]] $Dateien = @(
    "docs\praesentation\VhsPerfekt-Praesentation.pptx",
    "docs\praesentation\woche\woche.pptx",
    "docs\praesentation\sicherheit-datenschutz-betrieb-vhsperfekt.pptx"))
$ErrorActionPreference = "Stop"
$wurzel = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$pp = New-Object -ComObject PowerPoint.Application
try {
    foreach ($d in $Dateien) {
        $pfad = if ([IO.Path]::IsPathRooted($d)) { $d } else { Join-Path $wurzel $d }
        $ziel = [IO.Path]::ChangeExtension($pfad, ".pdf")
        # Open(Datei, ReadOnly, Untitled, WithWindow); SaveAs 32 = ppSaveAsPDF
        $praes = $pp.Presentations.Open($pfad, -1, 0, 0)
        try { $praes.SaveAs($ziel, 32) } finally { $praes.Close() }
        Write-Host ("PDF: {0}" -f $ziel)
    }
} finally {
    $pp.Quit()
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($pp)
}
