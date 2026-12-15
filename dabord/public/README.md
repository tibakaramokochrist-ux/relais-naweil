# Dabord

**D'abord tes tâches, ensuite les réseaux.** Une application Windows pour les étudiants.

- **Tâches du jour.** Tant qu'il en reste pour aujourd'hui, TikTok, Instagram, YouTube, les jeux et les autres distractions choisies sont recouverts par un écran qui rappelle quoi finir.
- **Mode concentration.** Un écran « Prêt ? », puis une séance de 25, 45 ou 60 minutes. Sur papier, le minuteur prend tout l'écran. Sur le PC, il se range dans un coin. Une vraie pause de 10 minutes suit.
- **Temps d'écran.** Le temps passé par application et par site, avec les 7 derniers jours.
- **Emploi du temps.** Glisse ton fichier Excel, Word, PDF ou ta photo dans la fenêtre, et les cours sont importés. Si le fichier contient plusieurs feuilles ou plusieurs groupes de TD, tu choisis le tien et les cours communs sont gardés.
- **Cours lisibles d'un coup d'œil.** Une couleur par matière, une pour les professeurs, une pour les salles.
- **Programme.** Une semaine qui mélange les cours, les tâches selon leur date limite, les révisions et les passions.
- **Mode sombre et mode clair.** Par défaut, l'application suit le réglage de Windows.
- **Tes couleurs.** 8 palettes toutes faites, ou la tienne avec trois couleurs au choix. Chaque matière peut aussi avoir la couleur que tu veux. Si une couleur rend un texte difficile à lire, Dabord l'ajuste un peu.
- **Rappels.** Avant un cours, au début d'un créneau, et tant qu'une tâche du jour n'est pas faite.

![Mode sombre](apercu-sombre.png)

![Palette Regal](apercu-regal.png)

![Mode concentration](apercu-concentration.png)

![Écran de blocage](apercu-blocage.png)

## Installer

Il faut Windows 11 (ou Windows 10 à jour). Télécharge [Dabord.exe](https://github.com/tibakaramokochrist-ux/dabord/releases/latest/download/Dabord.exe), puis ouvre-le, il n'y a rien d'autre à installer. Il s'ajoute tout seul au menu Démarrer, pour le retrouver avec la recherche de Windows. Windows peut afficher un avertissement, car l'application n'a pas de signature payante. Fermer la fenêtre ne l'arrête pas : il reste près de l'horloge, clic droit puis Quitter.

Au premier lancement, Dabord se met au démarrage de Windows et te prévient. Il s'ouvre alors sans fenêtre, pour compter le temps d'écran. Ça se coupe dans Réglages.

## Mises à jour

À partir de la version 0.6, Dabord cherche une nouvelle version au lancement, puis une fois par jour. S'il en trouve une, il propose de l'installer en un clic et garde les tâches et les cours. Chaque version est signée : un fichier qui ne vient pas de Regal est refusé. La recherche se coupe dans Réglages.

## Vie privée

Tout reste sur le PC, dans `%APPDATA%\Dabord\donnees.json`. L'application se connecte à GitHub pour une seule chose : chercher et télécharger ses mises à jour. Aucune tâche, aucun cours ni temps d'écran n'est envoyé. Elle enregistre seulement le nom de l'application ou du site et la durée, jamais les pages, les messages ni les adresses complètes. L'historique est effacé après 60 jours.

## Limites

- L'étudiant peut toujours quitter l'application : elle aide à tenir, elle n'enferme pas.
- L'emploi du temps doit être un tableau avec les jours et les heures. Une photo penchée ou floue est mal lue.
- Les anciens fichiers `.xls` et `.doc` demandent qu'Excel ou Word soit installé. Les `.xlsx` et `.docx` n'ont besoin de rien.
- Les sites sont reconnus dans Chrome et Edge (essayés). Firefox, Brave, Opera et Vivaldi sont prévus mais pas encore essayés.
- Certains jeux en plein écran peuvent rester devant ; ils sont alors réduits au bout de quelques secondes.

## Qui l'a fait

Dabord est une création de Regal, réalisée en vibe coding : l'idée, les choix et les essais sont de Regal, le code a été écrit avec une IA.

## Droits

© 2026 Regal. Tous droits réservés. Dabord est gratuit à utiliser, mais ce n'est pas un logiciel open source. Il est interdit d'en copier le code, de le modifier, de le republier ou de s'en servir pour créer une autre application. Les règles complètes sont dans [LICENCE.txt](LICENCE.txt).
