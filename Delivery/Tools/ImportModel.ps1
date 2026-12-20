# Offline installation from the Windows distribution or an existing local copy.
param([string]$Source)
$ErrorActionPreference = 'Stop'
$folder = Join-Path (Split-Path -Parent $PSScriptRoot) 'LocalAI'
$target = Join-Path $folder 'Qwen3.5-4B-Q4_K_M.gguf'
$expected = '00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4'
function Assert-TarotModelFile([string]$Path) {
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $expected) {
        throw "Model checksum mismatch at $Path. No existing model was replaced."
    }
}

if (Test-Path -LiteralPath $target -PathType Leaf) {
    Assert-TarotModelFile $target
    Write-Output 'Existing model verified.'
    return
}
if (-not $Source) { throw 'Pass -Source with the local path of Qwen3.5-4B-Q4_K_M.gguf.' }
$inputFile = Get-Item -LiteralPath $Source
if ($inputFile -isnot [IO.FileInfo]) { throw 'Select the GGUF file.' }
Assert-TarotModelFile $inputFile.FullName
[IO.Directory]::CreateDirectory($folder) | Out-Null
$partial = Join-Path $folder ([IO.Path]::GetRandomFileName() + '.part')
try {
    [IO.File]::Copy($inputFile.FullName, $partial, $false)
    Assert-TarotModelFile $partial
    [IO.File]::Move($partial, $target)
} finally {
    if (Test-Path -LiteralPath $partial -PathType Leaf) { Remove-Item -LiteralPath $partial }
}
Write-Output 'Local model installed and verified.'
