using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

// Ce que Dabord reçoit de la correction des copies : la note, le diagnostic, le plan de rattrapage.
// Comme Coeur.cs, aucune dépendance à l'affichage Windows.
namespace Dabord
{
    public class EtatNotion
    {
        public string Id = "", Nom = "", Classe = "", Etat = "";
        public double Probabilite;
        /// <summary>Les notions à maîtriser avant celle-ci (graphe des prérequis), pour le chemin des notions.</summary>
        public List<string> Prerequis = new List<string>();
    }

    public class Conseil
    {
        public string Type = "", Texte = "", Pourquoi = "";
    }

    public class Bilan
    {
        public string Evaluation = "", Titre = "", Date = "", Classe = "", Eleve = "";
        public int Note, Sur;
        public List<int> AVerifier = new List<int>();
        public List<EtatNotion> Notions = new List<EtatNotion>();
        public string Cause = "", CauseNom = "", CauseClasse = "";
        public double CauseCertitude;
        public bool CauseCertaine, CauseParProfesseur;
        // La proposition de l'IA (gardée même si le professeur l'a changée) et celle du professeur.
        public string IaNom = "", ProfNom = "", ProfRemarque = "";
        public double IaCertitude;
        public bool AvisProfesseur;
        public List<string> CauseExplique = new List<string>();
        public List<Conseil> Conseils = new List<Conseil>();
        public string RecuLe = "";
        // Le message dans la langue de l'élève (idée I21) : texte, statut de relecture, et voix enregistrée par une personne (WAV en base64).
        public string Langue = "", LangueStatut = "", LangueTitre = "", LanguePlan = "", LangueAudio = "", LangueVoixPar = "";
    }

    public static class Paquet
    {
        public const string Format = "relais-paquet/1";

