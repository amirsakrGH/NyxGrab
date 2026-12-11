# Downloads pinned yt-dlp and ffmpeg/ffprobe into src\NyxGrab\Tools (needed before building or publishing).
# Every download is checked against a pinned SHA256, so a tampered or swapped file never reaches a release.
# To upgrade: change the version and hash together. yt-dlp lists hashes in SHA2-256SUMS on its release page;
# for ffmpeg, the same hash is in gyan.dev's ffmpeg-release-essentials.zip.sha256 and on the GyanD/codexffmpeg release.
# After an ffmpeg upgrade, also update the source links in THIRD_PARTY_NOTICES.md (GPL: link the exact version).
$ErrorActionPreference = 'Stop'
$ytdlpVersion  = '2026.12.06'
$ytdlpSha256   = 'ac8abef21e2c2a6a341cff7969b05497aad40390b22beb5ab1bd1cdcf8792df5'
$ffmpegVersion = '9.1'
$ffmpegSha256  = 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd'

$root  = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root 'src\NyxGrab\Tools'
New-Item -ItemType Directory -Force $tools | Out-Null

function Get-Verified([string]$url, [string]$sha256, [string]$out) {
    Invoke-WebRequest $url -OutFile $out
    $actual = (Get-FileHash $out -Algorithm SHA256).Hash
    if ($actual -ne $sha256) {
        Remove-Item $out -Force
        throw "SHA256 mismatch for $url`n expected $sha256`n got      $actual"
    }
}

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('nyx-tools-' + [guid]::NewGuid())
New-Item -ItemType Directory $tmp | Out-Null
try {
    # download to temp first so a failed check never leaves a bad exe in Tools
    $exe = Join-Path $tmp 'yt-dlp.exe'
    Get-Verified "https://github.com/yt-dlp/yt-dlp/releases/download/$ytdlpVersion/yt-dlp.exe" $ytdlpSha256 $exe
    Copy-Item $exe $tools -Force

    $zip = Join-Path $tmp 'ffmpeg.zip'
    Get-Verified "https://github.com/GyanD/codexffmpeg/releases/download/$ffmpegVersion/ffmpeg-$ffmpegVersion-essentials_build.zip" $ffmpegSha256 $zip
    Expand-Archive $zip -DestinationPath $tmp
    Get-ChildItem $tmp -Recurse -Include ffmpeg.exe, ffprobe.exe | Copy-Item -Destination $tools -Force
} finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }

Write-Host 'Tools ready:' (Get-ChildItem $tools).Name
