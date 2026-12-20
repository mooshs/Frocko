# Run with PowerShell 7 after reviewing a local build.
$ErrorActionPreference = 'Stop'
$file = Get-Item "$PSScriptRoot\..\review-0.18.0/final\Frocko-Setup-0.18.0-x64.exe"
$hash = (Get-FileHash $file.FullName).Hash.ToLowerInvariant()
$key = [Security.Cryptography.RSACng]::new()
try {
    $bytes = [Security.Cryptography.ProtectedData]::Unprotect(
        [IO.File]::ReadAllBytes('C:\Froggo\release-signing\frocko.key.dpapi'),$null,'CurrentUser')
    $key.FromXmlString([Text.Encoding]::UTF8.GetString($bytes))
    if ($key.ToXmlString($false) -cne (Get-Content "$PSScriptRoot\Frocko.public.xml" -Raw).Trim()) { throw 'Key mismatch' }
    $data = [Text.Encoding]::UTF8.GetBytes($file.Name + [char]10 + $hash)
    $sig = $key.SignData($data,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $stream = [IO.File]::Open($file.FullName+'.sig','CreateNew')
    try { $stream.Write($sig,0,$sig.Length) } finally { $stream.Dispose() }
    "$hash  $($file.Name)" | Set-Content ($file.FullName+'.sha256') -Encoding ascii
    $hash
} finally {
    if ($bytes) { [Array]::Clear($bytes,0,$bytes.Length) }
    $key.Dispose()
}
