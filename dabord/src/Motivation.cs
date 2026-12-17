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
                EtatNotion v = avant.Notions.FirstOrDefault(x => x.Id == n.Id && x.Id != "") ?? avant.Notions.FirstOrDefault(x => x.Nom == n.Nom && x.Nom != "");
                if (v == null) continue;
                int pas = Rang(n.Etat) - Rang(v.Etat);
                if (pas != 0) l.Add(new Avancee { Id = n.Id, Nom = n.Nom, Avant = Mot(v.Etat), Apres = Mot(n.Etat), Pas = pas });
            }
            return l.OrderByDescending(x => x.Pas).ThenBy(x => x.Nom, StringComparer.CurrentCulture).ToList();
        }
    }

    /// <summary>La flamme : le nombre de jours de travail de suite. Remplie par l'idée I18.</summary>
    public static class Flamme
    {
        public static int Jours(Donnees d, DateTime m) { return 0; }
    }
}
