using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Dabord
{
    static class Natif
    {
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public int G, H, D, B; }
        [StructLayout(LayoutKind.Sequential)] public struct Derniere { public uint Taille, Moment; }
        [StructLayout(LayoutKind.Sequential)] public struct Ecran { public int Taille; public Rect Tout, Travail; public uint Drapeaux; }
        public delegate bool ParFenetre(IntPtr h, IntPtr p);

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, ParFenetre f, IntPtr p);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr apres, int x, int y, int l, int ht, uint f);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool oui);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref Ecran e);
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref Derniere d);
        [DllImport("user32.dll")] public static extern void keybd_event(byte touche, byte scan, uint f, UIntPtr x);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int etat);

        /// <summary>Vrai pendant un exposé ou un plein écran : ce n'est pas le moment d'un rappel.</summary>
        public static bool NePasDeranger() { int e; return SHQueryUserNotificationState(out e) == 0 && e >= 2 && e <= 4; }

        public static string Titre(IntPtr h)
        {
            StringBuilder s = new StringBuilder(512);
            GetWindowText(h, s, s.Capacity);
            return s.ToString();
        }

        public static int SecondesSansGeste()
        {
            Derniere d = new Derniere { Taille = 8 };
            return GetLastInputInfo(ref d) ? (int)(unchecked((uint)Environment.TickCount - d.Moment) / 1000) : 0;
        }

        /// <summary>Passe au premier plan même si une autre application a la main.</summary>
        public static void Devant(IntPtr h)
        {
            uint pid, autre = GetWindowThreadProcessId(GetForegroundWindow(), out pid), moi = GetCurrentThreadId();
            bool lie = autre != 0 && autre != moi && AttachThreadInput(moi, autre, true);
            SetForegroundWindow(h);
            if (lie) AttachThreadInput(moi, autre, false);
        }
    }

    /// <summary>Ce que l'étudiant a devant lui. Seul le nom du site est gardé, jamais l'adresse complète.</summary>
    public class Vue
    {
        public IntPtr Fenetre;
        public string Programme = "", Titre = "", Domaine = "", Nom = "";
        public bool Navigateur, Nous, Rien;
    }

    /// <summary>Regarde une fois par seconde quelle fenêtre est au premier plan.</summary>
    public class Guetteur
    {
        static readonly HashSet<string> Navigateurs = new HashSet<string> { "chrome", "msedge", "firefox", "brave", "opera", "opera_gx", "vivaldi", "chromium", "arc", "zen", "librewolf" };
        static readonly HashSet<string> Systeme = new HashSet<string> { "", "idle", "lockapp", "logonui", "shellexperiencehost", "searchhost", "startmenuexperiencehost", "explorer", "textinputhost" };

        readonly Action<Vue> signaler;
        readonly int moi = Process.GetCurrentProcess().Id;
        readonly Dictionary<string, string> noms = new Dictionary<string, string>();
        IntPtr derniereFenetre;
        AutomationElement barre;
        string dernierDomaine = "", dernierTitre = "";
        DateTime prochaineRecherche;

        public Guetteur(Action<Vue> signaler) { this.signaler = signaler; }

        public void Demarrer()
        {
            Thread t = new Thread(() => { while (true) { Vue v = null; try { v = Regarder(); } catch (Exception e) { if (e is ThreadAbortException) throw; } if (v != null) signaler(v); Thread.Sleep(1000); } });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        public Vue Regarder()
        {
            Vue v = new Vue { Fenetre = Natif.GetForegroundWindow() };
            if (v.Fenetre == IntPtr.Zero) { v.Rien = true; return v; }
            uint pid;
            Natif.GetWindowThreadProcessId(v.Fenetre, out pid);
            if (pid == moi) { v.Nous = true; return v; }
            v.Titre = Natif.Titre(v.Fenetre);
            v.Programme = NomDe(pid);
            if (v.Programme == "applicationframehost")
            {
                // Les applications du Store vivent dans une fenêtre hôte : on cherche la vraie.
                uint vrai = pid;
                Natif.EnumChildWindows(v.Fenetre, (h, p) => { uint q; Natif.GetWindowThreadProcessId(h, out q); if (q != pid) { vrai = q; return false; } return true; }, IntPtr.Zero);
                pid = vrai;
                v.Programme = NomDe(pid);
            }
            v.Rien = Systeme.Contains(v.Programme);
            v.Navigateur = Navigateurs.Contains(v.Programme);
            if (v.Navigateur) v.Domaine = Domaine(v.Fenetre, v.Titre);
            v.Nom = v.Navigateur && v.Domaine != "" ? v.Domaine : Joli(v.Programme, pid);
            return v;
        }

        static string NomDe(uint pid)
        {
            try { using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName.ToLowerInvariant(); }
            catch (ArgumentException) { return ""; }
            catch (InvalidOperationException) { return ""; }
        }

        string Joli(string programme, uint pid)
        {
            string n;
            if (noms.TryGetValue(programme, out n)) return n;
            n = "";
            try { using (Process p = Process.GetProcessById((int)pid)) n = p.MainModule.FileVersionInfo.FileDescription; }
            catch (Win32Exception) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            if (string.IsNullOrWhiteSpace(n)) n = programme;
            return noms[programme] = n.Trim();
        }

        string Domaine(IntPtr h, string titre)
        {
            if (h != derniereFenetre) { derniereFenetre = h; barre = null; dernierDomaine = ""; dernierTitre = ""; prochaineRecherche = DateTime.MinValue; }
            if (barre == null && DateTime.UtcNow >= prochaineRecherche)
            {
                barre = Barre(AutomationElement.FromHandle(h));
                prochaineRecherche = DateTime.UtcNow.AddSeconds(barre == null ? 5 : 0);
            }
            if (barre != null)
                try
                {
                    // Pendant que l'étudiant tape une adresse, on garde le dernier site connu.
                    if (!barre.Current.HasKeyboardFocus || titre != dernierTitre)
                    {
                        string d = Adresse.Domaine(((ValuePattern)barre.GetCurrentPattern(ValuePattern.Pattern)).Current.Value);
                        if (d != "" || !barre.Current.HasKeyboardFocus) dernierDomaine = d;
                    }
                }
                catch (ElementNotAvailableException) { barre = null; dernierDomaine = ""; }
                catch (InvalidOperationException) { barre = null; dernierDomaine = ""; }
            dernierTitre = titre;
            return dernierDomaine;
        }

        /// <summary>Cherche la barre d'adresse sans jamais entrer dans le contenu de la page.</summary>
        static AutomationElement Barre(AutomationElement racine)
        {
            Queue<AutomationElement> file = new Queue<AutomationElement>();
            file.Enqueue(racine);
            TreeWalker w = TreeWalker.ControlViewWalker;
            for (int vus = 0; file.Count > 0 && vus < 500; vus++)
            {
                AutomationElement e = file.Dequeue();
                ControlType type = e.Current.ControlType;
                if (type == ControlType.Document) continue;
                object motif;
                if ((type == ControlType.Edit || type == ControlType.ComboBox) && e.TryGetCurrentPattern(ValuePattern.Pattern, out motif)) return e;
                for (AutomationElement f = w.GetFirstChild(e); f != null; f = w.GetNextSibling(f)) file.Enqueue(f);
            }
            return null;
        }
    }
}
