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
            ImporterTexte(json);
        }

        /// <summary>Range un paquet reçu (fichier, réseau ou scan) et dit ce qui a changé. Faux si ce n'en est pas un.</summary>
        public bool ImporterTexte(string json)
        {
            int n = Paquet.Importer(m.D, json, DateTime.Now);
            if (n < 0) { Question.Poser(this, "Ce n'est pas un résultat de contrôle", "Ce fichier ne vient pas de la correction des copies.", "OK"); return false; }
            m.Noter();
            Aller(1);
            Bilan b = m.D.Bilans.Last();
            Question.Poser(this, "Résultats reçus : " + b.Note + "/" + b.Sur,
                n == 0 ? "Ces résultats étaient déjà là. Rien n'a été ajouté." : n + " séances de rattrapage et de révision ont été ajoutées à ton programme.", "Voir");
            return true;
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
            string suite = aujourdhui > 1 ? aujourdhui + " séances de rattrapage sont dans ta journée : c'est par elles que tu avances."
                : aujourdhui == 1 ? "1 séance de rattrapage est dans ta journée : c'est par elle que tu avances."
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
            WrapPanel recevoir = Ui.Suite(importer.Marge(0, 0, 10, 0), Ui.Bouton("Recevoir de mon professeur", RecevoirDuProfesseur).Marge(0, 0, 10, 0), Ui.Bouton("Mon code", MontrerMonCode));

            if (b == null)
            {
                p.Children.Add(Ui.Electrique(Ui.Pile(Ui.Titre("Pas encore de contrôle reçu", 30, Ui.Blanc),
                    Ui.T("Après la correction, ton professeur te donne un fichier de résultats. Glisse-le dans cette fenêtre, ou clique ci-dessous.", 15, Ui.Blanc).Marge(0, 8, 0, 20),
                    recevoir)));
                return p;
            }

            // Le grand panneau : la note, et la vraie cause en une ligne.
            StackPanel haut = Ui.Pile(Ui.T(b.Titre + " — " + Temps.Jour(b.Date).ToString("d MMMM", Temps.Fr), 15, Ui.Blanc),
                Ui.Titre(b.Note + "/" + b.Sur, 54, Ui.Blanc).Marge(0, 4, 0, 6));
            if (b.Cause != "")
            {
                haut.Children.Add(Ui.T(b.CauseCertaine || b.CauseParProfesseur ? "Ton vrai blocage :" : "Piste à vérifier :", 15, Ui.Blanc));
                haut.Children.Add(Ui.Titre(b.CauseNom + " (" + b.CauseClasse + ")", 28, Ui.Jaune).Marge(0, 2, 0, 0));
            }
            else haut.Children.Add(Ui.T("Aucune lacune nette. Continue comme ça.", 16, Ui.Blanc));
            UIElement langue = CarteLangue(b);
            if (langue != null) haut.Children.Add(langue);
            if (b.AVerifier.Count > 0) haut.Children.Add(Ui.T("Questions " + string.Join(", ", b.AVerifier) + " : réponse peu lisible, à faire vérifier par ton professeur.", 13.5, Ui.Jaune).Marge(0, 6, 0, 0));
            haut.Children.Add(recevoir.Marge(0, 18, 0, 0));
            p.Children.Add(Ui.Electrique(haut));
            UIElement avance = CarteAvancees();
            if (avance != null) p.Children.Add(avance);
            UIElement chemin = CarteChemin(b);
            if (chemin != null) p.Children.Add(chemin);

            // Que dois-tu apprendre maintenant ? L'IA propose, le professeur propose, Dabord tranche et l'ajoute au programme.
            List<Tache> plan = m.D.Taches.Where(t => t.Cle.StartsWith(b.Evaluation + "/", StringComparison.Ordinal)).OrderBy(t => t.Date).ToList();
            p.Children.Add(Sous("Que dois-tu apprendre maintenant ?").Marge(0, 26, 0, 12));
            List<string> fragiles = b.Notions.Where(x => x.Etat != "acquise" && x.Nom != b.IaNom).OrderBy(x => x.Probabilite).Select(x => x.Nom).Take(2).ToList();

            StackPanel ia = Ui.Pile(Ui.Rang(Ui.Glyphe("", 20, Ui.Accent).Marge(0, 0, 10, 0), Ui.T("L'IA propose", 17, null, true)));
            ia.Children.Add(Ui.T(b.IaNom == "" ? "Rien d'urgent : tes réponses ne montrent pas de lacune nette." : b.IaNom, 19, null, true).Marge(0, 12, 0, 4));
            if (b.IaNom != "") ia.Children.Add(Ui.T("Sûre à " + Math.Round(b.IaCertitude * 100) + " %, d'après tes réponses.", 13.5, Ui.Gris));
            if (fragiles.Count > 0) ia.Children.Add(Ui.T("Ensuite : " + string.Join(", ", fragiles).ToLowerInvariant() + ".", 13.5, Ui.Gris).Marge(0, 8, 0, 0));

            StackPanel prof = Ui.Pile(Ui.Rang(Ui.Glyphe("", 20, Ui.Accent).Marge(0, 0, 10, 0), Ui.T("Ton professeur propose", 17, null, true)));
            if (b.AvisProfesseur)
            {
                prof.Children.Add(Ui.T(b.ProfNom == "" ? "Pas de lacune : il a regardé ta copie." : b.ProfNom, 19, null, true).Marge(0, 12, 0, 4));
                prof.Children.Add(Ui.T(b.ProfRemarque != "" ? "« " + b.ProfRemarque + " »" : "Il a regardé ta copie et a choisi.", 13.5, Ui.Gris));
            }
            else
            {
                prof.Children.Add(Ui.T("Pas encore d'avis", 19, Ui.Gris, true).Marge(0, 12, 0, 4));
                prof.Children.Add(Ui.T("Il peut changer la proposition de l'IA à tout moment. Son choix passera devant.", 13.5, Ui.Gris));
            }

            // Le plus important : le choix du professeur s'il existe, sinon celui de l'IA. C'est la première séance du plan.
            Tache prochaine = plan.Where(t => !t.Finie && t.Origine == "rattrapage").OrderBy(t => t.Notion == b.Cause ? 0 : 1).ThenBy(t => t.Date).FirstOrDefault()
                ?? plan.FirstOrDefault(t => !t.Finie);
            StackPanel choix = Ui.Pile(Ui.Rang(Ui.Glyphe("", 20, Ui.Nuit).Marge(0, 0, 10, 0), Ui.T("Le plus important maintenant", 17, Ui.Nuit, true)));
            if (prochaine == null) choix.Children.Add(Ui.T(plan.Count > 0 ? "Tout ton rattrapage est fait. Bravo !" : "Rien à rattraper.", 19, Ui.Nuit, true).Marge(0, 12, 0, 0));
            else
            {
                choix.Children.Add(Ui.T(Majuscule(prochaine.Titre.Replace("Rattrapage : ", "").Replace("Revoir : ", "")), 19, Ui.Nuit, true).Marge(0, 12, 0, 4));
                choix.Children.Add(Ui.T((b.AvisProfesseur ? "Le choix de ton professeur passe en premier." : "Personne ne l'a contredite : on suit l'IA.") + " Ajouté à ton programme : "
                    + Temps.Quand(prochaine.Date < n.Date ? n.Date : prochaine.Date, n).ToLowerInvariant() + ", " + Temps.Duree(prochaine.Minutes) + ".", 13.5, Ui.Nuit));
                Tache ici = prochaine;
                Button go = Ui.Bouton("Commencer", () => m.Preparer(ici));
                go.HorizontalAlignment = HorizontalAlignment.Left;
                choix.Children.Add(go.Marge(0, 14, 0, 0));
            }
            Border carteChoix = Ui.Panneau(choix, 22, Ui.Accent);
            p.Children.Add(Ui.Colonnes(new double[] { 1, 1, 1 }, Ui.Panneau(ia, 22), Ui.Panneau(prof, 22).Marge(14, 0, 0, 0), carteChoix.Marge(14, 0, 0, 0)));

            // Ce que tu maîtrises : trois groupes de pastilles, sans phrases.
            StackPanel carte = Ui.Pile(Sous("Ce que tu maîtrises"));
            string[] etats = { "acquise", "incertaine", "non acquise" };
            string[] titres = { "Acquis", "Presque", "À travailler" };
            for (int i = 0; i < 3; i++)
            {
                List<EtatNotion> l = b.Notions.Where(x => i == 1 ? x.Etat != "acquise" && x.Etat != "non acquise" : x.Etat == etats[i]).ToList();
                if (l.Count == 0) continue;
                WrapPanel pastilles = Ui.Suite();
                foreach (EtatNotion x in l)
                    pastilles.Children.Add(new Border { Background = CouleurEtat(etats[i]), CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 0, 8, 8), Child = Ui.T(x.Nom, 13.5, Ui.Nuit, true) });
                TextBlock t = Ui.T(titres[i] + " (" + l.Count + ")", 15, null, true); t.Width = 150;
                carte.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, t.Marge(0, 4, 0, 0).Haut(), pastilles).Marge(0, 2, 0, 6));
            }
            p.Children.Add(Ui.Panneau(carte).Marge(0, 16, 0, 0));
            UIElement relayeur = CarteRelayeur();
            if (relayeur != null) p.Children.Add(relayeur);

            // Le plan : une ligne par séance. L'explication n'est montrée que pour la prochaine.
            if (plan.Count > 0)
            {
                StackPanel r = Ui.Pile(Sous("Ton plan de la semaine"));
                foreach (Tache t in plan)
                {
                    r.Children.Add(LigneTache(t));
                    if (t == prochaine && t.Explication != "")
                        r.Children.Add(Ui.Pile(Ui.T(t.Explication, 14), Ui.T("Exercice : " + t.Exercice, 14, Ui.Gris).Marge(0, 4, 0, 0)).Marge(36, -4, 0, 10));
                }
                p.Children.Add(Ui.Panneau(r).Marge(0, 16, 0, 0));
            }

            // Le coach : deux conseils au plus, les plus utiles.
            StackPanel coach = Ui.Pile(Sous("Le conseil du coach"));
            foreach (Conseil c in Coach.Conseils(m.D, n, Distrait).Where(c => c.Type != "cause").Take(2))
                coach.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Ui.Glyphe("", 18, Ui.Accent).Marge(0, 2, 14, 0).Haut(), Ui.T(c.Texte, 15.5)).Marge(0, 4, 0, 8));
            if (coach.Children.Count > 1) p.Children.Add(Ui.Panneau(coach).Marge(0, 16, 0, 0));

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
                    col.ToolTip = Formules.Lineaire(x.Titre);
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
