# Downloads yt-dlp, ffmpeg/ffprobe and the Cairo font into src\NyxGrab (needed before building or publishing).
$ErrorActionPreference = 'Stop'
$root  = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root 'src\NyxGrab\Tools'
$fonts = Join-Path $root 'src\NyxGrab\Resources\Fonts'
New-Item -ItemType Directory -Force $tools, $fonts | Out-Null

Invoke-WebRequest 'https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe' -OutFile (Join-Path $tools 'yt-dlp.exe')
Invoke-WebRequest 'https://github.com/google/fonts/raw/main/ofl/cairo/Cairo%5Bslnt%2Cwght%5D.ttf' -OutFile (Join-Path $fonts 'Cairo.ttf')

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('nyx-ffmpeg-' + [guid]::NewGuid())
New-Item -ItemType Directory $tmp | Out-Null
try {
    $zip = Join-Path $tmp 'ffmpeg.zip'
    Invoke-WebRequest 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip' -OutFile $zip
    Expand-Archive $zip -DestinationPath $tmp
    Get-ChildItem $tmp -Recurse -Include ffmpeg.exe, ffprobe.exe | Copy-Item -Destination $tools -Force
} finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }

Write-Host 'Tools ready:' (Get-ChildItem $tools).Name
