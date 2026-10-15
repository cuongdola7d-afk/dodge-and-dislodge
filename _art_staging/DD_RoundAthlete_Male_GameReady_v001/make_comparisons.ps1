$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$comparisonFolder = 'F:\Dodge&Dislodge\dodge-and-dislodge\_art_staging\DD_RoundAthlete_Male_GameReady_v001\Previews'
$comparisonFont = New-Object System.Drawing.Font('Segoe UI', 20)
$comparisonSmallFont = New-Object System.Drawing.Font('Segoe UI', 11)
$comparisonInk = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(20,40,64))
$comparisonGreen = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(25,105,80))
try {
    foreach ($comparisonView in @('Front','Side','Back','ThreeQuarter')) {
        $comparisonBeforePath = Join-Path $comparisonFolder "Male_GameReady_v001_${comparisonView}_Before.png"
        $comparisonAfterPath = Join-Path $comparisonFolder "Male_GameReady_v001_${comparisonView}_After.png"
        $comparisonBefore = [System.Drawing.Image]::FromFile($comparisonBeforePath)
        $comparisonAfter = [System.Drawing.Image]::FromFile($comparisonAfterPath)
        $comparisonCanvas = New-Object System.Drawing.Bitmap(2048,1140)
        $comparisonGraphics = [System.Drawing.Graphics]::FromImage($comparisonCanvas)
        try {
            if ($comparisonBefore.Width -ne 1024 -or $comparisonAfter.Width -ne 1024) { throw 'Unexpected render resolution.' }
            $comparisonGraphics.Clear([System.Drawing.Color]::FromArgb(244,242,233))
            $comparisonGraphics.DrawString("${comparisonView} - BEFORE: 164,160 triangles",$comparisonFont,$comparisonInk,24,12)
            $comparisonGraphics.DrawString("${comparisonView} - AFTER: 89,608 triangles",$comparisonFont,$comparisonGreen,1048,12)
            $comparisonGraphics.DrawString('Export meshes only | Same cameras, lights, materials and render settings',$comparisonSmallFont,$comparisonInk,24,56)
            $comparisonGraphics.DrawImageUnscaled($comparisonBefore,0,86)
            $comparisonGraphics.DrawImageUnscaled($comparisonAfter,1024,86)
            $comparisonGraphics.DrawString('Geometry optimization only. Source silhouette, transforms and palette preserved. No rig or animation.',$comparisonSmallFont,$comparisonInk,24,1116)
            $comparisonTarget = Join-Path $comparisonFolder "Male_GameReady_v001_${comparisonView}_Compare.png"
            $comparisonCanvas.Save($comparisonTarget,[System.Drawing.Imaging.ImageFormat]::Png)
            Write-Output $comparisonTarget
        } finally {
            $comparisonGraphics.Dispose()
            $comparisonCanvas.Dispose()
            $comparisonBefore.Dispose()
            $comparisonAfter.Dispose()
        }
    }
} finally {
    $comparisonFont.Dispose()
    $comparisonSmallFont.Dispose()
    $comparisonInk.Dispose()
    $comparisonGreen.Dispose()
}
