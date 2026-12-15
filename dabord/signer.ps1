# Signe Dabord.exe pour les mises a jour : ecrit Dabord.sig a cote du programme.
# La cle privee reste sur ce PC, dans le dossier "cle". Ne jamais la publier ni l'envoyer.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
$cle = Join-Path $PSScriptRoot 'cle\cle-privee.xml'
$code = Join-Path $PSScriptRoot 'src\Cle.cs'
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider 3072
$rsa.PersistKeyInCsp = $false
if (Test-Path $cle) { $rsa.FromXmlString([IO.File]::ReadAllText($cle)) }
elseif (Test-Path $code) { throw "La cle privee manque : $cle. Remets ta copie de secours." }
else {
    New-Item -ItemType Directory -Force (Split-Path $cle) | Out-Null
    [IO.File]::WriteAllText($cle, $rsa.ToXmlString($true))
    [IO.File]::WriteAllText($code, "namespace Dabord`r`n{`r`n    /// <summary>La cle publique de Regal : elle verifie les mises a jour, elle ne permet pas d'en signer.</summary>`r`n    static class Cle { public const string Publique = `"$($rsa.ToXmlString($false))`"; }`r`n}`r`n")
    "Cle creee"
}
if (-not (Test-Path $Exe)) { "Pas de programme a signer"; return }
$Exe = (Resolve-Path $Exe).Path
$v = [Reflection.AssemblyName]::GetAssemblyName($Exe).Version.ToString(3)
$somme = (Get-FileHash $Exe -Algorithm SHA256).Hash
$sig = [Convert]::ToBase64String($rsa.SignData([Text.Encoding]::UTF8.GetBytes("Dabord`n$v`n$somme"), 'SHA256'))
$sortie = Join-Path (Split-Path $Exe) 'Dabord.sig'
[IO.File]::WriteAllText($sortie, "$v`n$somme`n$sig`n")
"Signe : version $v, $sortie"
