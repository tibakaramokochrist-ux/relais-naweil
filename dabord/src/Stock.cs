using System;
using System.IO;
using System.Web.Script.Serialization;

namespace Dabord
{
    /// <summary>Garde tout dans un seul fichier, sur le PC, avec une copie de secours.</summary>
    public class Stock
    {
        readonly string fichier;
        public readonly Donnees D;

        public Stock(string dossier)
        {
            Directory.CreateDirectory(dossier);
            fichier = Path.Combine(dossier, "donnees.json");
            D = Lire(fichier) ?? Lire(fichier + ".bak") ?? new Donnees();
            if (D.Regles.Count == 0) D.Regles = Regle.ParDefaut();
            // Deux mois d'historique suffisent.
            string limite = Temps.Cle(DateTime.Now.AddDays(-60));
            foreach (string cle in new System.Collections.Generic.List<string>(D.Temps.Keys))
                if (string.CompareOrdinal(cle, limite) < 0) D.Temps.Remove(cle);
        }

        static Donnees Lire(string f)
        {
            try { return File.Exists(f) ? new JavaScriptSerializer { MaxJsonLength = 50000000 }.Deserialize<Donnees>(File.ReadAllText(f)) : null; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (IOException) { return null; }
        }

        public void Enregistrer()
        {
            string neuf = fichier + ".tmp";
            try
            {
                File.WriteAllText(neuf, new JavaScriptSerializer { MaxJsonLength = 50000000 }.Serialize(D));
                if (File.Exists(fichier)) File.Replace(neuf, fichier, fichier + ".bak");
                else File.Move(neuf, fichier);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
