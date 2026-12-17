using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Le coeur de l'application : aucune dépendance à Windows, pour pouvoir le reprendre sur Android.
namespace Dabord
{
    public class Tache
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Titre = "";
        public string Pour = "";        // aaaa-mm-jj
        public int Minutes = 30;
        public int Faites;              // minutes déjà travaillées
        public bool Finie;
        public string FinieLe = "";
        public string Bilan = "";
        // Tâches reçues de la correction des copies (vides pour une tâche écrite par l'élève).
        public string Cle = "";         // évaluation/identifiant, pour ne pas importer deux fois
        public string Origine = "";     // « rattrapage » ou « revision »
        public string Notion = "", Explication = "", Exercice = "";

        internal DateTime Date { get { return Temps.Jour(Pour); } }
        internal int Reste { get { return Math.Max(10, Minutes - Faites); } }
    }

    public class Cours
    {
        public string Nom = "";
        public string Type = "";        // CM, TD, TP...
        public string Prof = "";
        public string Salle = "";
        public string Date = "";        // vide : toutes les semaines ; sinon ce jour-là seulement
        public string Volume = "";      // « 12h/15 », tel que l'école l'écrit
        public int Jour = 1;            // 1 = lundi ... 7 = dimanche
        public int Debut = 8 * 60;      // minutes depuis minuit
        public int Fin = 10 * 60;
        internal bool Le(DateTime j) { return Date == "" || Date == null ? Jour == Temps.Numero(j) : Date == Temps.Cle(j); }
        internal bool Passe(DateTime m) { return !string.IsNullOrEmpty(Date) && Temps.Jour(Date) < m.Date; }
    }

    public class Interet
    {
        public string Nom = "";
        public int MinutesParSemaine = 120;
    }

    /// <summary>Une distraction à bloquer : des sites, des programmes, et un titre de secours.</summary>
    public class Regle
    {
        public string Nom = "";
        public bool Active = true;
        public List<string> Sites = new List<string>();
        public List<string> Programmes = new List<string>();
        public List<string> Sauf = new List<string>();
        public bool ParTitre;

        static bool Couvre(string site, string domaine) { return domaine == site || domaine.EndsWith("." + site, StringComparison.Ordinal); }

        public bool Correspond(string programme, string domaine, string titre, bool navigateur)
        {
            if (!navigateur) return Programmes.Contains(programme);
            if (domaine != "") return !Sauf.Any(s => Couvre(s, domaine)) && Sites.Any(s => Couvre(s, domaine));
            // Adresse illisible (application web, plein écran) : on se rabat sur le titre de la fenêtre.
            return ParTitre && (" " + titre + " ").IndexOf(" " + Nom + " ", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static Regle R(string nom, bool active, string sites, string programmes)
        {
            Func<string, List<string>> l = s => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            return new Regle { Nom = nom, Active = active, Sites = l(sites), Programmes = l(programmes), ParTitre = nom.Length > 3 };
        }

        public static List<Regle> ParDefaut()
        {
            List<Regle> l = new List<Regle>
            {
                R("TikTok", true, "tiktok.com", "tiktok"),
                R("Instagram", true, "instagram.com", "instagram"),
                R("Facebook", true, "facebook.com", "facebook"),
                R("X", true, "x.com twitter.com", "twitter"),
                R("Snapchat", true, "snapchat.com", "snapchat"),
                R("YouTube", true, "youtube.com", ""),
                R("Twitch", true, "twitch.tv", "twitch"),
                R("Netflix", true, "netflix.com", "netflix"),
                R("Reddit", true, "reddit.com", ""),
                R("Pinterest", true, "pinterest.com pinterest.fr", ""),
                R("Roblox", true, "roblox.com", "robloxplayerbeta"),
                R("Fortnite", true, "", "fortniteclient-win64-shipping fortnitelauncher"),
                R("Steam", true, "", "steam steamwebhelper"),
                R("Discord", false, "discord.com", "discord"),
                R("WhatsApp", false, "web.whatsapp.com", "whatsapp whatsapp.root"),
                R("Telegram", false, "web.telegram.org", "telegram")
            };
            l[5].Sauf.Add("music.youtube.com");
            return l;
        }

        /// <summary>Crée une règle à partir de ce que tape l'étudiant : « jeux.fr », « https://... » ou « monjeu.exe ».</summary>
        public static Regle Depuis(string saisie)
        {
            string s = saisie.Trim().ToLowerInvariant();
            if (s == "") return null;
            Regle r = new Regle { Nom = saisie.Trim() };
            if (s.EndsWith(".exe", StringComparison.Ordinal)) r.Programmes.Add(s.Substring(0, s.Length - 4));
            else if (s.Contains(".")) { string d = Adresse.Domaine(s); if (d == "") return null; r.Nom = d; r.Sites.Add(d); }
            else r.Programmes.Add(s);
            return r;
        }
    }

    public static class Adresse
    {
        /// <summary>Ne garde que le nom du site. Le reste de l'adresse n'est ni lu ni enregistré.</summary>
        public static string Domaine(string adresse)
        {
            string s = (adresse ?? "").Trim().ToLowerInvariant();
            int i = s.IndexOf("://", StringComparison.Ordinal);
            if (i >= 0)
            {
                if (!s.StartsWith("http", StringComparison.Ordinal)) return "";
                s = s.Substring(i + 3);
            }
            s = s.Split('/', '?', '#')[0];
            i = s.LastIndexOf('@'); if (i >= 0) s = s.Substring(i + 1);
            s = s.Split(':')[0];
            if (s.StartsWith("www.", StringComparison.Ordinal)) s = s.Substring(4);
            if (s.IndexOf('.') <= 0 || s.EndsWith(".", StringComparison.Ordinal) || s.Any(c => !(char.IsLetterOrDigit(c) || c == '.' || c == '-'))) return "";
            return s;
        }
    }

    public class Reglages
    {
        public bool Blocage = true;
        public int DebutJour = 7 * 60;
        public int FinJour = 22 * 60;
        public int EtudeMax = 180;      // minutes d'étude proposées par jour, au plus
        public int Seance = 45;
        public int PausesParJour = 3;
        public int PauseMinutes = 5;
        public int RappelMinutes = 45;  // 0 = jamais
        public string Theme = "auto";  // auto, sombre ou clair
        public string Palette = "dabord"; // une palette toute faite, ou « perso »
        public List<string> Perso = new List<string>(); // principale, vive, douce
        public Dictionary<string, string> Matieres = new Dictionary<string, string>(); // la couleur choisie pour une matière
        public List<string> Choix = new List<string>(); // la feuille et les groupes choisis à la dernière importation
        public bool Accueilli;
        public string Profil = "";      // « eleve », « professeur » ou « admin » ; vide : à choisir au lancement
        public string Code = "";        // empreinte du code du professeur (jamais le code lui-même)
        public bool MisesAJour = true;  // chercher une nouvelle version une fois par jour
        public bool DemarrageVu;        // le lancement avec Windows a déjà été mis en place une fois
    }

    public class Donnees
    {
        public List<Tache> Taches = new List<Tache>();
        public List<Cours> Cours = new List<Cours>();
        public List<Interet> Interets = new List<Interet>();
        public List<Regle> Regles = new List<Regle>();
        public Reglages Reglages = new Reglages();
        public Dictionary<string, Dictionary<string, int>> Temps = new Dictionary<string, Dictionary<string, int>>();
        public Dictionary<string, int> Etude = new Dictionary<string, int>();   // minutes de travail par jour
        public List<Bilan> Bilans = new List<Bilan>();                         // résultats reçus des contrôles
        public string Eleve = "";
        public string PausesJour = "";
        public int PausesPrises;

        public int PausesRestantes(DateTime m)
        {
            int prises = PausesJour == Dabord.Temps.Cle(m) ? PausesPrises : 0;
            return Math.Max(0, Reglages.PausesParJour - prises);
        }

        public void PrendrePause(DateTime m)
        {
            if (PausesJour != Dabord.Temps.Cle(m)) { PausesJour = Dabord.Temps.Cle(m); PausesPrises = 0; }
            PausesPrises++;
        }

        /// <summary>Les tâches à finir aujourd'hui, retards compris, les plus anciennes d'abord.</summary>
        public List<Tache> AFaire(DateTime m)
        {
            return Taches.Where(t => !t.Finie && t.Date <= m.Date).OrderBy(t => t.Date).ThenBy(t => t.Minutes).ToList();
        }

        public void Compter(DateTime m, string nom, int secondes)
        {
            Dictionary<string, int> j;
            string cle = Dabord.Temps.Cle(m);
            if (!Temps.TryGetValue(cle, out j)) Temps[cle] = j = new Dictionary<string, int>();
            int avant; j.TryGetValue(nom, out avant);
            j[nom] = avant + secondes;
        }

        public Regle Trouver(string programme, string domaine, string titre, bool navigateur)
        {
            return Regles.FirstOrDefault(r => r.Correspond(programme, domaine, titre, navigateur));
        }

        /// <summary>La tâche qui justifie le blocage maintenant, ou null si l'étudiant est libre.</summary>
        public Tache Bloque(Regle r, DateTime m, DateTime libreJusqua, List<Creneau> programme)
        {
            if (!Reglages.Blocage || r == null || !r.Active || m < libreJusqua) return null;
            // Rien à finir aujourd'hui : on est libre, même si le programme propose d'avancer une autre tâche.
            List<Tache> dues = AFaire(m);
            if (dues.Count == 0) return null;
            Creneau c = programme.FirstOrDefault(x => x.Contient(m));
            if (c != null && c.Type == Creneau.Etude && c.TacheId != "")
            {
                Tache prevue = Taches.FirstOrDefault(t => t.Id == c.TacheId && !t.Finie);
                if (prevue != null) return prevue;
            }
            return dues[0];
        }
    }

    public class Creneau
    {
        public const string Classe = "cours", Etude = "etude", Passion = "passion";
        public DateTime Jour;
        public int Debut, Fin;
        public string Type = Etude, Nom = "", Salle = "", Detail = "", TacheId = "";
        public bool Contient(DateTime m) { int k = m.Hour * 60 + m.Minute; return m.Date == Jour && k >= Debut && k < Fin; }
    }

    public static class Temps
    {
        public static readonly CultureInfo Fr = new CultureInfo("fr-FR");
        public static readonly string[] Jours = { "", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche" };

        public static string Cle(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static DateTime Jour(string cle)
        {
            DateTime d;
            return DateTime.TryParseExact(cle, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MaxValue.Date;
        }
        public static int Numero(DateTime d) { return d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek; }
        public static string Heure(int min) { return (min / 60) + "h" + (min % 60).ToString("00"); }
        public static string Duree(int min)
        {
            if (min < 60) return min + " min";
            return (min / 60) + " h" + (min % 60 == 0 ? "" : " " + (min % 60).ToString("00"));
        }

        /// <summary>« 8h », « 8h30 », « 08:30 » ou « 8 » en minutes, sinon -1.</summary>
        public static int LireHeure(string s)
        {
            string[] p = s.Trim().ToLowerInvariant().Replace(" ", "").Replace('h', ':').Split(':');
            int h, m = 0;
            if (p.Length > 2 || !int.TryParse(p[0], out h)) return -1;
            if (p.Length == 2 && p[1] != "" && !int.TryParse(p[1], out m)) return -1;
            return h >= 0 && h < 24 && m >= 0 && m < 60 ? h * 60 + m : -1;
        }

        public static string Quand(DateTime jour, DateTime m)
        {
            int n = (jour - m.Date).Days;
            if (jour == DateTime.MaxValue.Date) return "sans date";
            if (n < -1) return "en retard de " + -n + " jours";
            if (n == -1) return "en retard d'un jour";
            if (n == 0) return "aujourd'hui";
            if (n == 1) return "demain";
            return jour.ToString(n < 7 ? "dddd" : "d MMMM", Fr);
        }
    }

    public class Programme
    {
        public List<Creneau> Creneaux = new List<Creneau>();
        public List<string> Alertes = new List<string>();

        const int Souffle = 10, Trajet = 20;
        static readonly int[][] Repas = { new[] { 12 * 60 + 30, 13 * 60 + 15 }, new[] { 19 * 60 + 30, 20 * 60 + 15 } };

        /// <summary>
        /// Programme des 7 prochains jours. Les cours sont fixes ; on place ensuite les tâches par date limite,
        /// puis les passions, puis les révisions des cours s'il reste de la place.
        /// </summary>
        public static Programme Faire(Donnees d, DateTime m)
        {
            Programme p = new Programme();
            Reglages r = d.Reglages;
            DateTime[] jours = Enumerable.Range(0, 7).Select(i => m.Date.AddDays(i)).ToArray();
            Dictionary<DateTime, List<int[]>> libre = new Dictionary<DateTime, List<int[]>>();
            Dictionary<DateTime, int> etude = new Dictionary<DateTime, int>();

            foreach (DateTime j in jours)
            {
                List<int[]> l = new List<int[]> { new[] { r.DebutJour, r.FinJour } };
                foreach (Cours c in d.Cours.Where(c => c.Le(j)).OrderBy(c => c.Debut))
                {
                    p.Creneaux.Add(new Creneau { Jour = j, Debut = c.Debut, Fin = c.Fin, Type = Creneau.Classe, Nom = c.Nom, Salle = c.Salle, Detail = string.Join(", ", new[] { c.Type, c.Salle }.Where(x => !string.IsNullOrEmpty(x))) });
                    Retirer(l, c.Debut - Trajet, c.Fin + Trajet);
                }
                foreach (int[] repas in Repas) Retirer(l, repas[0], repas[1]);
                if (j == m.Date) Retirer(l, 0, Arrondi(m.Hour * 60 + m.Minute));
                libre[j] = l;
                etude[j] = 0;
            }

            foreach (Tache t in d.Taches.Where(t => !t.Finie).OrderBy(t => t.Date).ThenByDescending(t => t.Reste))
            {
                int reste = t.Reste;
                DateTime limite = t.Date < m.Date ? m.Date : t.Date;
                // Un rattrapage ou une révision espacée se fait LE jour prévu, pas avant : l'espacement est
                // ce qui fait retenir. Une tâche écrite par l'élève a une date limite : on peut l'avancer.
                bool aSonJour = t.Origine == "rattrapage" || t.Origine == "revision";
                foreach (DateTime j in jours.Where(j => j <= limite && (!aSonJour || j == limite)))
                {
                    // Une tâche pour le jour même passe avant la limite quotidienne.
                    while (reste > 0 && (etude[j] < r.EtudeMax || j == limite))
                    {
                        int voulu = Math.Min(reste, r.Seance);
                        int[] place = Prendre(libre[j], voulu, Math.Min(voulu, 20), false);
                        if (place == null) break;
                        int duree = place[1] - place[0];
                        p.Creneaux.Add(new Creneau { Jour = j, Debut = place[0], Fin = place[1], Nom = t.Titre, TacheId = t.Id });
                        etude[j] += duree;
                        reste -= duree;
                    }
                }
                if (reste > 0 && limite <= jours[6])
                    p.Alertes.Add("Il manque " + Temps.Duree(reste) + " pour finir « " + t.Titre + " » à temps. Commence plus tôt ou réduis autre chose.");
            }

            // Chaque passion revient sur des jours différents, plutôt en fin de journée.
            List<Interet> envies = d.Interets.Where(i => i.MinutesParSemaine > 0).ToList();
            int decalage = 0;
            foreach (Interet i in envies)
            {
                int seance = i.MinutesParSemaine >= 60 ? 60 : i.MinutesParSemaine;
                int nombre = (int)Math.Ceiling(i.MinutesParSemaine / (double)seance), placees = 0;
                int pas = Math.Max(1, 7 / Math.Min(7, nombre));
                List<int> ordre = Enumerable.Range(0, 7).Select(k => (decalage + k * pas) % 7).Concat(Enumerable.Range(0, 7)).Distinct().ToList();
                for (int tour = 0; tour < 2 && placees < nombre; tour++)
                    foreach (int k in ordre)
                    {
                        if (placees >= nombre) break;
                        int voulu = Math.Min(seance, i.MinutesParSemaine - placees * seance);
                        int[] place = Prendre(libre[jours[k]], voulu, voulu, true);
                        if (place == null) continue;
                        p.Creneaux.Add(new Creneau { Jour = jours[k], Debut = place[0], Fin = place[1], Type = Creneau.Passion, Nom = i.Nom });
                        placees++;
                    }
                if (placees < nombre) p.Alertes.Add("Pas assez de temps libre pour tout ton temps de " + i.Nom + " cette semaine.");
                decalage++;
            }

            foreach (string nom in d.Cours.Select(c => c.Nom).Where(n => n != "").Distinct())
                foreach (DateTime j in jours)
                {
                    Cours c = d.Cours.FirstOrDefault(x => x.Nom == nom && x.Le(j));
                    if (c == null) continue;
                    DateTime k = jours.FirstOrDefault(x => x >= j && etude[x] + 30 <= r.EtudeMax && libre[x].Any(z => z[1] - Math.Max(z[0], x == j ? c.Fin : 12 * 60) >= 30));
                    if (k == default(DateTime)) break;
                    int[] place = Prendre(libre[k], 30, 30, false, k == j ? c.Fin : 12 * 60);
                    if (place == null) break;
                    p.Creneaux.Add(new Creneau { Jour = k, Debut = place[0], Fin = place[1], Nom = "Revoir " + nom });
                    etude[k] += 30;
                    break;
                }

            p.Creneaux = p.Creneaux.OrderBy(c => c.Jour).ThenBy(c => c.Debut).ToList();
            return p;
        }

        static int Arrondi(int min) { return (min + 4) / 5 * 5; }

        static void Retirer(List<int[]> libre, int a, int b)
        {
            for (int i = libre.Count - 1; i >= 0; i--)
            {
                int[] z = libre[i];
                if (b <= z[0] || a >= z[1]) continue;
                libre.RemoveAt(i);
                if (b < z[1]) libre.Insert(i, new[] { b, z[1] });
                if (a > z[0]) libre.Insert(i, new[] { z[0], a });
            }
        }

        /// <summary>Réserve la première place assez grande (ou la dernière), avec un souffle autour.</summary>
        static int[] Prendre(List<int[]> libre, int voulu, int mini, bool finDeJournee, int apres = 0)
        {
            IEnumerable<int[]> zones = libre.Select(z => new[] { Math.Max(z[0], apres), z[1] });
            zones = finDeJournee ? zones.OrderByDescending(z => z[1]) : zones.OrderBy(z => z[0]);
            zones = zones.ToList();
            int[] zone = zones.FirstOrDefault(z => z[1] - z[0] >= voulu) ?? zones.FirstOrDefault(z => z[1] - z[0] >= mini);
            if (zone == null) return null;
            int duree = Math.Min(voulu, zone[1] - zone[0]);
            int debut = finDeJournee ? zone[1] - duree : zone[0];
            Retirer(libre, debut - Souffle, debut + duree + Souffle);
            return new[] { debut, debut + duree };
        }

        /// <summary>Ce que l'emploi du temps dit de la semaine, en phrases courtes.</summary>
        public static List<string> Analyser(Donnees d)
        {
            List<string> l = new List<string>();
            if (d.Cours.Count == 0) return l;
            int total = d.Cours.Sum(c => c.Fin - c.Debut);
            l.Add(Temps.Duree(total) + " de cours par semaine, dans " + d.Cours.Select(c => c.Nom).Distinct().Count() + " matières.");
            var parJour = Enumerable.Range(1, 7).Select(j => new { j, min = d.Cours.Where(c => c.Jour == j).Sum(c => c.Fin - c.Debut) }).ToList();
            var lourd = parJour.OrderByDescending(x => x.min).First();
            l.Add("Ta journée la plus chargée est " + Temps.Jours[lourd.j] + " (" + Temps.Duree(lourd.min) + "). N'y mets pas de gros devoir.");
            List<string> vides = parJour.Where(x => x.min == 0 && x.j < 7).Select(x => Temps.Jours[x.j]).ToList();
            if (vides.Count > 0) l.Add("Sans cours : " + string.Join(", ", vides) + ". C'est le bon moment pour les gros travaux.");
            foreach (IGrouping<int, Cours> g in d.Cours.GroupBy(c => c.Jour).OrderBy(g => g.Key))
            {
                List<Cours> o = g.OrderBy(c => c.Debut).ToList();
                for (int i = 1; i < o.Count; i++)
                {
                    if (o[i].Debut < o[i - 1].Fin) l.Add("Deux cours se chevauchent " + Temps.Jours[g.Key] + " : " + o[i - 1].Nom + " et " + o[i].Nom + ". Vérifie les heures.");
                    else if (o[i].Debut - o[i - 1].Fin >= 90) l.Add("Trou de " + Temps.Duree(o[i].Debut - o[i - 1].Fin) + " " + Temps.Jours[g.Key] + " à " + Temps.Heure(o[i - 1].Fin) + ", utile pour avancer un devoir.");
                }
            }
            return l;
        }
    }
}
