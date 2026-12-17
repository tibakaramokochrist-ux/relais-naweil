using System;
using System.Collections.Generic;
using System.Linq;

// Ce qui donne envie à l'élève d'ouvrir Dabord : voir ce qu'il gagne, voir qu'il avance.
// Comme Coeur.cs, aucune dépendance à l'affichage Windows : ce fichier est testé (tests/Tests.cs).
// Règle : on compare l'élève à lui-même, jamais aux autres. Pas de classement de la classe.
namespace Dabord
{
    /// <summary>Une notion qui a changé d'état entre deux contrôles : « À travailler », puis « Presque », puis « Acquis ».</summary>
    public class Avancee
    {
        public string Id = "", Nom = "", Avant = "", Apres = "";
        public int Pas;     // de combien de marches la notion est montée (négatif : elle a reculé)
    }

    public static class Motivation
    {
        /// <summary>0 = à travailler, 1 = presque, 2 = acquis.</summary>
        public static int Rang(string etat) { return etat == "acquise" ? 2 : etat == "non acquise" ? 0 : 1; }

        public static string Mot(string etat) { return etat == "acquise" ? "Acquis" : etat == "non acquise" ? "À travailler" : "Presque"; }

        static int Restantes(Donnees d, DateTime m) { return d.AFaire(m).Count; }

        /// <summary>
        /// Ce que l'élève gagne en finissant sa journée : dit comme une récompense, pas comme une punition.
        /// Le blocage ne change pas, seule la façon de le dire change.
        /// </summary>
        public static string Recompense(Donnees d, DateTime m)
        {
            int n = Restantes(d, m);
            string libre = m.Hour >= 17 ? "ta soirée" : "ta journée";
            if (!d.Reglages.Blocage) return n == 0 ? "Tout est fait pour aujourd'hui." : "Encore " + n + (n > 1 ? " tâches" : " tâche") + " pour finir ta journée.";
            if (n == 0) return "Tout est fait : les réseaux et les jeux sont à toi.";
            return (n == 1 ? "Finis cette tâche" : "Encore " + n + " tâches") + " et " + libre + " est libre : réseaux et jeux débloqués.";
        }

        /// <summary>Le titre et le texte de la petite fête quand l'élève finit une tâche.</summary>
        public static string[] Bravo(Donnees d, Tache t, DateTime m)
        {
            int n = Restantes(d, m);
            string titre = t.Origine == "rattrapage" ? "Une marche de plus." : t.Origine == "revision" ? "Révision faite, ça reste en tête." : "Bien joué !";
            string texte = n == 0 ? (d.Reglages.Blocage ? "Tout est fait pour aujourd'hui. Les réseaux et les jeux sont débloqués : profite." : "Tout est fait pour aujourd'hui. Profite.")
                : "Encore " + n + (n > 1 ? " tâches" : " tâche") + (d.Reglages.Blocage ? " et tu es libre." : " pour aujourd'hui.");
            int serie = Flamme.Jours(d, m);
            if (serie >= 2) texte += " Ta flamme : " + serie + " jours.";
            return new[] { titre, texte };
        }

        /// <summary>
        /// Le message dans la langue de l'élève est-il relu par un locuteur ? Tant que le statut dit « brouillon » ou « non relu »,
        /// l'écran le dit aussi (règle du cahier des charges : ne jamais présenter un brouillon comme validé).
        /// </summary>
        public static bool LangueRelue(Bilan b)
        {
            string s = (b.LangueStatut ?? "").ToUpperInvariant();
            return b.LangueTitre != "" && s != "" && !s.Contains("NON RELU") && !s.Contains("BROUILLON");
        }

