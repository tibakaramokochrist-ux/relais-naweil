using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Dabord
{
    // L'éditeur du professeur : l'IA propose les devoirs, l'interrogation et le contrôle suivant,
    // le professeur les relit et les modifie ici avant d'imprimer ou d'envoyer. Ses changements sont gardés
    // (« par » : « professeur ») et la proposition de l'IA reste à côté (« ia ») pour pouvoir y revenir.
    partial class Fenetre
    {
        string devoirChoisi;                 // numéro de l'élève, ou « interro »
        string editionFichier;               // le fichier JSON ouvert dans l'éditeur
        Dictionary<string, object> edition;  // son contenu, modifié en direct
        bool editionModifiee;
        TextBlock etatEdition;
        int groupeEdition;

        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 20000000 };

        static Dictionary<string, object> Dico(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        static object[] Liste(object o) { return o as object[] ?? (o is System.Collections.ArrayList ? ((System.Collections.ArrayList)o).ToArray() : new object[0]); }
        static string Texte(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v) : ""; }

        static Dictionary<string, object> LireJson(string fichier)
        {
            try { return Json.DeserializeObject(File.ReadAllText(fichier, Encoding.UTF8)) as Dictionary<string, object>; }
            catch (IOException) { return null; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        static void EcrireJson(string fichier, Dictionary<string, object> d) { File.WriteAllText(fichier, Json.Serialize(d), new UTF8Encoding(false)); }

        /// <summary>Ouvre un fichier dans l'éditeur ; s'il y a des changements non enregistrés, demande d'abord.</summary>
        bool Ouvrir(string fichier)
        {
            if (editionFichier == fichier && edition != null) return true;
            if (editionModifiee && edition != null)
            {
                int r = Question.Poser(this, "Changements non enregistrés", "Vous avez modifié ce document. Que faire de vos changements ?", "Les enregistrer", "Les abandonner");
                if (r == 0) EnregistrerEdition(null);
            }
            editionFichier = fichier;
            edition = File.Exists(fichier) ? LireJson(fichier) : null;
            editionModifiee = false;
            return edition != null;
        }

        void Modifie()
        {
            editionModifiee = true;
            if (etatEdition != null) { etatEdition.Text = "Changements non enregistrés"; etatEdition.Foreground = Ui.Ambre; }
        }

        /// <summary>Enregistre la version du professeur (en gardant celle de l'IA) puis refait le PDF.</summary>
        void EnregistrerEdition(Action refaire)
        {
            if (edition == null) return;
            if (Texte(edition, "par") != "professeur")
            {
                Dictionary<string, object> ia = LireJson(editionFichier);
                if (ia != null) { ia.Remove("ia"); edition["ia"] = ia; }
                edition["par"] = "professeur";
            }
            EcrireJson(editionFichier, edition);
            editionModifiee = false;
            if (refaire != null) refaire();
        }

        void RevenirIa(Action refaire)
        {
            if (edition == null || !edition.ContainsKey("ia")) return;
            if (Question.Poser(this, "Revenir à la proposition de l'IA", "Vos changements sur ce document seront effacés.", "Revenir à l'IA", "Annuler") != 0) return;
            Dictionary<string, object> ia = Dico(edition["ia"]);
            ia["par"] = "ia";
            EcrireJson(editionFichier, ia);
            edition = ia;
            editionModifiee = false;
            refaire();
        }

        TextBox Zone(string valeur, Action<string> change, double largeur = double.NaN)
        {
            TextBox t = Ui.Champ("", valeur, largeur);
            t.TextWrapping = TextWrapping.Wrap;
            t.Background = Ui.Creux;
            t.BorderBrush = Ui.Trait;
            t.BorderThickness = new Thickness(2);
            t.Padding = new Thickness(8, 5, 8, 6);
            t.ToolTip = "Cliquez pour modifier";
            t.TextChanged += (s, e) => { change(t.Text); Modifie(); };
            return t;
        }

        FrameworkElement BandeauEdition(string titre, string pourquoi, params UIElement[] gestes)
        {
            bool prof = edition != null && Texte(edition, "par") == "professeur";
            etatEdition = Ui.T(editionModifiee ? "Changements non enregistrés" : prof ? "Modifié par vous" : "Proposé par l'IA, pas encore relu", 13.5, editionModifiee ? Ui.Ambre : prof ? Ui.Accent : Ui.Gris, true);
            StackPanel s = Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Ui.T(titre, 20, null, true), etatEdition));
            if (pourquoi != "") s.Children.Add(Ui.T(pourquoi, 14, Ui.Gris).Marge(0, 4, 0, 0));
            s.Children.Add(Ui.T("Cliquez dans un texte encadré pour le modifier. Rien n'est imprimé ni envoyé avant que vous enregistriez.", 13.5, Ui.Gris).Marge(0, 4, 0, 0));
            WrapPanel w = Ui.Suite();
            foreach (UIElement g in gestes) if (g != null) w.Children.Add(((FrameworkElement)g).Marge(0, 0, 10, 8));
            s.Children.Add(w.Marge(0, 14, 0, 0));
            return Ui.Panneau(s, 20);
        }

        /// <summary>Une question à choix : l'énoncé, les réponses possibles, et la bonne réponse à cocher.</summary>
        FrameworkElement EditeurQcm(Dictionary<string, object> q, int numero, string clePieges, string notion)
        {
            int groupe = ++groupeEdition;
            object[] options = Liste(q["options"]);
            StackPanel s = Ui.Pile();
            TextBlock num = Ui.T(numero + ".", 16, null, true); num.Width = 34;
            s.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, num.Marge(0, 6, 0, 0).Haut(), Zone(Convert.ToString(q["texte"]), v => q["texte"] = v)));
            if (notion != "") s.Children.Add(Ui.T("Notion : " + notion, 12.5, Ui.Gris).Marge(34, 4, 0, 0));
            System.Windows.Controls.Primitives.UniformGrid g = new System.Windows.Controls.Primitives.UniformGrid { Columns = options.Length <= 3 ? 3 : 2, Margin = new Thickness(34, 8, 0, 0) };
            string bonne = Texte(q, "bonne");
            for (int k = 0; k < options.Length; k++)
            {
                int ici = k;
                string lettre = "ABCD"[k].ToString();
                RadioButton r = Ui.Puce(lettre, "bonne" + groupe, bonne == lettre, () =>
                {
                    q["bonne"] = lettre;
                    if (q.ContainsKey(clePieges)) Dico(q[clePieges]).Remove(lettre);
                    Modifie();
                });
                r.ToolTip = "Cocher la bonne réponse";
                TextBox t = Zone(Convert.ToString(options[k]), v => { options[ici] = v; if (q.ContainsKey(clePieges)) Dico(q[clePieges]).Remove(lettre); });
                g.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, r.Marge(0, 0, 6, 0), t).Marge(0, 0, 10, 6));
            }
            s.Children.Add(g);
            s.Children.Add(Ui.T("La lettre en couleur est la bonne réponse.", 12, Ui.Gris).Marge(34, 0, 0, 0));
            return Ui.Panneau(s, 16).Marge(0, 0, 0, 10);
        }

        static FrameworkElement TitreExercice(string t, string consigne)
        {
            return Ui.Pile(Ui.T(t, 17, null, true), Ui.T(consigne, 13.5, Ui.Gris).Marge(0, 2, 0, 10)).Marge(0, 18, 0, 0);
        }

        /// <summary>Les fabricants de questions ne connaissent que les fractions de 6e (même règle que prochain_controle.sait_fabriquer).</summary>
        static bool SaitFabriquer(BilanClasse b) { return b.Evaluation.StartsWith("fractions-", StringComparison.Ordinal); }

        static FrameworkElement PasEncore(string quoi, BilanClasse b)
        {
            return Ui.Panneau(Ui.Pile(Sous(quoi),
                Ui.T("Pas encore disponible pour « " + b.Titre + " ». L'IA ne sait fabriquer ces exercices que pour les fractions (6e). " +
                     "Pour ce sujet, le diagnostic, les notes, les causes et les paquets des élèves marchent déjà.", 15, Ui.Gris)));
        }

        /// <summary>L'onglet « Devoirs et interro » : un devoir par élève et l'interrogation, à relire et modifier.</summary>
        FrameworkElement PanneauDevoirs(BilanClasse b)
        {
            if (!SaitFabriquer(b)) return PasEncore("Devoirs d'entraînement et interrogation", b);
            string dossier = Path.Combine(b.Dossier, "entrainement");
            string[] fichiers = Directory.Exists(dossier) ? Directory.GetFiles(dossier, "devoir-*.json").OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];
            if (fichiers.Length == 0)
            {
                Button faire = Ui.Bouton("Laisser l'IA préparer les devoirs", () => FabriquerDevoirs(b), "Fort");
                faire.IsEnabled = !occupe && pret == 1;
                return Ui.Panneau(Ui.Pile(Sous("Devoirs d'entraînement et interrogation"),
                    Ui.T("L'IA prépare un devoir d'entraînement pour chaque élève, d'après ses propres erreurs, et une interrogation de 10 minutes pour la classe. Vous relisez et modifiez tout ici avant d'imprimer ou d'envoyer.", 15, Ui.Gris).Marge(0, 0, 0, 16),
                    faire.Gauche()));
            }
            if (devoirChoisi == null) devoirChoisi = Path.GetFileNameWithoutExtension(fichiers[0]).Substring(7);
            string fichier = devoirChoisi == "interro" ? Path.Combine(dossier, "interrogation.json") : Path.Combine(dossier, "devoir-" + devoirChoisi + ".json");
            Ouvrir(fichier);

            // Le choix du document : l'interrogation de la classe, ou le devoir d'un élève.
            WrapPanel choix = Ui.Suite(Ui.Puce("Interrogation de la classe", "devoirs", devoirChoisi == "interro", () => { devoirChoisi = "interro"; Dessiner(); }).Marge(0, 0, 16, 8));
            foreach (string f in fichiers)
            {
                string n = Path.GetFileNameWithoutExtension(f).Substring(7);
                Dictionary<string, object> m = n == devoirChoisi ? edition : LireJson(f);
                bool prof = m != null && Texte(m, "par") == "professeur";
                choix.Children.Add(Ui.Puce("Élève " + n + (prof ? "  ✎" : ""), "devoirs", n == devoirChoisi, () => { devoirChoisi = n; Dessiner(); }).Marge(0, 0, 8, 8));
            }
            StackPanel p = Ui.Pile(Ui.T("Choisissez un document à relire. ✎ : déjà modifié par vous.", 14, Ui.Gris).Marge(0, 0, 0, 8), choix);
            if (edition == null) { p.Children.Add(Ui.T("Ce document est illisible.", 15, Ui.Alerte)); return p; }

            Action refaire = () => Travailler("Je refais les PDF avec vos changements…", e =>
            {
                Correcteur.Script("devoirs.py --rendre \"" + dossier + "\"", 300000);
                return "Enregistré. Les PDF sont à jour.";
            }, null);
            Button enregistrer = Ui.Bouton("Enregistrer mes changements", () => EnregistrerEdition(refaire), "Fort");
            enregistrer.IsEnabled = !occupe;
            string pdf = devoirChoisi == "interro" ? Path.Combine(dossier, "interrogation.pdf") : Path.Combine(dossier, "devoir-" + devoirChoisi + ".pdf");
            Button voir = Ui.Bouton("Voir le PDF", () => Montrer(pdf));
            Button tous = Ui.Bouton("Imprimer tous les devoirs", () => Montrer(Path.Combine(dossier, "devoirs-classe.pdf")));
            Button ia = edition.ContainsKey("ia") ? Ui.Bouton("Revenir à la proposition de l'IA", () => RevenirIa(refaire), "Lien") : null;

            if (devoirChoisi == "interro")
            {
                p.Children.Add(BandeauEdition("Interrogation écrite, 10 minutes", "Deux sujets (A et B) sur une page, sur les lacunes les plus fréquentes de la classe : " + Texte(edition, "noms") + ".", enregistrer, voir, ia).Marge(0, 12, 0, 0));
                foreach (KeyValuePair<string, object> sujet in Dico(edition["sujets"]))
                {
                    p.Children.Add(TitreExercice("Sujet " + sujet.Key, "Une question à choix, la bonne réponse en couleur."));
                    object[] qs = Liste(sujet.Value);
                    for (int i = 0; i < qs.Length; i++) p.Children.Add(EditeurQcm(Dico(qs[i]), i + 1, "idees", ""));
                }
                return p;
            }

            Dictionary<string, object> dv = Dico(edition["dv"]);
            string notions = string.Join(", ", Liste(edition.ContainsKey("notions") ? edition["notions"] : null).Select(x => Convert.ToString(x)));
            p.Children.Add(BandeauEdition("Devoir d'entraînement de l'élève " + devoirChoisi, notions != "" ? "L'IA l'a fait sur ses lacunes : " + notions.ToLowerInvariant() + "." : "", enregistrer, voir, tous, ia).Marge(0, 12, 0, 0));

            // Exercice 1 : vrai ou faux.
            p.Children.Add(TitreExercice("Exercice 1 : vrai ou faux (4 points)", "Modifiez l'affirmation et dites si elle est vraie. Si elle est fausse, écrivez la bonne réponse pour le corrigé."));
            object[] vf = Liste(dv["vf"]);
            for (int i = 0; i < vf.Length; i++)
            {
                Dictionary<string, object> a = Dico(vf[i]);
                int groupe = ++groupeEdition;
                bool vrai = a["vrai"] is bool && (bool)a["vrai"];
                StackPanel s = Ui.Pile(Ui.Colonnes(new double[] { 0, 1 }, Ui.T((i + 1) + ".", 16, null, true).Marge(0, 6, 12, 0).Haut(), Zone(Convert.ToString(a["texte"]), v => { a["texte"] = v; a["idee"] = ""; })));
                WrapPanel rep = Ui.Suite(Ui.Puce("Vrai", "vf" + groupe, vrai, () => { a["vrai"] = true; Modifie(); Dessiner(); }).Marge(0, 0, 8, 0),
                    Ui.Puce("Faux", "vf" + groupe, !vrai, () => { a["vrai"] = false; Modifie(); Dessiner(); }).Marge(0, 0, 16, 0));
                if (!vrai) rep.Children.Add(Ui.Rang(Ui.T("Bonne réponse :", 13.5, Ui.Gris).Marge(0, 0, 8, 0), Zone(Texte(a, "juste"), v => a["juste"] = v, 160)));
                s.Children.Add(rep.Marge(28, 8, 0, 0));
                p.Children.Add(Ui.Panneau(s, 16).Marge(0, 0, 0, 10));
            }

            // Exercice 2 : A, B ou C.
            p.Children.Add(TitreExercice("Exercice 2 : A, B ou C (6 points)", "Une bonne réponse par proposition."));
            object[] qcm = Liste(dv["qcm"]);
            for (int i = 0; i < qcm.Length; i++) p.Children.Add(EditeurQcm(Dico(qcm[i]), i + 1, "idees", ""));

            // Exercice 3 : relier.
            p.Children.Add(TitreExercice("Exercice 3 : relier (4 points)", "Chaque ligne : l'élément de la colonne A et ce qui lui correspond dans la colonne B. La réponse en trop est un piège."));
            Dictionary<string, object> r = Dico(dv["relier"]);
            object[] gauche = Liste(r["gauche"]), droite = Liste(r["droite"]), solution = Liste(r["solution"]);
            StackPanel rel = Ui.Pile();
            for (int i = 0; i < gauche.Length; i++)
            {
                int gi = i, di = Convert.ToInt32(solution[i]);
                rel.Children.Add(Ui.Colonnes(new double[] { 1, 0, 1 }, Zone(Convert.ToString(gauche[i]), v => gauche[gi] = v), Ui.T("  ⟷  ", 18, Ui.Accent, true), Zone(Convert.ToString(droite[di]), v => droite[di] = v)).Marge(0, 0, 0, 8));
            }
            for (int k = 0; k < droite.Length; k++)
            {
                if (solution.Any(x => Convert.ToInt32(x) == k)) continue;
                int ki = k;
                rel.Children.Add(Ui.Colonnes(new double[] { 1, 0, 1 }, Ui.T("Réponse en trop (piège)", 13.5, Ui.Gris), Ui.T("      ", 18), Zone(Convert.ToString(droite[k]), v => droite[ki] = v)).Marge(0, 4, 0, 0));
            }
            p.Children.Add(Ui.Panneau(rel, 16));

            // Exercice 4 : la situation.
            Dictionary<string, object> pr = Dico(Dico(dv["situation"])["probleme"]);
            p.Children.Add(TitreExercice("Exercice 4 : situation (6 points)", "Le texte de la situation, puis chaque question avec sa réponse pour le corrigé."));
            StackPanel sit = Ui.Pile(Zone(Convert.ToString(pr["intro"]), v => pr["intro"] = v).Marge(0, 0, 0, 12));
            object[] questions = Liste(pr["questions"]);
            for (int i = 0; i < questions.Length; i++)
            {
                object[] qr = Liste(questions[i]);
                sit.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Ui.T((i + 1) + ".", 16, null, true).Marge(0, 6, 12, 0).Haut(),
                    Ui.Pile(Zone(Convert.ToString(qr[0]), v => qr[0] = v), Ui.Rang(Ui.T("Réponse :", 13.5, Ui.Gris).Marge(0, 0, 8, 0), Zone(Convert.ToString(qr[1]), v => qr[1] = v, 560)).Marge(0, 6, 0, 0))).Marge(0, 0, 0, 12));
            }
            p.Children.Add(Ui.Panneau(sit, 16));
            p.Children.Add(Ui.Suite(Ui.Bouton("Enregistrer mes changements", () => EnregistrerEdition(refaire), "Fort")).Marge(0, 16, 0, 0));
            return p;
        }

        /// <summary>L'onglet « Contrôle suivant » : l'IA propose les questions, le professeur les relit et les change.</summary>
        FrameworkElement PanneauControle(BilanClasse b)
        {
            if (!SaitFabriquer(b)) return PasEncore("Le contrôle suivant", b);
            string fichier = Path.Combine(b.Dossier, "controle-suivant.json");
            Button proposer = Ui.Bouton(File.Exists(fichier) ? "Nouvelle proposition de l'IA" : "Laisser l'IA proposer le contrôle suivant", () =>
            {
                if (File.Exists(fichier) && Question.Poser(this, "Nouvelle proposition", "L'IA va refaire tout le contrôle. Vos changements seront effacés.", "Refaire", "Annuler") != 0) return;
                edition = null; editionFichier = null; editionModifiee = false;
                ControleSuivant(b);
            }, File.Exists(fichier) ? "Lien" : "Fort");
            proposer.IsEnabled = !occupe && pret == 1 && File.Exists(Path.Combine(Correcteur.Evaluations, b.Evaluation + ".json"));
            if (!File.Exists(fichier))
                return Ui.Panneau(Ui.Pile(Sous("Le contrôle suivant"),
                    Ui.T("L'IA compose un contrôle de 20 questions qui insiste sur les vraies causes trouvées dans cette classe. Vous relisez et modifiez chaque question ici avant de l'imprimer.", 15, Ui.Gris).Marge(0, 0, 0, 16),
                    proposer.Gauche()));
            Ouvrir(fichier);
            if (edition == null) return Ui.Panneau(Ui.T("Le contrôle suivant est illisible.", 15, Ui.Alerte));

            Action refaire = () => Travailler("Je refais le sujet avec vos changements…", e =>
            {
                Correcteur.Script("prochain_controle.py --sortie \"" + fichier + "\" --rendre", 120000);
                return "Enregistré. Le sujet est à jour.";
            }, null);
            Button enregistrer = Ui.Bouton("Enregistrer mes changements", () => EnregistrerEdition(refaire), "Fort");
            enregistrer.IsEnabled = !occupe;
            Button voir = Ui.Bouton("Voir le sujet (PDF)", () => Montrer(Path.ChangeExtension(fichier, ".sujet.pdf")));
            Button ia = edition.ContainsKey("ia") ? Ui.Bouton("Revenir à la proposition de l'IA", () => RevenirIa(refaire), "Lien") : null;
            StackPanel p = Ui.Pile(BandeauEdition("Contrôle suivant : « " + Texte(edition, "titre") + " »", "", enregistrer, voir, ia, proposer));

            // Pourquoi l'IA a choisi ces questions.
            Dictionary<string, object> pourquoi = LireJson(Path.ChangeExtension(fichier, ".pourquoi.json"));
            if (pourquoi != null)
            {
                StackPanel w = Ui.Pile(Ui.T("Pourquoi l'IA propose ces questions", 16, null, true).Marge(0, 0, 0, 8));
                foreach (object o in Liste(pourquoi.ContainsKey("notions") ? pourquoi["notions"] : null))
                {
                    Dictionary<string, object> n = Dico(o);
                    int cause = Convert.ToInt32(n["eleves_pour_qui_c_est_la_cause"]), fragiles = Convert.ToInt32(n["eleves_fragiles"]);
                    w.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Ui.Titre(Convert.ToString(n["questions"]), 20, Ui.Accent).Marge(0, 0, 14, 0),
                        Ui.Pile(Ui.T(Convert.ToString(n["notion"]), 14.5, null, true), Ui.T((cause > 0 ? "cause pour " + cause + (cause > 1 ? " élèves" : " élève") + ", " : "") + "fragile pour " + fragiles, 13, Ui.Gris))).Marge(0, 0, 0, 8));
                }
                w.Children.Add(Ui.T("Le chiffre : le nombre de questions sur cette notion.", 12.5, Ui.Gris));
                p.Children.Add(Ui.Panneau(w, 18).Marge(0, 12, 0, 0));
            }

            Dictionary<string, object> notions = Dico(edition.ContainsKey("notions") ? edition["notions"] : null);
            p.Children.Add(TitreExercice("Les questions", "Modifiez l'énoncé ou les réponses, et cochez la bonne lettre."));
            object[] qs = Liste(edition["questions"]);
            for (int i = 0; i < qs.Length; i++)
            {
                Dictionary<string, object> q = Dico(qs[i]);
                string nom = notions.ContainsKey(Texte(q, "notion")) ? Texte(Dico(notions[Texte(q, "notion")]), "nom") : "";
                p.Children.Add(EditeurQcm(q, i + 1, "pieges", nom));
            }
            p.Children.Add(Ui.Suite(Ui.Bouton("Enregistrer mes changements", () => EnregistrerEdition(refaire), "Fort")).Marge(0, 16, 0, 0));
            return p;
        }
    }
}
