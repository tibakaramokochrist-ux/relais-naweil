using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Dabord
{
    /// <summary>
    /// Cherche une nouvelle version sur la page officielle et l'installe quand l'étudiant le demande.
    /// Rien n'est envoyé : on télécharge seulement. Un fichier sans la signature de Regal est refusé,
    /// même s'il vient de la page officielle.
    /// </summary>
    class MiseAJour
    {
        const string Page = "https://github.com/tibakaramokochrist-ux/dabord/releases/";
        const int TailleMax = 50 * 1024 * 1024;

        public static readonly string Programme = Assembly.GetExecutingAssembly().Location;
        public static readonly Version Actuelle = Assembly.GetExecutingAssembly().GetName().Version;
        static string Ancien { get { return Programme + ".ancien"; } }
        static string Nouveau { get { return Programme + ".nouveau"; } }

        readonly Moteur m;
        readonly string source;
        string empreinte = "";
        DateTime prochaine = DateTime.Now.AddSeconds(20);

        public string Disponible { get; private set; }   // « 0.7.0 », ou vide
        public bool Occupe { get; private set; }
        public string Message { get; private set; }
        public event Action Change = delegate { };
        /// <summary>Cache ou remontre l'icône près de l'horloge pendant le remplacement.</summary>
        public Action<bool> Icone = delegate { };
        public Func<bool> Visible = () => false;

        public MiseAJour(Moteur m)
        {
            this.m = m;
            Disponible = Message = "";
            // Pour les essais : une autre adresse, seulement avec un dossier d'essai. La signature reste exigée.
            string essai = Environment.GetEnvironmentVariable("DABORD_DOSSIER");
            // Édition du hackathon : aucune source, donc aucune recherche ni installation (sinon le Dabord publié remplacerait ce programme).
            source = "";
        }

        public void Demarrer()
        {
            if (source == "") return;
            if (source != Page) prochaine = DateTime.Now.AddSeconds(2);
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(source == Page ? 30 : 1) };
            t.Tick += (s, e) => { if (m.D.Reglages.MisesAJour && !Occupe && DateTime.Now >= prochaine && m.EnCours == null) Chercher(false); };
            t.Start();
        }

        // ---------- Chercher

        public async void Chercher(bool demande)
        {
            if (Occupe || source == "") return;
            Occupe = true;
            if (demande) Dire("Je cherche…");
            string texte = null, ennui = "";
            try { texte = Encoding.UTF8.GetString(await Task.Run(() => Telecharger(source + "latest/download/Dabord.sig", 4096))); }
            catch (Exception e)
            {
                if (!(e is WebException || e is IOException || e is InvalidDataException)) throw;
                ennui = "Je n'ai pas pu vérifier. Regarde ta connexion internet, puis réessaie.";
            }
            Occupe = false;
            prochaine = DateTime.Now.AddHours(texte == null ? 1 : 24);
            if (texte == null) { Dire(demande ? ennui : ""); return; }

            string version, somme;
            if (!Lire(texte, out version, out somme)) { Dire(demande ? "La réponse reçue n'est pas signée par Regal. Je l'ignore." : ""); return; }
            if (new Version(version + ".0") <= Actuelle) { Disponible = ""; Dire(demande ? "Tu as déjà la dernière version." : ""); return; }
            bool neuve = Disponible != version;
            Disponible = version; empreinte = somme;
            Dire("");
            if (neuve && !demande) Rappel.Montrer("Dabord " + version + " est disponible.", "Un clic suffit. Tes tâches et tes cours sont gardés.", "Mettre à jour", Installer);
        }

        void Dire(string s) { Message = s; Change(); }

        /// <summary>Le fichier Dabord.sig : la version, l'empreinte du programme, puis la signature des deux.</summary>
        internal static bool Lire(string texte, out string version, out string somme)
        {
            version = somme = "";
            string[] l = texte.Replace("\r", "").Trim().Split('\n');
            Version v;
            if (l.Length != 3 || !Version.TryParse(l[0], out v) || v.Build < 0 || v.Revision >= 0 || l[1].Length != 64) return false;
            try
            {
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider { PersistKeyInCsp = false })
                {
                    rsa.FromXmlString(Cle.Publique);
                    if (!rsa.VerifyData(Encoding.UTF8.GetBytes("Dabord\n" + l[0] + "\n" + l[1]), "SHA256", Convert.FromBase64String(l[2]))) return false;
                }
            }
            catch (FormatException) { return false; }
            catch (CryptographicException) { return false; }
            version = v.ToString(3); somme = l[1];
            return true;
        }

        static byte[] Telecharger(string adresse, int max)
        {
            HttpWebRequest q = (HttpWebRequest)WebRequest.Create(adresse);
            q.UserAgent = "Dabord";
            q.Timeout = q.ReadWriteTimeout = 30000;
            using (WebResponse r = q.GetResponse())
            using (Stream s = r.GetResponseStream())
            using (MemoryStream f = new MemoryStream())
            {
                byte[] b = new byte[65536];
                for (int n; (n = s.Read(b, 0, b.Length)) > 0;)
                {
                    f.Write(b, 0, n);
                    if (f.Length > max) throw new InvalidDataException("Fichier trop gros");
                }
                return f.ToArray();
            }
        }

        // ---------- Installer

        public async void Installer()
        {
            if (Occupe || Disponible == "") return;
            Occupe = true;
            string version = Disponible, somme = empreinte;
            Dire("Téléchargement de Dabord " + version + "…");
            string ennui = "";
            try
            {
                await Task.Run(() =>
                {
                    byte[] b = Telecharger(source + "download/v" + version + "/Dabord.exe", TailleMax);
                    using (SHA256 h = SHA256.Create())
                        if (!BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").Equals(somme, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Empreinte");
                    File.WriteAllBytes(Nouveau, b);
                });
                // Windows permet de renommer un programme ouvert, pas de l'écraser.
                File.Delete(Ancien);
                File.Move(Programme, Ancien);
                try { File.Move(Nouveau, Programme); }
                catch (Exception) { File.Move(Ancien, Programme); throw; }
            }
            catch (WebException) { ennui = "Le téléchargement a échoué. Réessaie plus tard."; }
            catch (InvalidDataException) { ennui = "Le fichier reçu n'est pas celui de Regal. Je ne l'installe pas."; }
            catch (UnauthorizedAccessException) { ennui = "Windows m'empêche de me remplacer dans ce dossier. Déplace Dabord.exe dans tes documents, puis réessaie."; }
            catch (IOException) { ennui = "Je n'ai pas pu remplacer le programme. Réessaie plus tard."; }
            if (ennui == "" && !await Passer()) ennui = "La nouvelle version n'a pas démarré. J'ai remis l'ancienne.";
            Occupe = false;
            prochaine = DateTime.Now.AddHours(24);
            Dire(ennui);
            if (!Visible()) Rappel.Montrer("Mise à jour impossible", ennui, null, null);
        }

        /// <summary>Ouvre la nouvelle version, qui ferme celle-ci. Si on est encore là après, c'est qu'elle a échoué.</summary>
        async Task<bool> Passer()
        {
            if (m.EnCours != null) m.Arreter();
            m.Enregistrer();
            Icone(false);
            Process p = null;
            try
            {
                p = Process.Start(new ProcessStartInfo(Programme, "--maj" + (Visible() ? "" : " --discret")) { UseShellExecute = false });
                for (int i = 0; i < 60 && !p.HasExited; i++) await Task.Delay(500);
                if (!p.HasExited) { p.Kill(); p.WaitForExit(5000); }
            }
            catch (System.ComponentModel.Win32Exception) { }
            catch (InvalidOperationException) { }
            try { File.Delete(Programme); File.Move(Ancien, Programme); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Icone(true);
            return false;
        }

        /// <summary>Au lancement : efface l'ancienne version, et dit que c'est fait.</summary>
        public static void Nettoyer(bool apres)
        {
            foreach (string f in new[] { Ancien, Nouveau })
                try { File.Delete(f); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            if (apres) Rappel.Montrer("Dabord est à jour.", "Tu as maintenant la version " + Actuelle.ToString(3) + ". Tes tâches et tes cours sont toujours là.", null, null);
        }
    }
}