        /// <summary>
        /// Ce qui a bougé entre l'avant-dernier et le dernier contrôle, sur les notions présentes dans les deux.
        /// Les progrès d'abord ; une notion qui recule est gardée, pour rester honnête.
        /// </summary>
        public static List<Avancee> Avancees(Donnees d)
        {
            List<Bilan> b = d.Bilans.OrderBy(x => x.Date, StringComparer.Ordinal).ThenBy(x => x.RecuLe, StringComparer.Ordinal).ToList();
            List<Avancee> l = new List<Avancee>();
            if (b.Count < 2) return l;
            Bilan avant = b[b.Count - 2], apres = b[b.Count - 1];
            foreach (EtatNotion n in apres.Notions)
            {
                // Même notion = même nom. Deux sujets différents (fractions en 6e, exponentielle en Tle) numérotent tous les deux N1, N2… :
                // le numéro seul ne suffit pas.
                EtatNotion v = avant.Notions.FirstOrDefault(x => x.Nom == n.Nom && x.Nom != "" && (x.Id == n.Id || x.Id == "" || n.Id == ""));
                if (v == null) continue;
                int pas = Rang(n.Etat) - Rang(v.Etat);
                if (pas != 0) l.Add(new Avancee { Id = n.Id, Nom = n.Nom, Avant = Mot(v.Etat), Apres = Mot(n.Etat), Pas = pas });
            }
            return l.OrderByDescending(x => x.Pas).ThenBy(x => x.Nom, StringComparer.CurrentCulture).ToList();
        }
    }

