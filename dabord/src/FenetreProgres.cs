using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Dabord
{
    // La page « Progrès » : ce que la correction des copies a appris sur l'élève, et ce qu'il doit faire.
    partial class Fenetre
    {
        /// <summary>Importe un paquet de correction (fichier .relais.json) et dit ce qui a changé.</summary>
        public void ImporterPaquet(string fichier)
        {
            string json;
            try { json = File.ReadAllText(fichier); }
            catch (IOException) { Question.Poser(this, "Fichier illisible", "Le fichier n'a pas pu être ouvert.", "OK"); return; }
            catch (UnauthorizedAccessException) { Question.Poser(this, "Fichier illisible", "Le fichier n'a pas pu être ouvert.", "OK"); return; }
            int n = Paquet.Importer(m.D, json, DateTime.Now);
            if (n < 0) { Question.Poser(this, "Ce n'est pas un résultat de contrôle", "Ce fichier ne vient pas de la correction des copies.", "OK"); return; }
            m.Noter();
            Aller(1);
            Bilan b = m.D.Bilans.Last();
            Question.Poser(this, "Résultats reçus : " + b.Note + "/" + b.Sur,
                n == 0 ? "Ces résultats étaient déjà là. Rien n'a été ajouté." : n + " séances de rattrapage et de révision ont été ajoutées à ton programme.", "Voir");
        }

        void ChoisirPaquet()
        {
            Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Title = "Tes résultats de contrôle", Filter = "Résultats de contrôle|*.relais.json;*.json|Tous les fichiers|*.*" };
            if (o.ShowDialog(this) == true) ImporterPaquet(o.FileName);
        }

        /// <summary>
        /// Sur la page « Aujourd'hui » : ce que le dernier contrôle a trouvé, et le rattrapage qui en découle dans la journée.
        /// C'est le point où Relais (la correction) et Dabord (le temps) se rejoignent. Null si aucun contrôle n'a été reçu.
        /// </summary>
        UIElement CarteRelais(DateTime n)
        {
            Bilan b = m.D.Bilans.OrderBy(x => x.Date).LastOrDefault();
            if (b == null) return null;
            List<Tache> plan = m.D.Taches.Where(t => t.Cle.StartsWith(b.Evaluation + "/", StringComparison.Ordinal)).ToList();
            int aujourdhui = plan.Count(t => !t.Finie && t.Date <= n.Date), faites = plan.Count(t => t.Finie), reste = plan.Count(t => !t.Finie);
            string titre = b.Cause == "" ? "Aucune lacune nette, continue comme ça." : (b.CauseCertaine ? "Ton vrai blocage : " : "Piste à vérifier : ") + b.CauseNom + " (" + b.CauseClasse + ")";
            string suite = aujourdhui > 1 ? aujourdhui + " séances de rattrapage sont dans ta journée. Les réseaux et les jeux restent bloqués tant qu'elles ne sont pas faites."
                : aujourdhui == 1 ? "1 séance de rattrapage est dans ta journée. Les réseaux et les jeux restent bloqués tant qu'elle n'est pas faite."
                : reste > 0 ? "Rien pour aujourd'hui. Prochaine séance de rattrapage : " + Temps.Jour(plan.Where(t => !t.Finie).Min(t => t.Pour)).ToString("dddd d MMMM", Temps.Fr) + "."
                : plan.Count > 0 ? "Tout ton rattrapage est fait (" + faites + " séances). Bravo." : "";
            StackPanel t1 = Ui.Pile(Ui.T("Dernier contrôle, " + b.Titre + " : " + b.Note + "/" + b.Sur, 14, Ui.Gris), Ui.Titre(titre, 21).Marge(0, 3, 0, 3));
            if (suite != "") t1.Children.Add(Ui.T(suite, 14, Ui.Gris));
            Button voir = Ui.Bouton("Voir mes progrès", () => Aller(1));
            voir.VerticalAlignment = VerticalAlignment.Center;
            TextBlock g = Ui.Glyphe("\uE9D9", 26, Ui.Accent);
            return Ui.Panneau(Ui.Colonnes(new double[] { 0, 1, 0 }, g.Marge(0, 2, 18, 0).Haut(), t1, voir.Marge(18, 0, 0, 0)), 22).Marge(0, 16, 0, 0);
        }

        static Brush CouleurEtat(string etat) { return etat == "acquise" ? Ui.Accent : etat == "non acquise" ? Ui.Alerte : Ui.Ambre; }

        static UIElement Barre(double part, Brush couleur)
        {
            Grid g = new Grid { Height = 10 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, part), GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1 - part), GridUnitType.Star) });
            Border plein = new Border { Background = couleur, CornerRadius = new CornerRadius(5) };
            Border vide = new Border { Background = Ui.Creux, CornerRadius = new CornerRadius(5), Margin = new Thickness(-5, 0, 0, 0) };
            Grid.SetColumn(vide, 1);
            g.Children.Add(vide);
            g.Children.Add(plein);
            return g;
        }

        StackPanel MesProgres()
        {
            DateTime n = DateTime.Now;
            StackPanel p = Entete("Mes progrès", "Ce que ton dernier contrôle dit de toi, et comment rattraper.");
            Bilan b = m.D.Bilans.OrderBy(x => x.Date).LastOrDefault();
            Button importer = Ui.Bouton("Importer mes résultats", ChoisirPaquet, b == null ? "Fort" : null);

            if (b == null)
            {
                p.Children.Add(Ui.Electrique(Ui.Pile(Ui.Titre("Pas encore de contrôle reçu", 30, Ui.Blanc),
                    Ui.T("Après la correction, ton professeur te donne un fichier de résultats. Glisse-le dans cette fenêtre, ou clique ci-dessous.", 15, Ui.Blanc).Marge(0, 8, 0, 20),
                    importer)));
                return p;
            }

            // Le grand panneau : la note et la vraie cause.
            StackPanel haut = Ui.Pile(Ui.T(b.Titre + " — " + Temps.Jour(b.Date).ToString("d MMMM", Temps.Fr), 15, Ui.Blanc),
                Ui.Titre(b.Note + "/" + b.Sur, 54, Ui.Blanc).Marge(0, 4, 0, 6));
            if (b.Cause != "")
            {
                haut.Children.Add(Ui.T(b.CauseCertaine ? "Ton vrai blocage :" : "Piste à vérifier :", 15, Ui.Blanc));
                haut.Children.Add(Ui.Titre(b.CauseNom + " (" + b.CauseClasse + ")", 28, Ui.Jaune).Marge(0, 2, 0, 4));
                if (b.CauseExplique.Count > 0) haut.Children.Add(Ui.T("C'est sans doute pour ça que tu bloques aussi sur : " + string.Join(", ", b.CauseExplique).ToLowerInvariant() + ".", 14.5, Ui.Blanc));
                haut.Children.Add(Ui.T("Certitude : " + Math.Round(b.CauseCertitude * 100) + " %. Ton professeur peut corriger ce diagnostic.", 13.5, Ui.Blanc).Marge(0, 6, 0, 0));
            }
            else haut.Children.Add(Ui.T("Aucune lacune nette. Continue comme ça.", 16, Ui.Blanc));
            if (b.AVerifier.Count > 0) haut.Children.Add(Ui.T("Questions " + string.Join(", ", b.AVerifier) + " : réponse peu lisible, à faire vérifier par ton professeur.", 13.5, Ui.Jaune).Marge(0, 6, 0, 0));
            haut.Children.Add(importer.Marge(0, 18, 0, 0));
            p.Children.Add(Ui.Electrique(haut));

            // Le coach.
            StackPanel coach = Ui.Pile(Sous("Les conseils du coach"));
            foreach (Conseil c in Coach.Conseils(m.D, n, Distrait))
            {
                StackPanel t = Ui.Pile(Ui.T(c.Texte, 15.5, null, true));
                if (c.Pourquoi != "") t.Children.Add(Ui.T("Pourquoi : " + c.Pourquoi, 13.5, Ui.Gris).Marge(0, 3, 0, 0));
                coach.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Ui.Glyphe(c.Type == "tendance" ? "" : c.Type == "force" || c.Type == "bravo" ? "" : "", 18, Ui.Accent).Marge(0, 2, 14, 0).Haut(), t).Marge(0, 6, 0, 8));
            }
            p.Children.Add(Ui.Panneau(coach).Marge(0, 16, 0, 0));

            // Le rattrapage, dans l'ordre, avec l'explication.
            List<Tache> plan = m.D.Taches.Where(t => t.Cle.StartsWith(b.Evaluation + "/", StringComparison.Ordinal)).OrderBy(t => t.Date).ToList();
            if (plan.Count > 0)
            {
                StackPanel r = Ui.Pile(Sous("Ton plan de rattrapage"), Ui.T("Ces séances sont dans ton programme. Le jour venu, les réseaux et les jeux restent bloqués tant qu'elles ne sont pas faites.", 14, Ui.Gris).Marge(0, -8, 0, 10));
                foreach (Tache t in plan)
                {
                    r.Children.Add(LigneTache(t));
                    if (!t.Finie && t.Origine == "rattrapage")
                        r.Children.Add(Ui.Pile(Ui.T(t.Explication, 14), Ui.T("Exercice : " + t.Exercice, 14, Ui.Gris).Marge(0, 4, 0, 0)).Marge(36, -4, 0, 10));
                }
                p.Children.Add(Ui.Panneau(r).Marge(0, 16, 0, 0));
            }

            // La carte des notions.
            StackPanel carte = Ui.Pile(Sous("Ce que tu maîtrises"));
            foreach (EtatNotion x in b.Notions)
            {
                Grid ligne = Ui.Colonnes(new double[] { 0, 1, 0 },
                    Ui.T(x.Nom + " (" + x.Classe + ")", 14.5).Marge(0, 0, 14, 0),
                    Barre(x.Probabilite, CouleurEtat(x.Etat)),
                    Ui.T(x.Etat, 13.5, CouleurEtat(x.Etat), true).Marge(14, 0, 0, 0));
                ((FrameworkElement)ligne.Children[0]).Width = 330;
                ((FrameworkElement)ligne.Children[2]).Width = 100;
                ligne.Children[1].SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                carte.Children.Add(ligne.Marge(0, 5, 0, 5));
            }
            carte.Children.Add(Ui.T("La barre montre la probabilité que la notion soit acquise, d'après tes réponses.", 13, Ui.Gris).Marge(0, 8, 0, 0));
            p.Children.Add(Ui.Panneau(carte).Marge(0, 16, 0, 0));

            // L'historique des notes, en graphique puis en liste.
            if (m.D.Bilans.Count > 1)
            {
                StackPanel h = Ui.Pile(Sous("Tes contrôles"));
                List<Bilan> suite = m.D.Bilans.OrderBy(x => x.Date).ToList();
                UniformGrid barres = new UniformGrid { Rows = 1, Height = 170, Margin = new Thickness(0, 0, 0, 14) };
                foreach (Bilan x in suite.Skip(Math.Max(0, suite.Count - 8)))
                {
                    double sur20 = 20.0 * x.Note / Math.Max(1, x.Sur);
                    TextBlock valeur = Ui.T(x.Note + "/" + x.Sur, 13, Ui.Encre, true), nom = Ui.T(Temps.Jour(x.Date).ToString("d MMM", Temps.Fr), 13, Ui.Gris);
                    valeur.HorizontalAlignment = nom.HorizontalAlignment = HorizontalAlignment.Center;
                    StackPanel col = Ui.Pile(valeur.Marge(0, 0, 0, 6), new Border { Height = Math.Max(6, 110 * sur20 / 20), Width = 36, CornerRadius = new CornerRadius(10), Background = x == b ? Ui.Jaune : Ui.Bleu }, nom.Marge(0, 8, 0, 0));
                    col.VerticalAlignment = VerticalAlignment.Bottom;
                    col.ToolTip = x.Titre;
                    barres.Children.Add(col);
                }
                h.Children.Add(barres);
                foreach (Bilan x in m.D.Bilans.OrderByDescending(x => x.Date))
                    h.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, Ui.T(x.Titre + ", " + Temps.Jour(x.Date).ToString("d MMMM", Temps.Fr), 15), Ui.T(x.Note + "/" + x.Sur, 15, null, true)).Marge(0, 4, 0, 4));
                p.Children.Add(Ui.Panneau(h).Marge(0, 16, 0, 0));
            }
            return p;
        }
    }
}
