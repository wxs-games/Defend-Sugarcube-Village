Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(128,128)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode='AntiAlias'
function Draw-CratePanel($fill,$coords){
    $points=[Drawing.Point[]]@(for($i=0;$i -lt $coords.Length;$i+=2){[Drawing.Point]::new($coords[$i],$coords[$i+1])})
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($fill))
    $g.FillPolygon($brush,$points)
    $brush.Dispose()
}
Draw-CratePanel '#171832' @(3,29,70,6,125,25,125,98,59,125,3,104)
Draw-CratePanel '#ffe3ab' @(10,31,70,11,118,26,59,47)
Draw-CratePanel '#dea458' @(8,35,56,51,56,118,8,101)
Draw-CratePanel '#a36332' @(61,51,120,31,120,95,61,118)
Draw-CratePanel '#824121' @(8,85,56,102,56,109,8,92)
Draw-CratePanel '#65412d' @(61,102,120,80,120,88,61,110)
Draw-CratePanel '#495775' @(26,41,40,46,40,112,26,107)
Draw-CratePanel '#9196aa' @(26,37,86,17,99,21,40,42)
Draw-CratePanel '#ffedd0' @(74,55,104,44,104,63,74,74)
$bmp.Save((Join-Path $PWD 'Assets/Resources/Outpost/Parcel.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
