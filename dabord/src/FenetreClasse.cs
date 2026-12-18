using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Dabord
{
    // La page « Classe » : la partie Relais de l'enseignant, dans la même fenêtre que Dabord.
    // Corriger les copies à la caméra, voir ce que la classe maîtrise et la vraie cause des erreurs,
    // puis envoyer à chaque élève son paquet, qui devient du temps de rattrapage dans son Dabord.
    partial class Fenetre
    {
        const int PageClasse = 5;

        string classeChoisie, sujetChoisi;
        int onglet; // résultats : 0 en bref, 1 notions, 2 idées fausses, 3 élèves ; actions : 4 corriger, 5 devoirs, 6 contrôle suivant, 7 envoyer
        bool occupe;
        int pret = -1; // -1 : pas encore vérifié, 0 : à préparer, 1 : prêt
        string travail = "";
        bool travailErreur;
        List<string> scenarios;

        /// <summary>
        /// Fait un travail long sans figer la fenêtre. L'action renvoie le message à afficher à la fin
        /// (commençant par « ! » si c'est un échec) ; elle peut annoncer ses étapes.
        /// </summary>
        void Travailler(string message, Func<Action<string>, string> action, Action fin)
        {
            if (occupe) return;
            occupe = true; travail = message; travailErreur = false;
            if (page == PageClasse) Dessiner();
            Action<string> etape = t => Dispatcher.BeginInvoke(new Action(() => { travail = t; if (page == PageClasse) Dessiner(); }));
            Task.Run(() => action(etape)).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                occupe = false;
                string r = t.Exception != null ? "!" + t.Exception.GetBaseException().Message : t.Result ?? "";
                travailErreur = r.StartsWith("!", StringComparison.Ordinal);
                travail = r.TrimStart('!');
                if (fin != null) fin();
                if (page == PageClasse) Dessiner();
            })));
        }

        void VerifierCorrecteur()
        {
            Travailler("Je vérifie le correcteur…", e =>
            {
                bool ok = Correcteur.Pret();
                if (ok) scenarios = Scenarios();
                pret = ok ? 1 : 0;
                return ok ? "" : "Le correcteur doit être préparé une fois sur ce PC avant de lire les copies.";
            }, null);
        }

        static List<string> Scenarios()
        {
            try { return Correcteur.Script("crise.py --liste", 60000).Where(l => l.Length > 2 && char.IsDigit(l[0]) && l.Contains(' ')).ToList(); }
            catch (InvalidOperationException) { return new List<string>(); }
        }

        void PreparerCorrecteur()
        {
            Travailler("Je prépare le correcteur…", e =>
            {
                string erreur = Correcteur.Preparer(e);
                if (erreur != null) return "!" + erreur;
                scenarios = Scenarios();
                pret = 1;
                return "Le correcteur est prêt. Il marche maintenant sans Internet.";
            }, null);
        }

        static void Montrer(string chemin)
        {
            try { Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { }
            catch (FileNotFoundException) { }
        }

        void CorrigerCamera()
        {
            string sujet = sujetChoisi;
            string dossier = Path.Combine(Correcteur.Resultats, Path.GetFileNameWithoutExtension(sujet));
            Travailler("La caméra s'ouvre. Passe les feuilles devant, une par une. Échap pour finir.", e =>
            {
                Correcteur.Script("scanner.py --evaluation \"" + sujet + "\" --camera 0 --sortie resultats", -1);
                BilanClasse b = BilanClasse.Lire(dossier, Correcteur.Evaluations);
                if (b == null || b.Eleves.Count == 0)
                    return "!Aucune feuille à cocher lue. Pour des copies écrites à la main, utilise « Montrer les copies à la caméra », plus haut. Pour une feuille à cocher, les 4 carrés noirs des coins doivent être visibles.";
                e(b.Eleves.Count + " copies corrigées. Je prépare les paquets des élèves…");
                Correcteur.Script("paquet.py --evaluation \"" + sujet + "\" --resultats \"" + Path.Combine(dossier, "resultats.json") + "\"");
                return b.Eleves.Count + " copies corrigées, et un paquet prêt pour chaque élève.";
            }, () => { classeChoisie = dossier; onglet = 0; });
        }

        void PreparerPaquets(BilanClasse b)
        {
            Travailler("Je prépare les paquets des élèves…", e =>
            {
                Correcteur.Script("paquet.py --evaluation \"" + Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json") + "\" --resultats \"" +
                    Path.Combine(b.Dossier, "resultats.json") + "\" --classe \"" + b.Classe + "\"");
                return "Un paquet est prêt pour chaque élève.";
            }, null);
        }

        /// <summary>Le professeur remplace ou annule la cause trouvée par l'IA (avis.py garde la trace des deux).</summary>
        void ChangerCause(BilanClasse b, EleveClasse x)
        {
            List<string> notions;
            try { notions = Correcteur.Script("avis.py --dossier \"" + b.Dossier + "\" --liste", 60000).Where(l => l.Contains("\t")).ToList(); }
            catch (Exception ex) { Question.Poser(this, "Changer la cause", ex.Message, "OK"); return; }
            List<string> choix = notions.Select(l => l.Substring(l.IndexOf('\t') + 1)).ToList();
            choix.Add("Aucune lacune");
            if (x.AvisProfesseur) choix.Add("Revenir au choix de l'IA");
            string actuelle = x.Cause == "" ? "aucune lacune" : x.Cause;
            int r = Question.Poser(this, "Élève " + x.Numero + " : la vraie cause",
                "Cause retenue : " + actuelle + (x.AvisProfesseur ? " (votre choix)." : " (proposée par l'IA).") +
                "\nVotre choix remplace celui de l'IA. Le rattrapage de l'élève est refait aussitôt, et la proposition de l'IA reste notée.", choix.ToArray());
            if (r < 0) return;
            string option = r < notions.Count ? "--cause " + notions[r].Substring(0, notions[r].IndexOf('\t'))
                : r == notions.Count ? "--cause aucune" : "--annuler";
            Travailler("J'enregistre votre choix et je refais le paquet de l'élève " + x.Numero + "…", e =>
                Correcteur.Script("avis.py --dossier \"" + b.Dossier + "\" --eleve " + x.Numero + " " + option, 60000).LastOrDefault() ?? "", null);
        }

        void ControleSuivant(BilanClasse b)
        {
            string sortie = Path.Combine(b.Dossier, "controle-suivant.json");
            List<string> pourquoi = new List<string>();
            Travailler("Je compose le contrôle suivant à partir des erreurs de la classe…", e =>
            {
                pourquoi.AddRange(Correcteur.Script("prochain_controle.py --evaluation \"" + Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json") + "\" --resultats \"" +
                    Path.Combine(b.Dossier, "resultats.json") + "\" --sortie \"" + sortie + "\""));
                return "L'IA propose un contrôle suivant. Relisez-le ci-dessous, modifiez ce que vous voulez, puis enregistrez.";
            }, () => { if (!travailErreur) { onglet = 6; edition = null; editionFichier = null; } });
        }

        /// <summary>Les devoirs d'entraînement (un par élève, d'après ses lacunes) et la mini-feuille d'interrogation de la classe.</summary>
        void FabriquerDevoirs(BilanClasse b)
        {
            string dossier = Path.Combine(b.Dossier, "entrainement");
            Travailler("Je fabrique un devoir d'entraînement pour chaque élève, et l'interrogation…", e =>
            {
                Correcteur.Script("devoirs.py --evaluation \"" + Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json") + "\" --resultats \"" +
                    Path.Combine(b.Dossier, "resultats.json") + "\" --classe \"" + b.Classe + "\"");
                return b.Eleves.Count + " devoirs d'entraînement et une interrogation proposés par l'IA. Relisez-les ci-dessous avant d'imprimer.";
            }, () => { if (!travailErreur) { onglet = 5; edition = null; editionFichier = null; } });
        }

        static Brush CouleurPart(double part) { return part >= 0.7 ? Ui.Accent : part >= 0.4 ? Ui.Ambre : Ui.Alerte; }

        static Grid Ligne(string nom, double part, Brush couleur, string detail, double largeurNom = 330)
        {
            TextBlock n = Ui.T(nom, 14.5), d = Ui.T(detail, 13.5, Ui.Gris);
            n.Width = largeurNom; d.Width = 130; d.TextAlignment = TextAlignment.Right;
            UIElement barre = Barre(part, couleur);
            barre.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            return Ui.Colonnes(new double[] { 0, 1, 0 }, n.Marge(0, 0, 14, 0), barre, d.Marge(14, 0, 0, 0)).Marge(0, 5, 0, 5);
        }

        StackPanel MaClasse()
        {
            StackPanel p = Entete("Ma classe", "Corriger vos copies, comprendre la vraie cause des erreurs, envoyer à chaque élève son rattrapage.");
            if (Correcteur.Racine == null)
            {
                p.Children.Add(Ui.Panneau(Ui.Pile(Sous("Le correcteur n'est pas là"),
                    Ui.T("Cette page a besoin du dossier « correcteur » du projet Relais. Lance l'application depuis le dossier du projet.", 15, Ui.Gris))));
                return p;
            }
            if (pret < 0 && !occupe) Dispatcher.BeginInvoke(new Action(VerifierCorrecteur));

            List<string> classes = Correcteur.Classes();
            if (classeChoisie == null || !classes.Contains(classeChoisie)) classeChoisie = classes.FirstOrDefault();
            BilanClasse b = classeChoisie == null ? null : BilanClasse.Lire(classeChoisie, Correcteur.Evaluations);
            List<string> sujets = Correcteur.Sujets();
            if (sujetChoisi == null || !sujets.Contains(sujetChoisi))
                sujetChoisi = sujets.FirstOrDefault(s => b != null && Path.GetFileNameWithoutExtension(s) == b.Evaluation) ?? sujets.FirstOrDefault();

            if (classes.Count > 1)
            {
                WrapPanel choix = Ui.Suite();
                foreach (string d in classes)
                {
                    string ici = d;
                    BilanClasse x = BilanClasse.Lire(d, Correcteur.Evaluations);
                    if (x != null) choix.Children.Add(Ui.Puce(x.Classe + " · " + x.Titre, "classe", d == classeChoisie, () => { classeChoisie = ici; sujetChoisi = null; Dessiner(); }));
                }
                p.Children.Add(choix.Marge(0, -6, 0, 16));
            }

            // Le haut de la page : trois chiffres, chacun avec son nom. Le reste est dans les onglets.
            if (b == null && onglet < 4) onglet = 4;
            if (b != null)
            {
                StackPanel h = Ui.Pile();
                bool demo = b.Id.StartsWith("demo", StringComparison.OrdinalIgnoreCase);
                WrapPanel ligne = Ui.Suite(Ui.T(b.Classe + "   ·   Contrôle « " + b.Titre + " »" + (b.Date != "" ? " du " + JourCourt(b.Date, "d MMMM") : ""), 16, Ui.Blanc, true));
                if (demo) ligne.Children.Add(Etiquette("Démonstration : élèves inventés", Pale(60), Ui.Blanc).Marge(14, 0, 0, 0));
                h.Children.Add(ligne);
                int sous = b.Eleves.Count(x => BilanClasse.Sur20(x) < 10);
                FrameworkElement moyenne = Tuile("Moyenne de la classe", b.Moyenne.ToString("0.0", Temps.Fr), "/20", "à ce contrôle", Ui.Blanc);
                FrameworkElement copies = Tuile("Copies corrigées", b.Eleves.Count.ToString(), "", sous == 0 ? "aucun élève sous 10/20" : sous + (sous > 1 ? " élèves" : " élève") + " sous 10/20", Ui.Blanc);
                Compte c = b.Causes.FirstOrDefault();
                FrameworkElement cause = c == null ? Tuile("Ce qui bloque vraiment", "Rien de commun", "", b.AvecPaquets ? "pas de lacune partagée" : "préparez les paquets (onglet Envoyer)", Ui.Blanc, 24)
                    : Tuile("Ce qui bloque vraiment", c.Nom, "", c.Nombre + (c.Nombre > 1 ? " élèves bloquent" : " élève bloque") + " sur cette notion de base", Ui.Jaune, 24);
                h.Children.Add(Ui.Colonnes(new double[] { 1, 1, 1.7 }, moyenne, copies.Marge(14, 0, 0, 0), cause.Marge(14, 0, 0, 0)).Marge(0, 18, 0, 0));
                if (b.AFaireVerifier > 0)
                    h.Children.Add(Etiquette(b.AFaireVerifier + (b.AFaireVerifier > 1 ? " copies ont" : " copie a") + " une réponse peu lisible : à vérifier avant d'envoyer (onglet " + (b.Manuscrit ? "Corriger" : "Élèves") + ").", Ui.Jaune, Ui.Nuit).Marge(0, 16, 0, 0));
                p.Children.Add(Ui.Electrique(h));
            }

            // Les onglets, en deux groupes : comprendre les résultats, puis agir.
            string[] noms = { "En bref", "Notions", "Idées fausses", "Élèves", "Corriger", "Devoirs et interro", "Contrôle suivant", "Envoyer" };
            WrapPanel onglets = Ui.Suite();
            for (int i = 0; i < noms.Length; i++)
            {
                if (i == 0 && b != null) onglets.Children.Add(Ui.T("RÉSULTATS", 12, Ui.Gris, true).Marge(0, 9, 10, 0));
                if (i == 4) onglets.Children.Add(Ui.T("ACTIONS", 12, Ui.Gris, true).Marge(b != null ? 22 : 0, 9, 10, 0));
                if (i < 4 && b == null) continue;
                int n = i;
                onglets.Children.Add(Ui.Puce(noms[i] + (i == 3 ? " (" + b.Eleves.Count + ")" : ""), "ongletclasse", onglet == i, () => { onglet = n; Dessiner(); }).Marge(0, 0, 8, 8));
            }
            p.Children.Add(onglets.Marge(0, 20, 0, 0));

            if (travail != "")
            {
                TextBlock g = Ui.Glyphe(occupe ? "" : travailErreur ? "" : "", 18, travailErreur ? Ui.Alerte : Ui.Accent);
                p.Children.Add(Ui.Panneau(Ui.Colonnes(new double[] { 0, 1 }, g.Marge(0, 0, 14, 0), Ui.T(travail, 15, null, true)), 18).Marge(0, 8, 0, 0));
            }

            if (onglet == 0)
            {
                // Les notes, et les vraies causes.
                int max = Math.Max(1, b.Tranches.Max());
                UniformGrid barres = new UniformGrid { Rows = 1, Height = 190 };
                for (int i = 0; i < 5; i++)
                {
                    TextBlock valeur = Ui.T(b.Tranches[i].ToString(), 13, Ui.Encre, true), nom = Ui.T(BilanClasse.NomsTranches[i], 13, Ui.Gris);
                    valeur.HorizontalAlignment = nom.HorizontalAlignment = HorizontalAlignment.Center;
                    Border colonne = new Border { Height = Math.Max(6, 120.0 * b.Tranches[i] / max), Width = 36, CornerRadius = new CornerRadius(10), Background = i < 2 ? Ui.Alerte : i == 2 ? Ui.Ambre : Ui.Bleu };
                    StackPanel col = Ui.Pile(valeur.Marge(0, 0, 0, 6), colonne, nom.Marge(0, 8, 0, 0));
                    col.VerticalAlignment = VerticalAlignment.Bottom;
                    barres.Children.Add(col);
                }
                StackPanel notes = Ui.Pile(Sous("Les notes").Marge(0, 0, 0, 2), Ui.T("Combien d'élèves ont eu chaque note, sur 20.", 13.5, Ui.Gris), barres);

                StackPanel causes = Ui.Pile(Sous("Les vraies causes").Marge(0, 0, 0, 2), Ui.T("La notion de base qui manque, derrière les erreurs.", 13.5, Ui.Gris).Marge(0, 0, 0, 12));
                if (b.Causes.Count == 0) causes.Children.Add(Ui.T(b.AvecPaquets ? "Aucune lacune nette dans cette classe." : "Préparez les paquets (onglet Envoyer) pour voir les causes.", 15, Ui.Gris));
                foreach (Compte c in b.Causes.Take(3))
                {
                    TextBlock n = Ui.Titre(c.Nombre.ToString(), 30, Ui.Accent);
                    n.Width = 52;
                    StackPanel t = Ui.Pile(Ui.T(c.Nom, 16, null, true), Ui.T(c.Nombre > 1 ? "élèves" : "élève", 13, Ui.Gris));
                    causes.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, n.Haut(), t).Marge(0, 4, 0, 10));
                }
                int autres = b.Causes.Skip(3).Sum(c => c.Nombre);
                if (autres > 0) causes.Children.Add(Ui.T("+ " + autres + (autres > 1 ? " élèves" : " élève") + " avec une autre cause (onglet Élèves).", 13.5, Ui.Gris).Marge(0, 2, 0, 0));
                p.Children.Add(Ui.Colonnes(new double[] { 1, 1 }, Ui.Panneau(notes), Ui.Panneau(causes).Marge(16, 0, 0, 0)).Marge(0, 16, 0, 0));
                p.Children.Add(Ui.Panneau(AFaireMaintenant(b)).Marge(0, 16, 0, 0));
            }
            if (onglet == 1) p.Children.Add(PanneauNotions(b).Marge(0, 16, 0, 0));
            if (onglet == 2) p.Children.Add(PanneauIdees(b).Marge(0, 16, 0, 0));
            if (onglet == 3) p.Children.Add(PanneauEleves(b).Marge(0, 16, 0, 0));
            if (onglet == 4) p.Children.Add(devoirNeuf != null ? PanneauCopies().Marge(0, 16, 0, 0) : Ui.Pile(PanneauCopies(), PanneauCorriger(b, sujets).Marge(0, 16, 0, 0)).Marge(0, 16, 0, 0));
            if (onglet == 5) p.Children.Add(PanneauDevoirs(b).Marge(0, 16, 0, 0));
            if (onglet == 6) p.Children.Add(PanneauControle(b).Marge(0, 16, 0, 0));
            if (onglet == 7) p.Children.Add(PanneauEnvoi(b).Marge(0, 16, 0, 0));
            return p;
        }

        static Brush Pale(byte alpha) { SolidColorBrush s = new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 255)); s.Freeze(); return s; }

        static Border Etiquette(string texte, Brush fond, Brush encre)
        {
            return new Border { Background = fond, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 3, 10, 4), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Child = Ui.T(texte, 13, encre, true) };
        }

        /// <summary>Un chiffre du haut de page : son nom en petit, le chiffre en grand, une précision dessous.</summary>
        static FrameworkElement Tuile(string nom, string valeur, string unite, string precision, Brush couleur, double taille = 44)
        {
            TextBlock v = Ui.Titre(valeur, taille, couleur);
            v.TextWrapping = TextWrapping.Wrap;
            StackPanel s = Ui.Pile(Ui.T(nom.ToUpperInvariant(), 12.5, Pale(200), true), unite == "" ? (UIElement)v.Marge(0, 6, 0, 4) : Ui.Rang(v, Ui.T(unite, 20, Pale(200), true).Marge(4, 0, 0, 7)).Marge(0, 6, 0, 4));
            ((FrameworkElement)s.Children[1]).VerticalAlignment = VerticalAlignment.Bottom;
            if (unite != "") ((StackPanel)s.Children[1]).Children[1].SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
            s.Children.Add(Ui.T(precision, 13.5, Pale(220)));
            return new Border { Background = Pale(28), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 16), Child = s };
        }

        static string JourCourt(string date, string format)
        {
            DateTime d;
            return DateTime.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) ? d.ToString(format, Temps.Fr) : date;
        }

        /// <summary>L'onglet Corriger : les trois gestes dans l'ordre, chacun expliqué.</summary>
        FrameworkElement PanneauCorriger(BilanClasse b, List<string> sujets)
        {
            StackPanel s = Ui.Pile(Sous("Autre façon : un QCM sur feuille à cocher, à la caméra").Marge(0, 0, 0, 14));
            string feuille = Path.Combine(Correcteur.Dossier, "feuille-fractions-6e.pdf");
            Button papier = Ui.Bouton("Ouvrir la feuille-réponse (PDF)", () => Montrer(feuille));
            papier.IsEnabled = File.Exists(feuille);
            s.Children.Add(Etape(1, "Imprimez la feuille-réponse", "C'est la feuille que chaque élève remplit pendant le contrôle : il écrit son numéro et noircit ses réponses. Les 4 carrés noirs des coins permettent à la caméra de la lire.", papier));

            WrapPanel choix = Ui.Suite();
            foreach (string f in sujets)
            {
                string ici = f;
                choix.Children.Add(Ui.Puce(Path.GetFileNameWithoutExtension(f), "sujet", f == sujetChoisi, () => { sujetChoisi = ici; Dessiner(); }).Marge(0, 0, 8, 0));
            }
            s.Children.Add(Etape(2, "Choisissez le sujet du contrôle", "Le sujet donne les bonnes réponses et les notions de chaque question.", choix));

            Button principal = pret == 0 ? Ui.Bouton("Préparer le correcteur", PreparerCorrecteur, "Fort") : Ui.Bouton("Corriger avec la caméra", CorrigerCamera, "Fort");
            principal.IsEnabled = !occupe && pret >= 0 && (pret == 0 || sujetChoisi != null);
            s.Children.Add(Etape(3, "Passez les copies devant la caméra", "Une copie à la fois. La note et la vraie cause de chaque élève apparaissent dans les onglets Résultats. Tout se fait sans Internet.", principal));
            if (b != null && b.SecondesParCopie > 0)
                s.Children.Add(Ui.T("Dernière correction : " + b.Eleves.Count + " copies, " + b.SecondesParCopie.ToString("0.0", Temps.Fr) + " s par copie.", 13, Ui.Gris).Marge(56, 4, 0, 0));
            return Ui.Panneau(s);
        }

        static FrameworkElement Etape(int n, string titre, string explication, UIElement geste)
        {
            TextBlock num = Ui.Titre(n.ToString(), 26, Ui.Accent); num.Width = 44;
            StackPanel t = Ui.Pile(Ui.T(titre, 17, null, true), Ui.T(explication, 14, Ui.Gris).Marge(0, 3, 0, 10));
            if (geste != null)
            {
                geste.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
                t.Children.Add(geste);
            }
            return Ui.Colonnes(new double[] { 0, 1 }, num.Haut(), t).Marge(0, 0, 0, 22);
        }

        int triEleves; // 0 : par numéro, 1 : à aider d'abord

        /// <summary>L'onglet Élèves : une carte par élève, rangées par numéro ou en commençant par ceux à aider.</summary>
        FrameworkElement PanneauEleves(BilanClasse b)
        {
            List<BilanClasse> autres = Correcteur.Classes().Where(d => d != b.Dossier).Select(d => BilanClasse.Lire(d, Correcteur.Evaluations))
                .Where(x => x != null && x.Classe == b.Classe).OrderBy(x => x.Date).ToList();
            WrapPanel tri = Ui.Suite(Ui.T("Ranger :", 14, Ui.Gris).Marge(0, 7, 10, 0),
                Ui.Puce("Par numéro", "trieleves", triEleves == 0, () => { triEleves = 0; Dessiner(); }).Marge(0, 0, 8, 0),
                Ui.Puce("Les plus en difficulté d'abord", "trieleves", triEleves == 1, () => { triEleves = 1; Dessiner(); }));
            IEnumerable<EleveClasse> ordre = triEleves == 1 ? b.Eleves.OrderBy(x => BilanClasse.Sur20(x)).ThenBy(x => x.Numero, StringComparer.Ordinal) : b.Eleves.OrderBy(x => x.Numero, StringComparer.Ordinal);
            UniformGrid grille = new UniformGrid { Columns = 3 };
            foreach (EleveClasse x in ordre) grille.Children.Add(CarteEleve(b, x, autres));
            return Ui.Pile(tri.Marge(0, 0, 0, 14), grille);
        }

        /// <summary>Trois gestes, dans l'ordre : ce que le professeur fait ensuite.</summary>
        StackPanel AFaireMaintenant(BilanClasse b)
        {
            StackPanel s = Ui.Pile(Sous("Et maintenant ?").Marge(0, 0, 0, 10));
            Compte c = b.Causes.FirstOrDefault();
            string[] etapes =
            {
                c == null ? "Aucune lacune commune : continuez le programme." : "Reprenez « " + c.Nom + " » avec toute la classe : c'est la cause n° 1.",
                b.AFaireVerifier > 0 ? "Vérifiez " + b.AFaireVerifier + (b.AFaireVerifier > 1 ? " copies peu lisibles" : " copie peu lisible") + " avant d'envoyer." : "Toutes les copies ont été lues sans doute.",
                b.AvecPaquets ? "Envoyez à chaque élève son rattrapage : onglet Envoyer." : "Préparez les paquets des élèves : onglet Envoyer.",
            };
            for (int i = 0; i < etapes.Length; i++)
            {
                TextBlock n = Ui.Titre((i + 1).ToString(), 24, Ui.Accent); n.Width = 40;
                s.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, n, Ui.T(etapes[i], 16)).Marge(0, 4, 0, 8));
            }
            return s;
        }

        /// <summary>Les notions rangées en trois groupes : à reprendre, fragiles, acquises.</summary>
        FrameworkElement PanneauNotions(BilanClasse b)
        {
            StackPanel s = Ui.Pile();
            string[] titres = { "À reprendre en classe", "Fragiles", "Acquises" };
            string[] sous = { "Moins de 4 élèves sur 10 la maîtrisent.", "Entre 4 et 7 élèves sur 10 la maîtrisent.", "Au moins 7 élèves sur 10 la maîtrisent." };
            Brush[] couleurs = { Ui.Alerte, Ui.Ambre, Ui.Accent };
            List<Compte>[] listes = { b.Notions.Where(c => c.Part < 0.4).ToList(), b.Notions.Where(c => c.Part >= 0.4 && c.Part < 0.7).ToList(), b.Notions.Where(c => c.Part >= 0.7).ToList() };
            for (int i = 0; i < 3; i++)
            {
                if (listes[i].Count == 0) continue;
                Border pastille = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = couleurs[i], Margin = new Thickness(0, 0, 10, 0) };
                StackPanel bloc = Ui.Pile(Ui.Rang(pastille, Ui.Titre(titres[i] + " (" + listes[i].Count + ")", 21)), Ui.T(sous[i], 13.5, Ui.Gris).Marge(24, 2, 0, 12));
                foreach (Compte c in listes[i]) bloc.Children.Add(Ligne(c.Nom, c.Part, couleurs[i], c.Detail));
                s.Children.Add(Ui.Panneau(bloc).Marge(0, 0, 0, 16));
            }
            return s;
        }

        /// <summary>Les idées fausses regroupées par notion : une carte par notion, une barre par idée fausse.</summary>
        FrameworkElement PanneauIdees(BilanClasse b)
        {
            if (b.Erreurs.Count == 0) return Ui.Panneau(Ui.T("Aucune idée fausse repérée.", 15, Ui.Gris));
            UniformGrid g = new UniformGrid { Columns = 2 };
            foreach (IGrouping<string, Compte> gr in b.Erreurs.GroupBy(c => c.Groupe).OrderByDescending(x => x.Sum(c => c.Nombre)))
            {
                int total = gr.Sum(c => c.Nombre);
                StackPanel carte = Ui.Pile(Ui.T(gr.Key, 18, null, true), Ui.T(total + (total > 1 ? " erreurs" : " erreur") + " de ce type dans la classe", 13, Ui.Gris).Marge(0, 2, 0, 12));
                foreach (Compte c in gr.OrderByDescending(c => c.Nombre))
                {
                    TextBlock nb = Ui.Titre(c.Nombre.ToString(), 26, Ui.Jaune); nb.Width = 44;
                    UIElement barre = Barre(c.Part, Ui.Jaune); barre.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 6, 0, 0));
                    StackPanel droite = Ui.Pile(Ui.T(c.Nom, 14.5), barre);
                    carte.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, nb.Haut(), droite).Marge(0, 4, 0, 10));
                }
                g.Children.Add(Ui.Panneau(carte).Marge(0, 0, 16, 16));
            }
            return Ui.Pile(Ui.T("Le nombre : combien d'élèves ont cette idée fausse.", 14, Ui.Gris).Marge(0, 0, 0, 12), g);
        }

        /// <summary>Un élève, une carte : le contrôle et sa note, ses autres notes, sa vraie cause, et les gestes.</summary>
        FrameworkElement CarteEleve(BilanClasse b, EleveClasse x, List<BilanClasse> autres)
        {
            double sur20 = BilanClasse.Sur20(x);
            Brush couleur = sur20 < 10 ? Ui.Alerte : sur20 < 14 ? Ui.Ambre : Ui.Accent;
            StackPanel c = Ui.Pile();
            Grid tete = Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Élève " + x.Numero, 17, null, true), RecuBadge(b, x));
            c.Children.Add(tete);

            // La note, avec ce qu'elle est : la note de CE contrôle.
            StackPanel quoi = Ui.Pile(Ui.T("Note au contrôle", 12.5, Ui.Gris), Ui.T("« " + b.Titre + " »" + (b.Date != "" ? ", " + JourCourt(b.Date, "d MMM") : ""), 13.5, null, true));
            TextBlock note = Ui.Titre(x.Note + "/" + x.Sur, 30, couleur);
            note.VerticalAlignment = VerticalAlignment.Center;
            c.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, quoi, note.Marge(10, 0, 0, 0)).Marge(0, 10, 0, 0));

            // Ses autres contrôles dans cette classe, et la moyenne quand il y en a plusieurs.
            List<Tuple<string, EleveClasse>> notes = autres.Select(a => Tuple.Create(a.Titre + (a.Date != "" ? ", " + JourCourt(a.Date, "d MMM") : ""), a.Eleves.FirstOrDefault(e => e.Numero == x.Numero)))
                .Where(t => t.Item2 != null).ToList();
            foreach (Tuple<string, EleveClasse> t in notes)
                c.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, Ui.T(t.Item1, 13, Ui.Gris), Ui.T(t.Item2.Note + "/" + t.Item2.Sur, 13.5, null, true)).Marge(0, 4, 0, 0));
            if (notes.Count > 0)
            {
                double m = (sur20 + notes.Sum(t => BilanClasse.Sur20(t.Item2))) / (notes.Count + 1);
                c.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Moyenne sur " + (notes.Count + 1) + " contrôles", 13.5, null, true), Ui.T(m.ToString("0.0", Temps.Fr) + "/20", 14, null, true)).Marge(0, 6, 0, 0));
            }

            c.Children.Add(new Border { Height = 1, Background = Ui.Trait, Margin = new Thickness(0, 12, 0, 10) });
            c.Children.Add(Ui.T("Ce qui le bloque", 12.5, Ui.Gris));
            c.Children.Add(Ui.T(x.Cause == "" ? "Pas de lacune nette" : x.Cause, 15, x.Cause == "" ? Ui.Gris : null, x.Cause != "").Marge(0, 2, 0, 0));
            string etiquette = x.AvisProfesseur ? "votre choix" : x.Cause == "" ? "" : x.CauseCertaine ? "trouvé par l'IA" : "piste de l'IA, à confirmer";
            if (etiquette != "") c.Children.Add(Ui.T(etiquette, 12.5, x.AvisProfesseur ? Ui.Accent : Ui.Gris).Marge(0, 2, 0, 0));
            if (x.AVerifier > 0) c.Children.Add(Etiquette("réponse peu lisible, à vérifier", Ui.Ambre, Ui.Nuit).Marge(0, 8, 0, 0));

            EleveClasse ici = x;
            WrapPanel gestes = Ui.Suite();
            Button changer = Ui.Bouton("Changer la cause", () => ChangerCause(b, ici), "Lien");
            changer.IsEnabled = x.Paquet != "" && !occupe;
            Button devoir = Ui.Bouton("Son devoir", () => { onglet = 5; devoirChoisi = ici.Numero; Dessiner(); }, "Lien");
            Button voir = Ui.Bouton("Voir comme l'élève", () => ImporterPaquet(ici.Paquet), "Lien");
            voir.IsEnabled = x.Paquet != "";
            gestes.Children.Add(changer.Marge(0, 0, 12, 0));
            gestes.Children.Add(devoir.Marge(0, 0, 12, 0));
            gestes.Children.Add(voir);
            c.Children.Add(gestes.Marge(-8, 10, 0, 0));
            Border carte = Ui.Panneau(c, 18, Ui.Creux);
            carte.Margin = new Thickness(0, 0, 12, 12);
            return carte;
        }

        /// <summary>La console de crise : réservée à l'administrateur (et au test surprise du jury).</summary>
        StackPanel PageDeCrise()
        {
            StackPanel p = Entete("Console de crise", "Pour l'administrateur : rejouer une panne sur la classe de démonstration et voir ce que Relais garde.");
            if (Correcteur.Racine == null) { p.Children.Add(Ui.Panneau(Ui.T("Le dossier « correcteur » du projet est introuvable.", 15, Ui.Gris))); return p; }
            if (pret < 0 && !occupe) Dispatcher.BeginInvoke(new Action(VerifierCorrecteur));
            StackPanel crise = Ui.Pile(Sous("Les scénarios").Marge(0, 0, 0, 2),
                Ui.T("Chaque bouton ouvre une fenêtre qui joue la panne, puis dit si Relais tient.", 13.5, Ui.Gris).Marge(0, 0, 0, 12));
            if (pret != 1 || scenarios == null || scenarios.Count == 0)
                crise.Children.Add(Ui.T(pret == 1 ? "Aucun scénario trouvé." : "Prépare le correcteur pour lancer les scénarios.", 14.5, Ui.Gris));
            else
            {
                WrapPanel s = Ui.Suite();
                foreach (string l in scenarios)
                {
                    string numero = l.Substring(0, l.IndexOf(' ')), nom = l.Substring(l.IndexOf(' ') + 1);
                    s.Children.Add(Ui.Bouton(numero + ". " + nom, () => Correcteur.Console("Relais - console de crise", "crise.py " + numero)).Marge(0, 0, 10, 10));
                }
                crise.Children.Add(s);
            }
            p.Children.Add(Ui.Panneau(crise));
            return p;
        }
    }
}
