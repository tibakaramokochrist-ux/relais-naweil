using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Dabord
{
    static class Tests
    {
        static int ratés, faits;
        static void Verifier(bool ok, string quoi) { faits++; if (!ok) { ratés++; if (ratés < 30) Console.WriteLine("ECHEC " + quoi); } }

        static void Programmes()
        {
            Random a = new Random(7);
            for (int n = 0; n < 20000; n++)
            {
                DateTime m = new DateTime(2026, 12, 14).AddDays(a.Next(30)).AddMinutes(a.Next(1440));
                Donnees d = new Donnees();
                for (int i = a.Next(12); i > 0; i--) { int h = 420 + a.Next(40) * 15; d.Cours.Add(new Cours { Nom = "C" + a.Next(6), Jour = 1 + a.Next(7), Debut = h, Fin = h + 60 + a.Next(3) * 30 }); }
                for (int i = a.Next(8); i > 0; i--) d.Taches.Add(new Tache { Titre = "T" + i, Pour = Temps.Cle(m.AddDays(a.Next(-3, 12))), Minutes = 10 + a.Next(300), Faites = a.Next(60), Finie = a.Next(5) == 0, Origine = new[] { "", "rattrapage", "revision" }[a.Next(3)] });
                for (int i = a.Next(4); i > 0; i--) d.Interets.Add(new Interet { Nom = "P" + i, MinutesParSemaine = 30 * a.Next(1, 12) });
                Programme p = Programme.Faire(d, m);
                string c = " cas " + n;
                foreach (Creneau x in p.Creneaux.Where(x => x.Type != Creneau.Classe))
                {
                    Verifier(x.Debut >= d.Reglages.DebutJour && x.Fin <= d.Reglages.FinJour && x.Fin > x.Debut, "dans la journée" + c);
                    Verifier(x.Jour > m.Date || x.Debut >= m.Hour * 60 + m.Minute, "pas dans le passé" + c);
                    Verifier(!p.Creneaux.Any(y => y != x && y.Jour == x.Jour && y.Debut < x.Fin && x.Debut < y.Fin), "chevauchement" + c);
                    if (x.TacheId != "")
                    {
                        Tache t = d.Taches.First(z => z.Id == x.TacheId);
                        Verifier(!t.Finie && (x.Jour <= t.Date || t.Date < m.Date && x.Jour == m.Date), "avant la date limite" + c);
                        if (t.Origine != "") Verifier(x.Jour == (t.Date < m.Date ? m.Date : t.Date), "rattrapage ou révision à son jour, pas avant" + c);
                    }
                }
                foreach (Tache t in d.Taches.Where(t => !t.Finie))
                {
                    int prevu = p.Creneaux.Where(x => x.TacheId == t.Id).Sum(x => x.Fin - x.Debut);
                    Verifier(prevu <= t.Reste, "trop de temps" + c);
                    if (t.Date < m.Date.AddDays(7)) Verifier(prevu == t.Reste || p.Alertes.Any(z => z.Contains(t.Titre)), "manque signalé" + c);
                }
                foreach (Interet i in d.Interets) Verifier(p.Creneaux.Where(x => x.Nom == i.Nom).Sum(x => x.Fin - x.Debut) <= i.MinutesParSemaine, "passion" + c);
            }
        }

        static void Blocage()
        {
            Donnees d = new Donnees { Regles = Regle.ParDefaut() };
            DateTime m = new DateTime(2026, 12, 14, 16, 0, 0);
            List<Creneau> vide = new List<Creneau>();
            Func<string, string, string, bool, string> nom = (p, s, t, n) => { Regle r = d.Trouver(p, s, t, n); return r == null ? "" : r.Nom; };
            Verifier(nom("chrome", "youtube.com", "", true) == "YouTube", "youtube");
            Verifier(nom("chrome", "m.youtube.com", "", true) == "YouTube", "sous-domaine");
            Verifier(nom("chrome", "music.youtube.com", "", true) == "", "musique libre");
            Verifier(nom("chrome", "fedex.com", "", true) == "", "x.com ne bloque pas fedex.com");
            Verifier(nom("chrome", "wikipedia.org", "TikTok - Wikipédia", true) == "", "l'adresse prime sur le titre");
            Verifier(nom("msedge", "", "Instagram", true) == "Instagram", "titre de secours");
            Verifier(nom("robloxplayerbeta", "", "Roblox", false) == "Roblox", "jeu");
            Verifier(nom("winword", "", "Exposé sur TikTok", false) == "", "Word libre");
            Regle tik = d.Regles[0];
            Verifier(d.Bloque(tik, m, DateTime.MinValue, vide) == null, "sans tâche, libre");
            Tache t1 = new Tache { Titre = "demain", Pour = "2026-12-15" };
            d.Taches.Add(t1);
            Verifier(d.Bloque(tik, m, DateTime.MinValue, vide) == null, "tâche de demain, libre");
            List<Creneau> prevu = new List<Creneau> { new Creneau { Jour = m.Date, Debut = 950, Fin = 1000, TacheId = t1.Id } };
            Verifier(d.Bloque(tik, m, DateTime.MinValue, prevu) == null, "rien pour aujourd'hui, libre même pendant un créneau");
            Tache t2 = new Tache { Titre = "retard", Pour = "2026-12-10" };
            d.Taches.Add(t2);
            Verifier(d.Bloque(tik, m, DateTime.MinValue, vide) == t2, "retard");
            Verifier(d.Bloque(tik, m, DateTime.MinValue, prevu) == t1, "créneau d'étude en cours : sa tâche d'abord");
            Verifier(d.Bloque(tik, m, m.AddMinutes(5), vide) == null, "pause");
            t2.Finie = true;
            Verifier(d.Bloque(tik, m, DateTime.MinValue, vide) == null, "finie, libre");
            for (int i = 0; i < 3; i++) d.PrendrePause(m);
            Verifier(d.PausesRestantes(m) == 0 && d.PausesRestantes(m.AddDays(1)) == 3, "pauses");
            Verifier(Adresse.Domaine("https://www.TikTok.com/@moi?x=1") == "tiktok.com" && Adresse.Domaine("recette de riz") == "" && Adresse.Domaine("chrome://settings") == "" && Adresse.Domaine("localhost:80") == "", "domaine");
            Verifier(Temps.LireHeure("8h30") == 510 && Temps.LireHeure("08:00") == 480 && Temps.LireHeure("25h") == -1 && Temps.LireHeure("bob") == -1, "heure");
        }

        static string PaquetEssai(string eleve, string evaluation, string date, int note, string pour)
        {
            return "{\"format\":\"relais-paquet/1\",\"eleve\":\"" + eleve + "\",\"classe\":\"6e B\",\"evaluation\":{\"id\":\"" + evaluation + "\",\"titre\":\"Fractions\",\"date\":\"" + date + "\"},"
                + "\"note\":" + note + ",\"sur\":20,\"a_verifier\":[3],\"notions\":[{\"id\":\"N5\",\"nom\":\"Fractions egales\",\"classe\":\"CM2\",\"probabilite\":0.12,\"etat\":\"non acquise\"}],"
                + "\"cause\":{\"notion\":\"N5\",\"nom\":\"Fractions egales\",\"classe\":\"CM2\",\"certitude\":0.8,\"certaine\":true,\"explique\":[\"Simplifier\"]},"
                + "\"conseils\":[{\"type\":\"cause\",\"texte\":\"Commence par les fractions egales.\",\"pourquoi\":\"test\"}],"
                + "\"taches\":[{\"id\":\"N5-rattrapage\",\"titre\":\"Rattrapage : fractions egales\",\"notion\":\"N5\",\"pour\":\"" + pour + "\",\"minutes\":25,\"explication\":\"x\",\"exercice\":\"y\",\"type\":\"rattrapage\"},"
                + "{\"id\":\"N5-revision-2\",\"titre\":\"Revoir : fractions egales\",\"notion\":\"N5\",\"pour\":\"" + pour + "\",\"minutes\":10,\"explication\":\"x\",\"exercice\":\"y\",\"type\":\"revision\"}]}";
        }

        // Idées I17 à I21 : ce qui rend Dabord attirant pour l'élève (Motivation.cs).
        static void Motivations()
        {
            DateTime m = new DateTime(2026, 12, 17, 18, 0, 0);
            Donnees d = new Donnees();
            Verifier(Motivation.Recompense(d, m).StartsWith("Tout est fait"), "récompense : rien à faire, libre");
            Tache a = new Tache { Titre = "A", Pour = Temps.Cle(m), Origine = "rattrapage" }, b = new Tache { Titre = "B", Pour = Temps.Cle(m) };
            d.Taches.Add(a); d.Taches.Add(b);
            Verifier(Motivation.Recompense(d, m).Contains("Encore 2 tâches") && Motivation.Recompense(d, m).Contains("soirée"), "récompense : 2 tâches, le soir");
            Verifier(Motivation.Recompense(d, m.Date.AddHours(9)).Contains("journée"), "récompense : le matin");
            a.Finie = true;
            Verifier(Motivation.Bravo(d, a, m)[0] == "Une marche de plus." && Motivation.Bravo(d, a, m)[1].Contains("Encore 1 tâche"), "bravo : rattrapage, il en reste 1");
            b.Finie = true;
            Verifier(Motivation.Bravo(d, b, m)[1].Contains("débloqués"), "bravo : tout est fait");
            d.Reglages.Blocage = false;
            Verifier(!Motivation.Recompense(d, m).Contains("débloqués") && !Motivation.Bravo(d, b, m)[1].Contains("débloqués"), "sans blocage, pas de promesse de déblocage");

            // Avant / après entre deux contrôles.
            Donnees e = new Donnees();
            Verifier(Motivation.Avancees(e).Count == 0, "avancées : aucun contrôle");
            Func<string, string, string, EtatNotion> n = (id, nom, etat) => new EtatNotion { Id = id, Nom = nom, Etat = etat };
            e.Bilans.Add(new Bilan { Evaluation = "ev1", Date = "2026-12-01", Notions = { n("N1", "Lire", "acquise"), n("N5", "Égales", "non acquise"), n("N6", "Simplifier", "non acquise"), n("N4", "Comparer", "incertaine") } });
            Verifier(Motivation.Avancees(e).Count == 0, "avancées : un seul contrôle");
            e.Bilans.Add(new Bilan { Evaluation = "ev2", Date = "2026-12-15", Notions = { n("N1", "Lire", "acquise"), n("N5", "Égales", "acquise"), n("N6", "Simplifier", "incertaine"), n("N4", "Comparer", "non acquise"), n("N9", "Additionner", "acquise") } });
            List<Avancee> l = Motivation.Avancees(e);
            Verifier(l.Count == 3 && l[0].Id == "N5" && l[0].Pas == 2 && l[0].Avant == "À travailler" && l[0].Apres == "Acquis", "avancées : la plus grande montée d'abord");
            Verifier(l.Any(x => x.Id == "N6" && x.Pas == 1) && l.Last().Id == "N4" && l.Last().Pas == -1, "avancées : le recul est montré, en dernier");
            Verifier(!l.Any(x => x.Id == "N1" || x.Id == "N9"), "avancées : ni l'inchangé ni le nouveau");
            Donnees deux = new Donnees();
            deux.Bilans.Add(new Bilan { Evaluation = "fractions", Date = "2026-12-15", Notions = { n("N3", "Comparer avec le même dénominateur", "non acquise") } });
            deux.Bilans.Add(new Bilan { Evaluation = "analyse-tle", Date = "2026-12-16", Notions = { n("N3", "Nombre dérivé et tangente", "acquise") } });
            Verifier(Motivation.Avancees(deux).Count == 0, "avancées : même numéro, sujets différents, pas comparées");
            // L'ordre d'arrivée ne compte pas : c'est la date du contrôle.
            e.Bilans.Reverse();
            Verifier(Motivation.Avancees(e).First().Id == "N5", "avancées : triées par date du contrôle");

            // I18 : la flamme qui pardonne.
            Func<int[], Donnees> jours = t => { Donnees x = new Donnees(); foreach (int i in t) x.Etude[Temps.Cle(m.Date.AddDays(-i))] = 30; return x; };
            Verifier(Flamme.Jours(new Donnees(), m) == 0 && Flamme.Phrase(new Donnees(), m).StartsWith("Allume"), "flamme : éteinte au départ");
            Donnees f = jours(new[] { 1, 2, 3, 4, 5 });
            Verifier(Flamme.Jours(f, m) == 5 && Flamme.Phrase(f, m).Contains("passe à 6"), "flamme : aujourd'hui pas encore travaillé n'éteint rien");
            f.Etude[Temps.Cle(m)] = 9;
            Verifier(Flamme.Jours(f, m) == 5, "flamme : moins de 10 minutes ne compte pas");
            f.Etude[Temps.Cle(m)] = 12;
            Verifier(Flamme.Jours(f, m) == 6, "flamme : 10 minutes comptent");
            Donnees g = new Donnees(); g.Taches.Add(new Tache { Finie = true, FinieLe = Temps.Cle(m) });
            Verifier(Flamme.Jours(g, m) == 1, "flamme : une tâche finie compte");
            Donnees h = jours(new[] { 0, 1, 3, 4, 5 });
            Verifier(Flamme.Jours(h, m) == 5 && Flamme.GraceUtilisee(h, m) && Flamme.Semaine(h, m)[4].Etat == "grace", "flamme : un jour manqué est pardonné");
            Verifier(Flamme.Jours(jours(new[] { 0, 1, 3, 5, 6 }), m) == 3, "flamme : deux jours manqués en moins de 7 jours l'éteignent");
            Verifier(Flamme.Jours(jours(new[] { 0, 1, 4, 5 }), m) == 2, "flamme : deux jours manqués de suite l'éteignent");
            Verifier(Flamme.Jours(jours(new[] { 0, 1, 2, 3, 4, 5, 6, 8, 9 }), m) == 9, "flamme : une grâce par semaine, pas plus");
            Verifier(Flamme.Record(jours(new[] { 0, 1, 10, 11, 12, 13, 14, 15, 16 }), m) == 7, "flamme : record");
            List<JourFlamme> sem = Flamme.Semaine(jours(new[] { 1, 2 }), m);
            Verifier(sem.Count == 7 && sem[6].Jour == m.Date && sem[6].Etat == "aujourdhui" && sem[5].Etat == "travail" && sem[0].Etat == "rien", "flamme : les 7 jours");
            Random r = new Random(11);
            for (int k = 0; k < 3000; k++)
            {
                Donnees x = jours(Enumerable.Range(0, 40).Where(i => r.Next(10) < 7).ToArray());
                int nf = Flamme.Jours(x, m);
                List<JourFlamme> l7 = Flamme.Semaine(x, m);
                int travailles = Enumerable.Range(0, 41).Count(i => Flamme.Travaille(x, m.Date.AddDays(-i)));
                Verifier(nf <= travailles && l7.Count(j => j.Etat == "grace") <= 1 && Flamme.Record(x, m) >= nf, "flamme : au hasard " + k);
                Verifier(nf == 0 || Flamme.Travaille(x, m.Date) || Flamme.Travaille(x, m.Date.AddDays(-1)) || l7[5].Etat == "grace", "flamme : vivante seulement si hier ou aujourd'hui compte, ou hier pardonné " + k);
            }

            // I19 : le chemin des notions.
            Func<string, string, string, string[], EtatNotion> no = (id, classe, etat, pre) => new EtatNotion { Id = id, Nom = "Notion " + id, Classe = classe, Etat = etat, Prerequis = pre.ToList() };
            Bilan bc = new Bilan { Cause = "N5", Notions = { no("N1", "CE2", "acquise", new string[0]), no("N2", "CM1", "acquise", new[] { "N1" }), no("N4", "CM2", "incertaine", new[] { "N2" }),
                no("N5", "CM2", "non acquise", new[] { "N2", "N4" }), no("N6", "6e", "non acquise", new[] { "N5", "N99" }), no("N3", "CM1", "acquise", new[] { "N2" }) } };
            List<Etape> ch = Chemin.Etapes(bc, null);
            Verifier(Chemin.Colonnes(ch) == 4 && ch.First(x => x.Id == "N1").Colonne == 0 && ch.First(x => x.Id == "N6").Colonne == 3, "chemin : une colonne par classe, dans l'ordre CE2, CM1, CM2, 6e");
            Verifier(ch.First(x => x.Id == "N3").Rang == 1 && ch.First(x => x.Id == "N5").Rang == 1, "chemin : les notions d'une même classe empilées");
            Verifier(ch.Count(x => x.Ici) == 1 && ch.First(x => x.Ici).Id == "N5" && ch.First(x => x.Id == "N5").Cause, "chemin : « tu es ici » sur la vraie cause");
            Verifier(ch.First(x => x.Id == "N6").Prerequis.SequenceEqual(new[] { "N5" }), "chemin : un prérequis absent du contrôle est ignoré");
            bc.Notions.First(x => x.Id == "N5").Etat = "acquise";
            ch = Chemin.Etapes(bc, null);
            Verifier(ch.First(x => x.Ici).Id == "N4", "chemin : cause acquise, la prochaine marche dont les prérequis sont acquis");
            foreach (EtatNotion x in bc.Notions) x.Etat = "acquise";
            Verifier(!Chemin.Etapes(bc, null).Any(x => x.Ici), "chemin : tout est allumé");
            foreach (EtatNotion x in bc.Notions) x.Prerequis.Clear();
            Dictionary<string, List<string>> sec = new Dictionary<string, List<string>> { { "N2", new List<string> { "N1" } } };
            Verifier(Chemin.Etapes(bc, sec).First(x => x.Id == "N2").Prerequis.SequenceEqual(new[] { "N1" }) && Chemin.Etapes(bc, null).All(x => x.Prerequis.Count == 0), "chemin : prérequis de secours pour un ancien paquet");
            Verifier(Chemin.Titre(Chemin.Etapes(bc, null)) == "Ton chemin, du CE2 à la 6e", "chemin : titre du primaire au collège");
            Bilan bl = new Bilan { Notions = { no("A", "2de", "acquise", new string[0]), no("B", "1re", "acquise", new[] { "A" }), no("C", "Tle", "non acquise", new[] { "B" }) } };
            Verifier(Chemin.Titre(Chemin.Etapes(bl, null)) == "Ton chemin, de la 2de à la Tle" && Chemin.Du("CM1") == "du CM1" && Chemin.Au("CM2") == "au CM2", "chemin : titre au lycée");
            Verifier(Chemin.Niveau("6e") > Chemin.Niveau("CM2") && Chemin.Niveau("CM2") > Chemin.Niveau("CE2") && Chemin.Niveau("inconnu") > Chemin.Niveau("3e"), "chemin : ordre des classes");
            Donnees dp = new Donnees();
            Verifier(Paquet.Importer(dp, PaquetEssai("8", "ev", "2026-12-15", 10, "2026-12-15").Replace("\"etat\":\"non acquise\"}", "\"etat\":\"non acquise\",\"prerequis\":[\"N3\",\"N4\"]}"), m) >= 0
                && dp.Bilans[0].Notions[0].Prerequis.SequenceEqual(new[] { "N3", "N4" }), "chemin : prérequis lus dans le paquet");

            // I20 : les badges de relayeur.
            Donnees rl = new Donnees();
            Verifier(Relayeur.Peut(rl).Count == 0 && !Relayeur.Noter(rl, "N1", m) && Relayeur.Niveau(rl) == 0, "relayeur : rien sans contrôle");
            rl.Bilans.Add(new Bilan { Date = "2026-12-15", Notions = { no("N1", "CE2", "acquise", new string[0]), no("N8", "CM2", "acquise", new string[0]), no("N5", "CM2", "non acquise", new string[0]) } });
            Verifier(Relayeur.Peut(rl).Select(x => x.Id).SequenceEqual(new[] { "N8", "N1" }), "relayeur : notions acquises, les plus avancées d'abord");
            Verifier(!Relayeur.Noter(rl, "N5", m), "relayeur : pas d'aide sur une notion non acquise");
            Verifier(Relayeur.Noter(rl, "N8", m) && !Relayeur.Noter(rl, "N8", m) && Relayeur.Niveau(rl) == 1, "relayeur : une aide par notion et par jour, premier badge");
            Verifier(Relayeur.Noter(rl, "N1", m) && Relayeur.Noter(rl, "N8", m.AddDays(1)) && Relayeur.Niveau(rl) == 2 && Relayeur.Suivant(rl).Contains("Encore 3 aides"), "relayeur : deuxième badge à 3 aides");
            for (int i = 2; i < 20; i++) Relayeur.Noter(rl, "N1", m.AddDays(i));
            Verifier(Relayeur.Niveau(rl) == 4 && Relayeur.Suivant(rl) == "", "relayeur : tous les badges");
            Verifier(rl.Aides.All(a2 => a2.Nom != "" && a2.Le != ""), "relayeur : aide datée, sans nom de camarade");

            // I21 : le message dans la langue de l'élève.
            Donnees lg = new Donnees();
            string son = Convert.ToBase64String(new byte[200]);
            string avecLangue = PaquetEssai("9", "ev", "2026-12-15", 10, "2026-12-15").Replace("\"format\":", "\"langue_eleve\":{\"langue\":\"Dioula\",\"statut\":\"BROUILLON écrit par une IA, NON RELU\",\"titre\":\"I ka gɛlɛya\",\"plan\":\"p\",\"audio\":\"" + son + "\",\"voix_par\":\"Awa\"},\"format\":");
            Verifier(Paquet.Importer(lg, avecLangue, m) >= 0 && lg.Bilans[0].Langue == "Dioula" && lg.Bilans[0].LangueTitre == "I ka gɛlɛya" && lg.Bilans[0].LangueAudio == son && lg.Bilans[0].LangueVoixPar == "Awa", "langue : message et voix lus");
            Verifier(!Motivation.LangueRelue(lg.Bilans[0]), "langue : un brouillon n'est jamais montré comme relu");
            lg.Bilans[0].LangueStatut = "Relu par M. Koné, 18/12/2026";
            Verifier(Motivation.LangueRelue(lg.Bilans[0]), "langue : relu");
            Donnees lg2 = new Donnees();
            Paquet.Importer(lg2, avecLangue.Replace(son, "pas du base64 !"), m);
            Verifier(lg2.Bilans[0].LangueAudio == "" && lg2.Bilans[0].LangueTitre != "", "langue : son illisible ignoré, texte gardé");
            Donnees lg3 = new Donnees();
            Paquet.Importer(lg3, PaquetEssai("9", "ev", "2026-12-15", 10, "2026-12-15"), m);
            Verifier(lg3.Bilans[0].LangueTitre == "" && !Motivation.LangueRelue(lg3.Bilans[0]), "langue : paquet sans langue");

            // Formules en LaTeX : le même jeu d'essai que le correcteur (correcteur/essais/formules-corpus.json).
            string corpusF = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\correcteur\essais\formules-corpus.json");
            Verifier(System.IO.File.Exists(corpusF), "formules : jeu d'essai commun trouvé");
            if (System.IO.File.Exists(corpusF))
            {
                var corpus = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(System.IO.File.ReadAllText(corpusF, System.Text.Encoding.UTF8));
                foreach (object o in (object[])corpus["valides"])
                {
                    var v = (Dictionary<string, object>)o;
                    string tx = (string)v["texte"];
                    Verifier(Formules.Erreur(tx) == null && Formules.Structure(tx) == (string)v["structure"], "formules : structure de « " + tx + " »");
                    Verifier(Formules.Lineaire(tx) == (string)v["lineaire"], "formules : texte simple de « " + tx + " » (" + Formules.Lineaire(tx) + ")");
                }
                foreach (object o in (object[])corpus["refuses"])
                {
                    var rf = (Dictionary<string, object>)o;
                    string ef = Formules.Erreur((string)rf["texte"]);
                    Verifier(ef != null && ef.Contains((string)rf["erreur"]), "formules : refus de « " + rf["texte"] + " » (" + ef + ")");
                    Verifier(Formules.Lineaire((string)rf["texte"]) == (string)rf["texte"], "formules : un texte mal écrit reste tel quel, sans planter");
                }
            }

            // I18 : les signaux de décrochage.
            Verifier(Decrochage.Signaux(new Donnees(), m) == null, "décrochage : rien sans historique");
            Donnees dd = jours(Enumerable.Range(7, 10).ToArray()); // 10 jours de suite, finis il y a une semaine
            Decrochage.Alerte al = Decrochage.Signaux(dd, m);
            Verifier(al != null && al.Forte && al.Raisons.Count == 2, "décrochage : flamme éteinte et travail effondré");
            Donnees un = jours(new[] { 2, 3, 4 });
            al = Decrochage.Signaux(un, m);
            Verifier(al != null && !al.Forte, "décrochage : un seul signal ne suffit pas");
            dd.Taches.Add(new Tache { Origine = "rattrapage", Pour = Temps.Cle(m.AddDays(-3)) });
            dd.Taches.Add(new Tache { Origine = "revision", Pour = Temps.Cle(m.AddDays(-2)) });
            Verifier(Decrochage.Signaux(dd, m).Raisons.Count == 3, "décrochage : rattrapage en retard");
            Verifier(Decrochage.Signaux(jours(Enumerable.Range(0, 20).ToArray()), m) == null, "décrochage : élève régulier, aucun signal");
        }

        static void Apprentissage()
        {
            DateTime m = new DateTime(2026, 12, 15, 16, 0, 0);
            Donnees d = new Donnees { Regles = Regle.ParDefaut() };
            Verifier(Paquet.Importer(d, PaquetEssai("007", "ev1", "2026-12-15", 12, "2026-12-15"), m) == 2, "import : 2 tâches");
            Verifier(d.Bilans.Count == 1 && d.Bilans[0].Note == 12 && d.Bilans[0].Cause == "N5" && d.Bilans[0].CauseCertaine && d.Bilans[0].AVerifier.SequenceEqual(new[] { 3 }), "import : bilan lu");
            Verifier(d.Eleve == "007" && d.Taches.All(t => t.Cle.StartsWith("ev1/") && t.Notion == "N5"), "import : tâches marquées");
            Verifier(Paquet.Importer(d, PaquetEssai("007", "ev1", "2026-12-15", 12, "2026-12-15"), m) == 0 && d.Taches.Count == 2 && d.Bilans.Count == 1, "réimport sans doublon");
            Verifier(Paquet.Importer(d, "{pas du json", m) == -1 && Paquet.Importer(d, "{\"format\":\"autre\",\"eleve\":\"1\"}", m) == -1 && Paquet.Importer(d, "[1,2]", m) == -1, "paquet refusé");
            // Un rattrapage dû aujourd'hui bloque les distractions, comme une tâche écrite à la main.
            Programme p = Programme.Faire(d, m);
            Verifier(d.Bloque(d.Trouver("chrome", "tiktok.com", "", true), m, DateTime.MinValue, p.Creneaux) != null, "rattrapage bloque TikTok");
            Verifier(p.Creneaux.Count(c => c.TacheId != "") >= 2, "rattrapage placé dans le programme");
            // Un paquet reçu en retard : la date passée devient aujourd'hui.
            Donnees r = new Donnees();
            Paquet.Importer(r, PaquetEssai("008", "ev1", "2026-12-01", 9, "2026-12-03"), m);
            Verifier(r.Taches.All(t => t.Pour == "2026-12-15"), "date passée ramenée à aujourd'hui");
            // Le bug vu en essai : un vrai paquet de la démo reçu en retard empilait tout le matin même.
            DirectoryInfo dr = new DirectoryInfo(Environment.CurrentDirectory);
            while (dr != null && !File.Exists(Path.Combine(dr.FullName, @"correcteur\resultats\demo-6eB\paquets\004.relais.json"))) dr = dr.Parent;
            if (dr != null)
            {
                Donnees v = new Donnees();
                DateTime tard = new DateTime(2026, 12, 17, 8, 30, 0);
                Paquet.Importer(v, File.ReadAllText(Path.Combine(dr.FullName, @"correcteur\resultats\demo-6eB\paquets\004.relais.json")), tard);
                Programme pv = Programme.Faire(v, tard);
                List<Creneau> seances = pv.Creneaux.Where(x => x.TacheId != "").ToList();
                Verifier(seances.Select(x => x.Jour).Distinct().Count() >= 4, "paquet en retard : séances étalées sur la semaine");
                Verifier(seances.Count(x => x.Jour == tard.Date) <= 2, "paquet en retard : pas tout le même jour");
                Verifier(v.Taches.Select(x => x.Pour).Min() == "2026-12-17", "paquet en retard : le programme glisse, il commence aujourd'hui");
            }
            // Le coach : pas de tendance avec moins de 3 contrôles.
            Func<string, bool> distrait = x => x == "TikTok";
            Verifier(!Coach.Conseils(d, m, distrait).Any(c => c.Type == "tendance"), "pas de tendance trop tôt");
            Verifier(Coach.Conseils(new Donnees(), m, distrait).Count == 1, "coach sans contrôle");
            // Trois contrôles : beaucoup de travail avant les deux bons, peu avant le mauvais.
            Donnees t3 = new Donnees();
            string[] dates = { "2026-11-10", "2026-11-24", "2026-12-08" };
            int[] notes = { 16, 8, 17 }, travail = { 60, 5, 70 };
            for (int i = 0; i < 3; i++)
            {
                Paquet.Importer(t3, PaquetEssai("009", "ev" + i, dates[i], notes[i], dates[i]), m);
                for (int j = 1; j <= 7; j++) t3.Etude[Temps.Cle(Temps.Jour(dates[i]).AddDays(-j))] = travail[i];
            }
            Verifier(Coach.Conseils(t3, m, distrait).Any(c => c.Type == "tendance" && c.Pourquoi.Contains("3 contrôles")), "tendance travail/notes");
            // Trop de réseaux : le coach le dit, chiffres à l'appui.
            Donnees e = new Donnees();
            e.Temps[Temps.Cle(m)] = new Dictionary<string, int> { { "TikTok", 3 * 3600 } };
            Verifier(Coach.Conseils(e, m, distrait).Any(c => c.Type == "habitude"), "habitude repérée");
            // Retard de rattrapage
            Donnees g = new Donnees();
            Paquet.Importer(g, PaquetEssai("010", "ev1", "2026-12-10", 9, "2026-12-16"), m);
            Verifier(Coach.Conseils(g, m.AddDays(3), distrait)[0].Type == "retard", "retard signalé en premier");
        }

        /// <summary>La page « Classe » : le bilan d'une classe lu dans les fichiers du correcteur.</summary>
        static void Classe()
        {
            // La classe de démonstration du dépôt (12 élèves inventés), comparée à un calcul fait à part en Python.
            DirectoryInfo r = new DirectoryInfo(Environment.CurrentDirectory);
            while (r != null && !File.Exists(Path.Combine(r.FullName, @"correcteur\scanner.py"))) r = r.Parent;
            Verifier(r != null, "dossier du projet trouvé");
            if (r != null)
            {
                string c = Path.Combine(r.FullName, "correcteur");
                BilanClasse b = BilanClasse.Lire(Path.Combine(c, @"resultats\demo-6eB"), Path.Combine(c, "evaluations"));
                Verifier(b != null && b.Eleves.Count == 12 && b.AvecPaquets, "démo : 12 élèves avec paquets");
                Verifier(Math.Abs(b.Moyenne - 13.25) < 1e-9, "démo : moyenne 13,25");
                Verifier(b.Tranches.SequenceEqual(new[] { 0, 2, 2, 6, 2 }), "démo : tranches de notes");
                Verifier(b.Titre == "Fractions - 6e" && b.Classe == "6e B" && b.AFaireVerifier == 0, "démo : titre, classe");
                Verifier(b.Causes.Sum(x => x.Nombre) == 9 && b.Causes[0].Nombre == 2 && b.Causes.Count == 7, "démo : vraies causes");
                Verifier(b.Notions.Count == 10 && b.Notions[0].Nombre == 11 && b.Notions[4].Nombre == 5 && b.Notions[9].Nombre == 3, "démo : notions acquises");
                Verifier(b.Erreurs.Count == 8 && b.Erreurs[0].Nombre == 8 && b.Erreurs.Last().Nombre == 2 && b.Erreurs.All(x => x.Nom != x.Detail), "démo : idées fausses nommées");
                Verifier(b.SecondesParCopie > 0 && b.Eleves.All(x => x.Octets > 0 && x.Octets < 20000), "démo : durée et taille des paquets");
            }

            // Une classe sans paquets ni sujet : les notions viennent des bonnes réponses, rien ne plante.
            string d = Path.Combine(Path.GetTempPath(), "dabord-essai-classe");
            Directory.CreateDirectory(d);
            File.WriteAllText(Path.Combine(d, "resultats.json"), "{\"evaluation\":\"inconnue\",\"durees_validation_s\":{},\"eleves\":[" +
                "{\"numero\":\"002\",\"note\":5,\"sur\":10,\"a_verifier\":[3],\"erreurs\":{\"M1\":2},\"details\":[{\"notion\":\"N1\",\"juste\":true},{\"notion\":\"N1\",\"juste\":false}]}," +
                "{\"numero\":\"001\",\"note\":20,\"sur\":20,\"a_verifier\":[],\"erreurs\":{},\"details\":[{\"notion\":\"N1\",\"juste\":true}]}]}");
            BilanClasse e = BilanClasse.Lire(d, Path.Combine(d, "rien"));
            Verifier(e != null && e.Eleves[0].Numero == "001" && e.Moyenne == 15 && e.AFaireVerifier == 1 && !e.AvecPaquets, "sans paquets : élèves et moyenne");
            Verifier(e.Notions.Count == 1 && Math.Abs(e.Notions[0].Part - 2.0 / 3) < 1e-9 && e.Causes.Count == 0 && e.Erreurs[0].Nombre == 1 && e.Erreurs[0].Nom == "M1", "sans paquets : notions d'après les réponses");
            Verifier(e.Tranches[2] == 1 && e.Tranches[4] == 1 && e.SecondesParCopie == 0 && e.Titre == "inconnue", "sans paquets : tranches");
            Verifier(BilanClasse.Lire(Path.Combine(d, "absent"), null) == null, "dossier sans résultats");
            File.WriteAllText(Path.Combine(d, "resultats.json"), "{pas du json");
            Verifier(BilanClasse.Lire(d, null) == null, "résultats illisibles");
            Directory.Delete(d, true);
            for (int i = 0; i <= 20; i++) Verifier(BilanClasse.Tranche(i) == (i <= 4 ? 0 : (i - 1) / 4), "tranche " + i);
        }

        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Length == 0)
            {
                Programmes(); Blocage(); Apprentissage(); Classe(); Motivations();
                Console.WriteLine(faits + " vérifications, " + ratés + " échec(s)");
            }
            foreach (string f in args)
            {
                Console.WriteLine("== " + Path.GetFileName(f));
                foreach (Proposition p in Bureau.Connait(f) ? Lecteur.Lire(Bureau.Ouvrir(f)) : Lecteur.Lire(Ocr.Lire(f).Result))
                {
                    List<List<string>> choix = p.Choix();
                    // Sans choix possible, tout est gardé ; sinon on essaie le groupe B ou 2.
                    List<string> miens = choix.Select(g => g.FirstOrDefault(x => x == "L:B" || x == "N:2") ?? g[0]).ToList();
                    Console.WriteLine(" [" + p.Nom + "] " + p.Cours.Count + " lus, choix : " + string.Join(" / ", choix.Select(g => string.Join(" ", g))) + " -> " + string.Join(" ", miens));
                    foreach (Cours c in p.Garder(miens))
                        Console.WriteLine("  " + Temps.Jours[c.Jour] + " " + Temps.Heure(c.Debut) + "-" + Temps.Heure(c.Fin) + " | " + c.Type + " | " + c.Nom + " | " + c.Prof + " | " + c.Salle + (c.Volume == "" ? "" : " | " + c.Volume) + (c.Date == "" ? "" : " | " + c.Date));
                }
            }
            return ratés == 0 ? 0 : 1;
        }
    }
}
