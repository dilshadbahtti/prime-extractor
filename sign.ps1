# Signs a file with the publisher's own (self-signed) certificate, making it once if needed.
param([Parameter(Mandatory)][string]$File)
$ErrorActionPreference = 'Stop'
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object { $_.Subject -eq 'CN=Dilshad' -and $_.NotAfter -gt (Get-Date) } | Select-Object -First 1
if (-not $cert) { $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=Dilshad' -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(5) }
$r = Set-AuthenticodeSignature -FilePath $File -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
if (-not $r.SignerCertificate) { throw "not signed: $($r.StatusMessage)" }
"signed: $(Split-Path $File -Leaf)  by $($r.SignerCertificate.Subject)  timestamp=$([bool]$r.TimeStamperCertificate)"