        static Dictionary<string, object> D(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        static IEnumerable<object> L(object o) { System.Collections.IEnumerable e = o as System.Collections.IEnumerable; return e == null || o is string ? Enumerable.Empty<object>() : e.Cast<object>(); }
        static string S(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        static int I(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : 0; }
        static double F(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : 0; }

        /// <summary>Lit un paquet. Renvoie null si ce n'est pas un paquet de correction valide.</summary>
        public static Dictionary<string, object> Lire(string json)
        {
            try
            {
                Dictionary<string, object> p = new JavaScriptSerializer { MaxJsonLength = 5000000 }.DeserializeObject(json) as Dictionary<string, object>;
                return p != null && S(p, "format") == Format && S(p, "eleve") != "" ? p : null;
            }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        /// <summary>
        /// Range le bilan et ajoute les tâches de rattrapage. Les tâches sont des tâches Dabord comme les autres :
        /// elles entrent dans le programme et, le jour venu, les distractions restent bloquées tant qu'elles ne sont pas faites.
        /// Importer deux fois le même paquet ne crée rien en double. Renvoie le nombre de tâches ajoutées, ou -1.
        /// </summary>
        public static int Importer(Donnees d, string json, DateTime m)
        {
            Dictionary<string, object> p = Lire(json);
            if (p == null) return -1;
            Dictionary<string, object> ev = D(p.ContainsKey("evaluation") ? p["evaluation"] : null);
            Bilan b = new Bilan
            {
                Evaluation = S(ev, "id"), Titre = S(ev, "titre"), Date = S(ev, "date"), Classe = S(p, "classe"), Eleve = S(p, "eleve"),
                Note = I(p, "note"), Sur = I(p, "sur"), RecuLe = Temps.Cle(m)
            };
            foreach (object q in L(p.ContainsKey("a_verifier") ? p["a_verifier"] : null)) b.AVerifier.Add(Convert.ToInt32(q, CultureInfo.InvariantCulture));
            foreach (object o in L(p.ContainsKey("notions") ? p["notions"] : null))
            {
                Dictionary<string, object> n = D(o);
                EtatNotion e = new EtatNotion { Id = S(n, "id"), Nom = S(n, "nom"), Classe = S(n, "classe"), Etat = S(n, "etat"), Probabilite = F(n, "probabilite") };
                foreach (object x in L(n.ContainsKey("prerequis") ? n["prerequis"] : null)) e.Prerequis.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
                b.Notions.Add(e);
            }
            Dictionary<string, object> c = D(p.ContainsKey("cause") ? p["cause"] : null);
            if (c.Count > 0)
            {
                b.Cause = S(c, "notion"); b.CauseNom = S(c, "nom"); b.CauseClasse = S(c, "classe");
                b.CauseCertitude = F(c, "certitude"); b.CauseCertaine = c.ContainsKey("certaine") && c["certaine"] is bool && (bool)c["certaine"];
                b.CauseParProfesseur = c.ContainsKey("par") && Convert.ToString(c["par"]) == "professeur";
                foreach (object x in L(c.ContainsKey("explique") ? c["explique"] : null)) b.CauseExplique.Add(Convert.ToString(x));
            }
            Dictionary<string, object> lg = D(p.ContainsKey("langue_eleve") ? p["langue_eleve"] : null);
            b.Langue = S(lg, "langue"); b.LangueStatut = S(lg, "statut"); b.LangueTitre = S(lg, "titre"); b.LanguePlan = S(lg, "plan"); b.LangueVoixPar = S(lg, "voix_par");
            string audio = S(lg, "audio");
            try { if (audio != "" && audio.Length <= 1000000 && Convert.FromBase64String(audio).Length > 44) b.LangueAudio = audio; }
            catch (FormatException) { }
            Dictionary<string, object> avis = D(p.ContainsKey("avis_professeur") ? p["avis_professeur"] : null);
            b.AvisProfesseur = avis.Count > 0;
            Dictionary<string, object> ia = b.AvisProfesseur ? D(avis.ContainsKey("cause_proposee_par_ia") ? avis["cause_proposee_par_ia"] : null) : c;
            b.IaNom = S(ia, "nom"); b.IaCertitude = F(ia, "certitude");
            if (b.AvisProfesseur) { b.ProfNom = b.CauseNom; b.ProfRemarque = S(avis, "remarque"); }
            foreach (object o in L(p.ContainsKey("conseils") ? p["conseils"] : null))
            {
                Dictionary<string, object> k = D(o);
                b.Conseils.Add(new Conseil { Type = S(k, "type"), Texte = S(k, "texte"), Pourquoi = S(k, "pourquoi") });
            }
            d.Bilans.RemoveAll(x => x.Evaluation == b.Evaluation && x.Eleve == b.Eleve);
            d.Bilans.Add(b);
            if (b.Eleve != "") d.Eleve = b.Eleve;

            int ajoutees = 0;
            List<Dictionary<string, object>> recues = L(p.ContainsKey("taches") ? p["taches"] : null).Select(o => D(o)).ToList();
            // Paquet reçu en retard : tout le programme glisse d'autant de jours, pour garder l'écart entre
            // les séances (rattrapage, puis révisions à J+2 et J+6). Tout ramener à aujourd'hui les empilait.
            DateTime premier = recues.Select(t => Temps.Jour(S(t, "pour"))).Where(j => j != DateTime.MaxValue.Date).DefaultIfEmpty(m.Date).Min();
            int retard = Math.Max(0, (m.Date - premier).Days);
            foreach (Dictionary<string, object> t in recues)
            {
                string cle = b.Evaluation + "/" + S(t, "id");
                if (d.Taches.Any(x => x.Cle == cle)) continue;
                DateTime jour = Temps.Jour(S(t, "pour"));
                string pour = jour == DateTime.MaxValue.Date ? Temps.Cle(m) : Temps.Cle(jour.AddDays(retard));
                d.Taches.Add(new Tache
                {
                    Titre = S(t, "titre"), Pour = pour, Minutes = Math.Max(5, I(t, "minutes")), Cle = cle, Origine = S(t, "type"),
                    Notion = S(t, "notion"), Explication = S(t, "explication"), Exercice = S(t, "exercice")
                });
                ajoutees++;
            }
            return ajoutees;
        }
    }

    /// <summary>Le coach : des conseils courts, chacun avec la raison qui le justifie.</summary>
    public static class Coach
    {
        /// <summary>Minutes de travail notées chaque jour sur les 7 jours qui précèdent une date.</summary>
        static int TravailAvant(Donnees d, DateTime jour)
        {
            int total = 0;
            for (int i = 1; i <= 7; i++) { int v; if (d.Etude.TryGetValue(Temps.Cle(jour.AddDays(-i)), out v)) total += v; }
            return total;
        }

        public static List<Conseil> Conseils(Donnees d, DateTime m, Func<string, bool> distrait)
        {
            List<Conseil> l = new List<Conseil>();
            Bilan dernier = d.Bilans.OrderBy(b => b.Date).LastOrDefault();

            // 1. Le rattrapage avance-t-il ?
            List<Tache> rattrapages = d.Taches.Where(t => t.Origine == "rattrapage").ToList();
            List<Tache> enRetard = rattrapages.Where(t => !t.Finie && t.Date < m.Date).ToList();
            if (enRetard.Count > 0)
                l.Add(new Conseil { Type = "retard", Texte = "Fais d'abord « " + enRetard[0].Titre + " ». Le reste de ton programme en dépend.", Pourquoi = enRetard.Count + " rattrapage(s) en retard." });
            else if (rattrapages.Count > 0 && rattrapages.All(t => t.Finie))
                l.Add(new Conseil { Type = "bravo", Texte = "Tous tes rattrapages sont faits. Demande à ton professeur un petit contrôle pour le prouver.", Pourquoi = rattrapages.Count + " rattrapage(s) terminés." });

            // 2. Ce que disent les réponses du dernier contrôle.
            if (dernier != null) l.AddRange(dernier.Conseils.Take(3));

            // 3. Tes habitudes sur ce PC, sur les 7 derniers jours.
            int distraitMin = 0, etudeMin = TravailAvant(d, m.Date.AddDays(1));
            for (int i = 0; i < 7; i++)
            {
                Dictionary<string, int> j;
                if (d.Temps.TryGetValue(Temps.Cle(m.Date.AddDays(-i)), out j)) distraitMin += j.Where(x => distrait(x.Key)).Sum(x => x.Value) / 60;
            }
            if (distraitMin > 0 && distraitMin > 2 * Math.Max(etudeMin, 1))
                l.Add(new Conseil { Type = "habitude", Texte = "Cette semaine, les réseaux et les jeux ont pris " + Temps.Duree(distraitMin) + ", contre " + Temps.Duree(etudeMin) + " de travail. Une séance de 25 minutes par jour suffit pour inverser la tendance.", Pourquoi = "Mesuré par Dabord sur ce PC, sur 7 jours." });

            // 4. Le lien entre ton travail et tes notes : seulement avec assez de contrôles, et présenté comme une tendance.
            List<Bilan> notes = d.Bilans.Where(b => b.Sur > 0 && Temps.Jour(b.Date) != DateTime.MaxValue.Date).OrderBy(b => b.Date).ToList();
            if (notes.Count >= 3)
            {
                var points = notes.Select(b => new { travail = TravailAvant(d, Temps.Jour(b.Date)), note = 20.0 * b.Note / b.Sur }).ToList();
                double mediane = points.Select(x => x.travail).OrderBy(x => x).ElementAt(points.Count / 2);
                var plus = points.Where(x => x.travail >= mediane && x.travail > 0).ToList();
                var moins = points.Where(x => x.travail < mediane).ToList();
                if (plus.Count > 0 && moins.Count > 0)
                {
                    double a = plus.Average(x => x.note), b = moins.Average(x => x.note);
                    if (a - b >= 1)
                        l.Add(new Conseil { Type = "tendance", Texte = "Quand tu travailles au moins " + Temps.Duree((int)mediane) + " la semaine d'avant, ta note moyenne est de " + a.ToString("0.#", Temps.Fr) + "/20, contre " + b.ToString("0.#", Temps.Fr) + "/20 sinon.", Pourquoi = "Tendance sur " + notes.Count + " contrôles. Ce n'est pas une preuve : d'autres choses ont pu jouer." });
                }
            }
            if (l.Count == 0)
                l.Add(new Conseil { Type = "depart", Texte = "Importe les résultats de ton prochain contrôle pour recevoir des conseils faits pour toi.", Pourquoi = "Pas encore de contrôle reçu." });
            return l;
        }
    }
}