    /// <summary>
    /// L'écriture mathématique à l'écran : « e^u », « e^(3x) » se lisent mal. Ce découpage sépare le texte normal
    /// des exposants, que l'affichage pose en petit et en haut (eᵘ, e³ˣ). Les parenthèses qui entourent un exposant disparaissent.
    /// </summary>
    public static class Ecriture
    {
        /// <summary>Les morceaux du texte, dans l'ordre : { texte, "1" si c'est un exposant, sinon "" }.</summary>
        public static List<string[]> Morceaux(string texte)
        {
            List<string[]> l = new List<string[]>();
            System.Text.StringBuilder normal = new System.Text.StringBuilder();
            string s = texte ?? "";
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] == '^' && i + 1 < s.Length)
                {
                    string exp = null;
                    int fin = i + 1;
                    if (s[i + 1] == '(')
                    {
                        int prof = 0;
                        for (int k = i + 1; k < s.Length; k++)
                        {
                            if (s[k] == '(') prof++;
                            else if (s[k] == ')' && --prof == 0) { exp = s.Substring(i + 2, k - i - 2); fin = k + 1; break; }
                        }
                    }
                    else
                    {
                        while (fin < s.Length && (char.IsLetterOrDigit(s[fin]) || s[fin] == '²' || s[fin] == '³')) fin++;
                        if (fin > i + 1) exp = s.Substring(i + 1, fin - i - 1);
                    }
                    if (!string.IsNullOrEmpty(exp))
                    {
                        if (normal.Length > 0) { l.Add(new[] { normal.ToString(), "" }); normal.Clear(); }
                        l.Add(new[] { exp, "1" });
                        i = fin;
                        continue;
                    }
                }
                normal.Append(s[i]);
                i++;
            }
            if (normal.Length > 0 || l.Count == 0) l.Add(new[] { normal.ToString(), "" });
            return l;
        }

        /// <summary>Le même texte sans « ^ » ni parenthèses d'exposant, pour une lecture à voix haute ou une infobulle.</summary>
        public static string Simple(string texte) { return string.Concat(Morceaux(texte).Select(m => m[0])); }
    }

    /// <summary>Une fois où l'élève a expliqué une notion à un camarade. Le nom du camarade n'est pas gardé.</summary>
    public class Aide
    {
        public string Notion = "", Nom = "", Le = "";
    }

    /// <summary>
    /// Les badges de relayeur (idée I20) : dans une classe de 80, l'élève qui maîtrise une notion l'explique à celui qui bloque.
    /// On valorise l'entraide, pas la note. Version simple : l'élève déclare son aide ; le professeur pourra la confirmer
    /// quand les binômes d'entraide (idée I5) existeront. Une aide par notion et par jour, pour que le badge garde sa valeur.
    /// </summary>
    public static class Relayeur
    {
        public static readonly int[] Seuils = { 1, 3, 6, 10 };
        public static readonly string[] Titres = { "Relayeur", "Relayeur confirmé", "Grand relayeur", "Pilier de la classe" };

        /// <summary>Les notions que l'élève peut expliquer : acquises au dernier contrôle, les plus avancées d'abord.</summary>
        public static List<EtatNotion> Peut(Donnees d)
        {
            Bilan b = d.Bilans.OrderBy(x => x.Date, StringComparer.Ordinal).LastOrDefault();
            if (b == null) return new List<EtatNotion>();
            return b.Notions.Where(n => n.Etat == "acquise").OrderByDescending(n => Chemin.Niveau(n.Classe)).ThenBy(n => b.Notions.IndexOf(n)).ToList();
        }

        public static bool DejaAujourdhui(Donnees d, string notion, DateTime m) { return d.Aides.Any(a => a.Notion == notion && a.Le == Temps.Cle(m)); }

        /// <summary>Note une aide. Refusée si la notion n'est pas acquise, ou déjà notée aujourd'hui.</summary>
        public static bool Noter(Donnees d, string notion, DateTime m)
        {
            EtatNotion n = Peut(d).FirstOrDefault(x => x.Id == notion);
            if (n == null || DejaAujourdhui(d, notion, m)) return false;
            d.Aides.Add(new Aide { Notion = n.Id, Nom = n.Nom, Le = Temps.Cle(m) });
            return true;
        }

        /// <summary>Le nombre de badges gagnés (0 à 4).</summary>
        public static int Niveau(Donnees d) { return Seuils.Count(s => d.Aides.Count >= s); }

        /// <summary>Ce qu'il manque pour le badge suivant, ou "" si tous sont gagnés.</summary>
        public static string Suivant(Donnees d)
        {
            int n = Niveau(d);
            if (n >= Seuils.Length) return "";
            int reste = Seuils[n] - d.Aides.Count;
            return "Encore " + reste + (reste > 1 ? " aides" : " aide") + " pour devenir « " + Titres[n] + " ».";
        }
    }

    /// <summary>Une étape du chemin des notions : un « village » placé dans la colonne de sa classe.</summary>
    public class Etape
    {
        public string Id = "", Nom = "", Classe = "", Etat = "";
        public int Colonne, Rang;
        public List<string> Prerequis = new List<string>();
        public bool Cause, Ici;     // la vraie cause ; « tu es ici » (la prochaine marche à monter)
    }

    /// <summary>
    /// Le chemin des notions (idée I19) : le graphe des prérequis du diagnostic, dessiné comme un chemin
    /// qui monte de classe en classe (CE2, CM1, CM2, 6e…). L'élève voit où il est et pourquoi on commence par là.
    /// </summary>
    public static class Chemin
    {
        static readonly string[] Ordre = { "CP", "CE1", "CE2", "CM1", "CM2", "6e", "5e", "4e", "3e", "2de", "1re", "Tle" };

        public static int Niveau(string classe)
        {
            int i = Array.FindIndex(Ordre, x => string.Equals(x, (classe ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            return i < 0 ? Ordre.Length : i;
        }

        /// <summary>
        /// Les étapes du dernier bilan. Les prérequis viennent du paquet ; s'il n'en a pas (ancien paquet), de « secours »
        /// (le sujet du contrôle, s'il est sur ce PC) ; sinon les notions sont seulement rangées par classe, sans liens.
        /// </summary>
        public static List<Etape> Etapes(Bilan b, Dictionary<string, List<string>> secours)
        {
            List<Etape> l = new List<Etape>();
            if (b == null) return l;
            List<string> classes = b.Notions.Select(n => n.Classe).Distinct().OrderBy(Niveau).ThenBy(c => c, StringComparer.Ordinal).ToList();
            foreach (EtatNotion n in b.Notions)
            {
                List<string> pre = n.Prerequis.Count > 0 ? n.Prerequis : secours != null && secours.ContainsKey(n.Id) ? secours[n.Id] : new List<string>();
                Etape e = new Etape { Id = n.Id, Nom = n.Nom, Classe = n.Classe, Etat = n.Etat, Colonne = classes.IndexOf(n.Classe), Cause = n.Id == b.Cause && b.Cause != "" };
                e.Prerequis = pre.Where(p => p != n.Id && b.Notions.Any(x => x.Id == p)).Distinct().ToList();
                e.Rang = l.Count(x => x.Colonne == e.Colonne);
                l.Add(e);
            }
            // « Tu es ici » : la vraie cause si elle n'est pas acquise ; sinon la première notion non acquise dont tous les prérequis le sont.
            Etape ici = l.FirstOrDefault(e => e.Cause && e.Etat != "acquise")
                ?? l.Where(e => e.Etat != "acquise" && e.Prerequis.All(p => l.First(x => x.Id == p).Etat == "acquise")).OrderBy(e => e.Colonne).ThenBy(e => e.Rang).FirstOrDefault();
            if (ici != null) ici.Ici = true;
            return l;
        }

        /// <summary>« du CE2 », « de la 2de » : les classes du primaire sont masculines (le CE2), celles du secondaire féminines (la 6e, la Tle).</summary>
        public static string Du(string classe) { return (Niveau(classe) <= Niveau("CM2") ? "du " : "de la ") + classe; }

        /// <summary>« au CM2 », « à la Tle ».</summary>
        public static string Au(string classe) { return (Niveau(classe) <= Niveau("CM2") ? "au " : "à la ") + classe; }

        /// <summary>Le titre de la carte : « Ton chemin, du CE2 à la 6e », « Ton chemin, de la 2de à la Tle ».</summary>
        public static string Titre(List<Etape> l)
        {
            List<string> c = l.OrderBy(e => e.Colonne).Select(e => e.Classe).Distinct().ToList();
            return c.Count == 0 ? "Ton chemin" : c.Count == 1 ? "Ton chemin en " + c[0] : "Ton chemin, " + Du(c.First()) + " " + Au(c.Last());
        }

        /// <summary>Le nombre de classes (colonnes) du chemin.</summary>
        public static int Colonnes(List<Etape> l) { return l.Count == 0 ? 0 : l.Max(e => e.Colonne) + 1; }
    }

    /// <summary>Un jour des 7 derniers, pour les petits ronds de la flamme.</summary>
    public class JourFlamme
    {
        public DateTime Jour;
        public string Etat = "";    // « travail », « grace », « rien » ou « aujourdhui » (pas encore travaillé)
    }

    /// <summary>
    /// La flamme : le nombre de jours de travail de suite (idée I18).
    /// Elle pardonne : un jour sans travail par semaine est un « jour de grâce » (coupure de courant, PC pris par
    /// un frère, marché avec les parents). L'élève n'est pas puni pour son équipement ni pour sa vie de famille.
    /// Elle ne s'éteint qu'après deux jours manqués de suite, ou deux jours manqués en moins de 7 jours.
    /// </summary>
    public static class Flamme
    {
        /// <summary>Un jour compte s'il y a eu au moins 10 minutes de travail mesurées, ou une tâche finie.</summary>
        public const int MinutesMini = 10;

        public static bool Travaille(Donnees d, DateTime jour)
        {
            string k = Temps.Cle(jour);
            int min;
            return d.Etude.TryGetValue(k, out min) && min >= MinutesMini || d.Taches.Any(t => t.Finie && t.FinieLe == k);
        }

        /// <summary>Les jours qui forment la flamme qui se termine à « fin » (compris), et les jours de grâce utilisés.</summary>
        static int Serie(Donnees d, DateTime fin, List<DateTime> graces)
        {
            int n = 0;
            DateTime derniereGrace = DateTime.MaxValue;
            for (DateTime j = fin.Date; j > fin.Date.AddDays(-400); j = j.AddDays(-1))
            {
                if (Travaille(d, j)) { n++; continue; }
                // Un jour manqué est pardonné si le jour d'avant est travaillé, et si aucune autre grâce n'a servi dans les 7 jours.
                bool veille = Travaille(d, j.AddDays(-1));
                if (n > 0 && veille && (derniereGrace - j).TotalDays >= 7) { derniereGrace = j; if (graces != null) graces.Add(j); continue; }
                break;
            }
            return n;
        }

        /// <summary>La flamme d'aujourd'hui. Tant que la journée n'est pas finie, ne pas avoir encore travaillé n'éteint rien.</summary>
        public static int Jours(Donnees d, DateTime m) { return Serie(d, Travaille(d, m) ? m.Date : m.Date.AddDays(-1), null); }

        /// <summary>Le jour de grâce de la semaine a-t-il déjà servi ?</summary>
        public static bool GraceUtilisee(Donnees d, DateTime m)
        {
            List<DateTime> g = new List<DateTime>();
            Serie(d, Travaille(d, m) ? m.Date : m.Date.AddDays(-1), g);
            return g.Any(x => (m.Date - x).TotalDays < 7);
        }

        /// <summary>La plus longue flamme sur les 60 derniers jours (l'historique gardé par Dabord).</summary>
        public static int Record(Donnees d, DateTime m)
        {
            int r = Jours(d, m);
            for (int i = 1; i <= 60; i++) if (Travaille(d, m.Date.AddDays(-i))) r = Math.Max(r, Serie(d, m.Date.AddDays(-i), null));
            return r;
        }

        /// <summary>Les 7 derniers jours, du plus ancien à aujourd'hui.</summary>
        public static List<JourFlamme> Semaine(Donnees d, DateTime m)
        {
            List<DateTime> g = new List<DateTime>();
            Serie(d, Travaille(d, m) ? m.Date : m.Date.AddDays(-1), g);
            List<JourFlamme> l = new List<JourFlamme>();
            for (int i = 6; i >= 0; i--)
            {
                DateTime j = m.Date.AddDays(-i);
                l.Add(new JourFlamme { Jour = j, Etat = Travaille(d, j) ? "travail" : g.Contains(j) ? "grace" : i == 0 ? "aujourdhui" : "rien" });
            }
            return l;
        }

        /// <summary>La phrase sous la flamme.</summary>
        public static string Phrase(Donnees d, DateTime m)
        {
            int n = Jours(d, m);
            bool fait = Travaille(d, m);
            if (n == 0) return "Allume ta flamme : " + MinutesMini + " minutes de travail aujourd'hui suffisent.";
            if (!fait) return MinutesMini + " minutes de travail aujourd'hui, et ta flamme passe à " + (n + 1) + " jours.";
            if (GraceUtilisee(d, m)) return "Un jour sans travail cette semaine a été pardonné (coupure, PC pris, imprévu). Ta flamme tient.";
            return "Aujourd'hui compte déjà. Reviens demain pour la garder.";
        }
    }

    /// <summary>
    /// Les signaux de décrochage (exigence 05 du cahier des charges). Trois signaux mesurés sur ce PC ;
    /// un seul ne veut rien dire, deux ensemble déclenchent l'alerte. Les seuils sont des choix de départ,
    /// à régler avec de vrais élèves : ils sont écrits ici pour être contestés.
    /// </summary>
    public static class Decrochage
    {
        public class Alerte
        {
            public bool Forte;      // deux signaux ou plus
            public List<string> Raisons = new List<string>();
        }

        static int Minutes(Donnees d, DateTime de, int jours)
        {
            int total = 0;
            for (int i = 0; i < jours; i++) { int v; if (d.Etude.TryGetValue(Temps.Cle(de.AddDays(-i)), out v)) total += v; }
            return total;
        }

        /// <summary>Null s'il n'y a aucun signal.</summary>
        public static Alerte Signaux(Donnees d, DateTime m)
        {
            Alerte a = new Alerte();
            DateTime hier = m.Date.AddDays(-1);
            // 1. La flamme s'est éteinte après au moins 3 jours.
            int avant = 0;
            for (int i = 2; i <= 9 && avant == 0; i++) if (Flamme.Travaille(d, m.Date.AddDays(-i))) avant = Flamme.Jours(d, m.Date.AddDays(-i));
            if (Flamme.Jours(d, m) == 0 && avant >= 3) a.Raisons.Add("Ta flamme de " + avant + " jours s'est éteinte.");
            // 2. Le temps de travail s'effondre : moins de 40 % de la semaine d'avant, qui comptait au moins 1 heure.
            int cette = Minutes(d, hier, 7), precedente = Minutes(d, hier.AddDays(-7), 7);
            if (precedente >= 60 && cette < 0.4 * precedente) a.Raisons.Add("Cette semaine : " + Temps.Duree(cette) + " de travail, contre " + Temps.Duree(precedente) + " la semaine d'avant.");
            // 3. Le rattrapage n'avance plus : au moins 2 séances en retard de 2 jours ou plus.
            int retard = d.Taches.Count(t => !t.Finie && (t.Origine == "rattrapage" || t.Origine == "revision") && (m.Date - t.Date).TotalDays >= 2);
            if (retard >= 2) a.Raisons.Add(retard + " séances de rattrapage attendent depuis plus de 2 jours.");
            if (a.Raisons.Count == 0) return null;
            a.Forte = a.Raisons.Count >= 2;
            return a;
        }
    }
}
