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
        int onglet; // 0 en bref, 1 notions, 2 idées fausses, 3 élèves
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
                    return "!Aucune copie lue. Vérifie que la caméra est branchée et que les 4 carrés noirs des coins de la feuille sont visibles.";
                e(b.Eleves.Count + " copies corrigées. Je prépare les paquets des élèves…");
                Correcteur.Script("paquet.py --evaluation \"" + sujet + "\" --resultats \"" + Path.Combine(dossier, "resultats.json") + "\"");
                return b.Eleves.Count + " copies corrigées, et un paquet prêt pour chaque élève.";
            }, () => classeChoisie = dossier);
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
                return "Le contrôle suivant est prêt : " + Path.ChangeExtension(sortie, ".sujet.pdf");
            }, () =>
            {
                if (travailErreur) return;
                Montrer(Path.ChangeExtension(sortie, ".sujet.pdf"));
                string raisons = string.Join("\n", pourquoi.Where(l => l.StartsWith("  ", StringComparison.Ordinal)).Select(l => l.Trim()));
                if (raisons != "") Question.Poser(this, "Pourquoi ces questions", "Le contrôle insiste sur les vraies causes de la classe :\n\n" + raisons, "OK");
            });
        }

        /// <summary>Les devoirs d'entraînement (un par élève, d'après ses lacunes) et la mini-feuille d'interrogation de la classe.</summary>
        void FabriquerDevoirs(BilanClasse b)
        {
            string dossier = Path.Combine(b.Dossier, "entrainement");
            Travailler("Je fabrique un devoir d'entraînement pour chaque élève, et l'interrogation…", e =>
            {
                Correcteur.Script("devoirs.py --evaluation \"" + Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json") + "\" --resultats \"" +
                    Path.Combine(b.Dossier, "resultats.json") + "\" --classe \"" + b.Classe + "\"");
                return b.Eleves.Count + " devoirs d'entraînement avec leur corrigé, et une interrogation en deux sujets, prêts à imprimer.";
            }, () => { if (!travailErreur) Montrer(dossier); });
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
            StackPanel p = Entete("Ma classe", "Corriger les copies à la caméra, comprendre la vraie cause des erreurs, envoyer à chaque élève son rattrapage.");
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

            // Le grand panneau : la classe en un coup d'œil, et les gestes de l'enseignant.
            StackPanel h = Ui.Pile();
            if (b == null)
            {
                h.Children.Add(Ui.Titre("Aucune copie corrigée", 34, Ui.Blanc));
                h.Children.Add(Ui.T("Imprime la feuille-réponse, fais-la remplir, puis passe les feuilles devant la caméra.", 15, Ui.Blanc).Marge(0, 8, 0, 0));
            }
            else
            {
                bool demo = b.Id.StartsWith("demo", StringComparison.OrdinalIgnoreCase);
                h.Children.Add(Ui.T(b.Classe + " — " + b.Titre + (demo ? " — classe de démonstration, élèves inventés" : ""), 15, Ui.Blanc));
                h.Children.Add(Ui.Titre(b.Eleves.Count + " copies, moyenne " + b.Moyenne.ToString("0.0", Temps.Fr) + "/20", 44, Ui.Blanc).Marge(0, 4, 0, 6));
                if (b.SecondesParCopie > 0)
                    h.Children.Add(Ui.T("Lues à la caméra en " + b.SecondesParCopie.ToString("0.0", Temps.Fr) + " s par copie, sans Internet.", 15, Ui.Blanc));
                if (b.Causes.Count > 0)
                {
                    Compte c = b.Causes[0];
                    h.Children.Add(Ui.T(c.Nombre + (c.Nombre > 1 ? " élèves bloquent" : " élève bloque") + " en réalité sur une notion de base :", 15, Ui.Blanc).Marge(0, 14, 0, 2));
                    h.Children.Add(Ui.Titre(c.Nom, 28, Ui.Jaune));
                }
                if (b.AFaireVerifier > 0)
                    h.Children.Add(Ui.T(b.AFaireVerifier + (b.AFaireVerifier > 1 ? " copies ont" : " copie a") + " une réponse peu lisible : à vérifier avant d'envoyer.", 14, Ui.Jaune).Marge(0, 8, 0, 0));
            }
            if (sujets.Count > 1)
            {
                WrapPanel s = Ui.Suite(Ui.T("Sujet à corriger :", 14, Ui.Blanc).Marge(0, 0, 10, 0));
                foreach (string f in sujets)
                {
                    string ici = f;
                    s.Children.Add(Ui.Puce(Path.GetFileNameWithoutExtension(f), "sujet", f == sujetChoisi, () => sujetChoisi = ici));
                }
                h.Children.Add(s.Marge(0, 18, 0, 0));
            }
            Button principal = pret == 0 ? Ui.Bouton("Préparer le correcteur", PreparerCorrecteur, "Fort") : Ui.Bouton("Corriger avec la caméra", CorrigerCamera, "Fort");
            principal.IsEnabled = !occupe && pret >= 0 && (pret == 0 || sujetChoisi != null);
            Button suivant = Ui.Bouton("Préparer le contrôle suivant", () => ControleSuivant(b));
            suivant.IsEnabled = !occupe && pret == 1 && b != null && File.Exists(Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json"));
            string feuille = Path.Combine(Correcteur.Dossier, "feuille-fractions-6e.pdf");
            Button papier = Ui.Bouton("Feuille-réponse à imprimer", () => Montrer(feuille));
            papier.IsEnabled = File.Exists(feuille);
            Button devoirs = Ui.Bouton("Devoirs d'entraînement et interro", () => FabriquerDevoirs(b));
            devoirs.IsEnabled = suivant.IsEnabled;
            h.Children.Add(Ui.Suite(principal.Marge(0, 0, 10, 8), devoirs.Marge(0, 0, 10, 8), suivant.Marge(0, 0, 10, 8), papier.Marge(0, 0, 0, 8)).Marge(0, 18, 0, 0));
            p.Children.Add(Ui.Electrique(h));

            if (travail != "")
            {
                TextBlock g = Ui.Glyphe(occupe ? "" : travailErreur ? "" : "", 18, travailErreur ? Ui.Alerte : Ui.Accent);
                p.Children.Add(Ui.Panneau(Ui.Colonnes(new double[] { 0, 1 }, g.Marge(0, 0, 14, 0), Ui.T(travail, 15, null, true)), 18).Marge(0, 16, 0, 0));
            }
            if (b == null || b.Eleves.Count == 0) return p;

            // Des onglets : une chose à la fois, au lieu d'une longue page.
            string[] noms = { "En bref", "Notions", "Idées fausses", "Élèves" };
            WrapPanel onglets = Ui.Suite();
            for (int i = 0; i < noms.Length; i++) { int n = i; onglets.Children.Add(Ui.Puce(noms[i] + (i == 3 ? " (" + b.Eleves.Count + ")" : ""), "ongletclasse", onglet == i, () => { onglet = n; Dessiner(); }).Marge(0, 0, 8, 0)); }
            p.Children.Add(onglets.Marge(0, 20, 0, 0));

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
                StackPanel notes = Ui.Pile(Sous("Les notes").Marge(0, 0, 0, 2), Ui.T("Nombre d'élèves par note, sur 20.", 13.5, Ui.Gris), barres);

                StackPanel causes = Ui.Pile(Sous("Les vraies causes").Marge(0, 0, 0, 2), Ui.T("Relais remonte de chaque erreur à la notion de base qui manque.", 13.5, Ui.Gris).Marge(0, 0, 0, 12));
                if (b.Causes.Count == 0) causes.Children.Add(Ui.T(b.AvecPaquets ? "Aucune lacune nette dans cette classe." : "Prépare les paquets des élèves pour voir les causes.", 15, Ui.Gris));
                foreach (Compte c in b.Causes.Take(3))
                {
                    TextBlock n = Ui.Titre(c.Nombre.ToString(), 30, Ui.Accent);
                    n.Width = 52;
                    StackPanel t = Ui.Pile(Ui.T(c.Nom, 15.5, null, true));
                    if (c.Detail != "") t.Children.Add(Ui.T(c.Detail, 13.5, Ui.Gris).Marge(0, 2, 0, 0));
                    causes.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, n.Haut(), t).Marge(0, 4, 0, 10));
                }
                int autres = b.Causes.Skip(3).Sum(c => c.Nombre);
                if (autres > 0) causes.Children.Add(Ui.T("Et " + autres + (autres > 1 ? " autres élèves" : " autre élève") + " avec une cause différente : voir l'onglet Élèves.", 13.5, Ui.Gris).Marge(0, 2, 0, 0));
                p.Children.Add(Ui.Colonnes(new double[] { 1, 1 }, Ui.Panneau(notes), Ui.Panneau(causes).Marge(16, 0, 0, 0)).Marge(0, 16, 0, 0));
                p.Children.Add(Ui.Panneau(AFaireMaintenant(b)).Marge(0, 16, 0, 0));
            }
            if (onglet == 1) p.Children.Add(PanneauNotions(b).Marge(0, 16, 0, 0));
            if (onglet == 2) p.Children.Add(PanneauIdees(b).Marge(0, 16, 0, 0));

            // Transmettre : un petit fichier par élève, qui devient du temps de rattrapage dans son Dabord.
            StackPanel envoi = Ui.Pile(Sous("Envoyer à chaque élève son rattrapage").Marge(0, 0, 0, 4));
            if (!b.AvecPaquets)
            {
                envoi.Children.Add(Ui.T("Les paquets ne sont pas encore prêts.", 14.5, Ui.Gris).Marge(0, 0, 0, 12));
                Button preparer = Ui.Bouton("Préparer les paquets", () => PreparerPaquets(b), "Fort");
                preparer.IsEnabled = !occupe && pret == 1;
                preparer.HorizontalAlignment = HorizontalAlignment.Left;
                envoi.Children.Add(preparer);
            }
            else
            {
                double ko = b.Eleves.Where(x => x.Paquet != "").Average(x => x.Octets) / 1024.0;
                envoi.Children.Add(Ui.T("Chaque élève reçoit un petit fichier (" + ko.ToString("0", Temps.Fr) + " Ko) : par clé USB, Bluetooth ou WhatsApp quand le réseau revient. " +
                    "Il le glisse sur sa fenêtre : son rattrapage entre dans son programme, et ses distractions restent bloquées tant qu'il n'est pas fait. Sans ordinateur : les fiches papier.", 14, Ui.Gris).Marge(0, 0, 0, 12));
                string dossierPaquets = Path.Combine(b.Dossier, "paquets"), fiches = Path.Combine(b.Dossier, "fiches-papier.pdf");
                Button papiers = Ui.Bouton("Fiches papier (PDF)", () => Montrer(fiches));
                papiers.IsEnabled = File.Exists(fiches);
                string entrainement = Path.Combine(b.Dossier, "entrainement"), interro = Path.Combine(entrainement, "interrogation.pdf"), tous = Path.Combine(entrainement, "devoirs-classe.pdf");
                WrapPanel gestes = Ui.Suite(Ui.Bouton("Ouvrir le dossier des paquets", () => Montrer(dossierPaquets)).Marge(0, 0, 10, 14), papiers.Marge(0, 0, 10, 14));
                if (File.Exists(tous)) gestes.Children.Add(Ui.Bouton("Tous les devoirs (PDF)", () => Montrer(tous)).Marge(0, 0, 10, 14));
                if (File.Exists(interro)) gestes.Children.Add(Ui.Bouton("Interrogation (PDF)", () => Montrer(interro)).Marge(0, 0, 0, 14));
                envoi.Children.Add(gestes);
                UniformGrid grille = new UniformGrid { Columns = 3 };
                foreach (EleveClasse x in b.Eleves) grille.Children.Add(CarteEleve(b, x, entrainement));
                envoi.Children.Add(grille);
            }
            if (onglet == 3) p.Children.Add(Ui.Panneau(envoi).Marge(0, 16, 0, 0));

            return p;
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
                b.AvecPaquets ? "Envoyez à chaque élève son rattrapage : onglet Élèves." : "Préparez les paquets des élèves : onglet Élèves.",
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

        /// <summary>Un élève, une carte : sa note en grand, sa vraie cause, et ce qu'on peut faire pour lui.</summary>
        FrameworkElement CarteEleve(BilanClasse b, EleveClasse x, string entrainement)
        {
            double sur20 = BilanClasse.Sur20(x);
            Brush couleur = sur20 < 10 ? Ui.Alerte : sur20 < 14 ? Ui.Ambre : Ui.Accent;
            Grid haut = Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Élève " + x.Numero, 16, null, true), Ui.Titre(x.Note + "/" + x.Sur, 26, couleur));
            StackPanel c = Ui.Pile(haut);
            c.Children.Add(Ui.T(x.Cause == "" ? "Pas de lacune nette" : x.Cause, 14.5, x.Cause == "" ? Ui.Gris : null).Marge(0, 8, 0, 0));
            string etiquette = x.AvisProfesseur ? "votre choix" : x.Cause == "" ? "" : x.CauseCertaine ? "cause trouvée par l'IA" : "piste de l'IA, à confirmer";
            if (etiquette != "") c.Children.Add(Ui.T(etiquette, 12.5, Ui.Gris).Marge(0, 2, 0, 0));
            if (x.AVerifier > 0) c.Children.Add(new Border { Background = Ui.Ambre, CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 2, 9, 3), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Child = Ui.T("réponse à vérifier", 12.5, Ui.Nuit, true) });
            EleveClasse ici = x;
            WrapPanel gestes = Ui.Suite();
            Button changer = Ui.Bouton("Changer la cause", () => ChangerCause(b, ici), "Lien");
            changer.IsEnabled = x.Paquet != "" && !occupe;
            Button voir = Ui.Bouton("Voir comme l'élève", () => ImporterPaquet(ici.Paquet), "Lien");
            voir.IsEnabled = x.Paquet != "";
            string devoir = Path.Combine(entrainement, "devoir-" + x.Numero + ".pdf");
            gestes.Children.Add(changer.Marge(0, 0, 12, 0));
            if (File.Exists(devoir)) gestes.Children.Add(Ui.Bouton("Son devoir", () => Montrer(devoir), "Lien").Marge(0, 0, 12, 0));
            gestes.Children.Add(voir);
            c.Children.Add(gestes.Marge(0, 12, 0, 0));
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
