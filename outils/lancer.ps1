# Lanceur de Relais : installe ce qui manque la première fois, puis propose un menu.
# On ne le lance pas directement : on double-clique sur LANCER-RELAIS.bat, à la racine du projet.
$ErrorActionPreference = 'Continue'  # on vérifie $LASTEXITCODE après chaque programme
$racine = Split-Path -Parent $PSScriptRoot
$venv = Join-Path $racine '.venv'
$py = Join-Path $venv 'Scripts\python.exe'
$correcteur = Join-Path $racine 'correcteur'
$dabord = Join-Path $racine 'dabord'
$exe = Join-Path $dabord 'Dabord-Relais.exe'
$demo = Join-Path $correcteur 'resultats\demo-6eB'
$Host.UI.RawUI.WindowTitle = 'Relais - lanceur'

function Etape($texte) { Write-Host ''; Write-Host "==> $texte" -ForegroundColor Cyan }
function Oui($question) { (Read-Host "$question (O/N)") -match '^[oOyY]' }

function Trouver-Python {
    foreach ($essai in @(@('py', '-3'), @('python'))) {
        $cmd = Get-Command $essai[0] -ErrorAction SilentlyContinue
        if (-not $cmd) { continue }
        # Le faux « python » de Windows (qui renvoie vers le Microsoft Store) ne répond pas True : il est écarté ici.
        $params = @($essai | Select-Object -Skip 1) + @('-c', 'import sys; print(sys.version_info >= (3, 10))')
        try { if ((& $cmd.Source @params 2>$null) -eq 'True') { return , $essai } } catch { }
    }
    return $null
}

function Installer {
    if (-not (Test-Path $py)) {
        Etape 'Première fois : préparation du correcteur (Python)'
        $python = Trouver-Python
        if (-not $python) {
            Write-Host 'Python 3.10 ou plus récent est introuvable sur ce PC.' -ForegroundColor Yellow
            if ((Get-Command winget -ErrorAction SilentlyContinue) -and (Oui 'Installer Python 3.13 maintenant avec winget (gratuit, environ 30 Mo) ?')) {
                winget install -e --id Python.Python.3.13 --accept-package-agreements --accept-source-agreements
                Write-Host 'Python est installé. Ferme cette fenêtre et double-clique à nouveau sur LANCER-RELAIS.bat.' -ForegroundColor Green
            } else {
                Write-Host 'Installe Python depuis https://www.python.org/downloads/ (coche « Add python.exe to PATH »), puis relance.'
            }
            Read-Host 'Entrée pour fermer'; exit 1
        }
        $cmd = (Get-Command $python[0]).Source
        $params = @($python | Select-Object -Skip 1) + @('-m', 'venv', $venv)
        & $cmd @params
        if ($LASTEXITCODE) { throw 'Création de l''environnement Python impossible.' }
    }
    & $py -c 'import cv2, numpy, PIL' 2>$null
    if ($LASTEXITCODE) {
        Etape 'Installation des bibliothèques du correcteur (environ 100 Mo, une seule fois)'
        & $py -m pip install --disable-pip-version-check -r (Join-Path $correcteur 'requirements.txt')
        if ($LASTEXITCODE) { throw 'Installation des bibliothèques impossible : vérifie la connexion Internet et relance.' }
    }
    $sources = Get-ChildItem (Join-Path $dabord 'src\*.cs')
    $neuf = -not (Test-Path $exe) -or ($sources | Where-Object { $_.LastWriteTime -gt (Get-Item $exe).LastWriteTime })
    if ($neuf) {
        Etape 'Fabrication de Dabord-Relais (application de l''élève)'
        & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $dabord 'build.ps1') -Sortie $exe
        if ($LASTEXITCODE) { throw 'Fabrication de Dabord-Relais impossible.' }
    }
}

function Correcteur([string[]]$arguments) {
    Push-Location $correcteur
    try { & $py @arguments } finally { Pop-Location }
}

Installer

while ($true) {
    Write-Host ''
    Write-Host '  RELAIS - chaque erreur a une cause' -ForegroundColor Green
    Write-Host '  --------------------------------------------'
    Write-Host '  1. Démonstration : classe de 6e B (données synthétiques)'
    Write-Host '  2. Corriger des feuilles avec la caméra (enseignant)'
    Write-Host '  3. Ouvrir la feuille-réponse à imprimer'
    Write-Host '  4. Ouvrir Dabord-Relais (élève)'
    Write-Host '  5. Console de crise (test surprise du jury)'
    Write-Host '  Q. Quitter'
    $choix = Read-Host 'Ton choix'
    try {
        switch -Regex ($choix) {
            '^1$' {
                Etape 'Classe de démonstration : 12 élèves inventés, résultats déjà corrigés'
                Write-Host 'Dans Dabord-Relais, glisse un fichier « 00X.relais.json » du dossier qui s''ouvre sur la fenêtre :'
                Write-Host 'note, vraie cause de l''erreur, conseils et séances de rattrapage.'
                Write-Host 'Le PDF « fiches-papier » est la version pour les élèves sans ordinateur.'
                Start-Process explorer.exe (Join-Path $demo 'paquets')
                Start-Process $exe
            }
            '^2$' {
                Etape 'Correction par caméra : fais passer les feuilles devant, Échap pour terminer'
                Correcteur @('scanner.py', '--evaluation', 'evaluations\fractions-6e-01.json', '--camera', '0')
                Write-Host 'Résultats : correcteur\resultats\fractions-6e-01\resultats.json'
            }
            '^3$' { Start-Process (Join-Path $correcteur 'feuille-fractions-6e.pdf') }
            '^4$' { Start-Process $exe }
            '^5$' {
                Correcteur @('crise.py', '--liste')
                $n = Read-Host 'Numéros des scénarios à lancer, séparés par des espaces (Entrée = tous)'
                $params = @('crise.py') + @($n -split '\s+' | Where-Object { $_ })
                Correcteur $params
            }
            '^[qQ]$' { exit 0 }
            default { Write-Host 'Choix inconnu.' -ForegroundColor Yellow }
        }
    } catch {
        Write-Host "Erreur : $($_.Exception.Message)" -ForegroundColor Red
    }
}
