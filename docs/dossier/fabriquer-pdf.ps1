# Refait les deux PDF du code source avec Edge (déjà dans Windows).
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$docs = Split-Path $PSScriptRoot
foreach ($x in @('code-source', 'CODE-SOURCE-EXPLIQUE'), @('algorithmes', 'ALGORITHMES')) {
    $page = ([Uri](Join-Path $PSScriptRoot "$($x[0]).html")).AbsoluteUri
    $sortie = Join-Path $docs "$($x[1]).pdf"
    Start-Process $edge -Wait -ArgumentList '--headless=new', '--disable-gpu', '--no-pdf-header-footer', "--print-to-pdf=`"$sortie`"", $page
    "OK : $sortie"
}
