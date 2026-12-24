# Optional reconstruction of the icon generation step. Build.ps1 uses the supplied original.
Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.Clear([Drawing.Color]::FromArgb(156,255,49))
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$font=[Drawing.Font]::new('Segoe UI',32,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$format=[Drawing.StringFormat]::new()
$format.Alignment='Center'
$format.LineAlignment='Center'
$g.DrawString('1up',$font,[Drawing.Brushes]::Black,[Drawing.RectangleF]::new(-3,-3,70,64),$format)
$ic=[Drawing.Icon]::FromHandle($bmp.GetHicon())
New-Item -ItemType Directory -Force "$PSScriptRoot\rebuilt" | Out-Null
$stream=[IO.File]::Create("$PSScriptRoot\rebuilt\1up.ico")
$ic.Save($stream)
$stream.Close()
$g.Dispose()
$bmp.Dispose()
