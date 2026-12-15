using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace Dabord
{
    /// <summary>Relie tout : ce qui est à l'écran, les tâches, le minuteur et les rappels.</summary>
    class Moteur
    {
        readonly Stock stock;
        readonly Barrage barrage;
        readonly Concentration concentration;
        readonly HashSet<string> annonces = new HashSet<string>();
        DateTime derniereVue = DateTime.Now, libreJusqua = DateTime.MinValue, dernierRappel = DateTime.Now, derniereSauvegarde = DateTime.Now, calculeLe;
        DateTime debutSeance, dernierBattement = DateTime.Now;
        int secondesAvant;

        public Donnees D { get { return stock.D; } }
        public Programme Programme { get; private set; }
        public MiseAJour Maj { get; private set; }
        public Tache EnCours { get; private set; }
        public int SecondesSeance { get; private set; }
        public int DureeSeance { get; private set; }
        public bool SeanceArretee { get; private set; }
        public string But { get; private set; }
        public int Evitees { get; private set; }
        public bool Concentre { get { return EnCours != null && !SeanceArretee; } }
        public DateTime LibreJusqua { get { return libreJusqua; } }

        public event Action Change = delegate { };
        public event Action Seconde = delegate { };
        public Action Ouvrir = delegate { }, Reduire = delegate { };

        public Moteur(Stock s)
        {
            stock = s;
            Recalculer();
            DureeSeance = D.Reglages.Seance * 60; But = "";
            barrage = new Barrage(this);
            concentration = new Concentration(this);
            Maj = new MiseAJour(this);
        }

        public void Demarrer()
        {
            Dispatcher d = Dispatcher.CurrentDispatcher;
            new Guetteur(v => d.BeginInvoke(new Action(() => Voir(v)))).Demarrer();
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            t.Tick += (x, e) => Battre();
            t.Start();
            // Pas de Maj.Demarrer() dans l'édition du hackathon : la mise à jour installerait le Dabord publié à la place.
        }

        void Recalculer() { Programme = Programme.Faire(D, DateTime.Now); calculeLe = DateTime.Now; }

        /// <summary>À appeler après chaque modification : enregistre, refait le programme, rafraîchit les écrans.</summary>
        public void Noter()
        {
            stock.Enregistrer();
            Recalculer();
            Change();
        }

        public void Enregistrer() { stock.Enregistrer(); }
        public void Quitter() { GarderTemps(); stock.Enregistrer(); barrage.Fermer(); }

        void Voir(Vue v)
        {
            DateTime m = DateTime.Now;
            int ecoule = (int)Math.Round((m - derniereVue).TotalSeconds);
            derniereVue = m;
            if (v.Nous) { barrage.Verifier(); return; }
            if (v.Rien) { barrage.Baisser(); return; }

            Regle r = D.Trouver(v.Programme, v.Domaine, v.Titre, v.Navigateur);
            // Une vidéo se regarde sans toucher la souris : on laisse plus de temps aux distractions qu'au reste.
            if (ecoule > 0 && ecoule <= 5 && Natif.SecondesSansGeste() < (r != null ? 1800 : 180))
                D.Compter(m, r != null ? r.Nom : v.Nom, ecoule);

            // Pendant une séance, tout ce qui est coché est bloqué, même si la tâche n'est pas pour aujourd'hui.
            Tache t = Concentre ? (D.Reglages.Blocage && r != null && r.Active ? EnCours : null) : D.Bloque(r, m, libreJusqua, Programme.Creneaux);
            bool avant = barrage.Leve;
            if (t != null) barrage.Lever(v, r, t); else barrage.Baisser();
            if (Concentre && !avant && barrage.Leve) Evitees++;
        }

        void Battre()
        {
            DateTime m = DateTime.Now;
            double trou = (m - dernierBattement).TotalSeconds;
            dernierBattement = m;
            if (Concentre)
            {
                // Le PC s'est endormi : ce temps-là n'est pas du travail.
                if (trou > 30) debutSeance = debutSeance.AddSeconds(trou);
                int passe = secondesAvant + (int)(m - debutSeance).TotalSeconds;
                SecondesSeance = Math.Max(0, DureeSeance - passe);
                if (SecondesSeance == 0) FinirSeance();
            }
            if ((m - derniereSauvegarde).TotalSeconds >= 60)
            {
                derniereSauvegarde = m;
                stock.Enregistrer();
                if ((m - calculeLe).TotalMinutes >= 15 && EnCours == null || calculeLe.Date != m.Date) { Recalculer(); Change(); }
            }
            if (m.Second % 10 == 0) Rappeler(m);
            Seconde();
        }

        // ----- Minuteur

        /// <summary>Ouvre l'écran « Prêt ? », ou revient à la séance si elle tourne déjà.</summary>
        public void Preparer(Tache t) { concentration.Preparer(t); }
        public void Revenir() { concentration.Montrer(); }

        public void Commencer(Tache t, int minutes, string but)
        {
            GarderTemps();
            DureeSeance = minutes * 60;
            But = but;
            Evitees = 0;
            libreJusqua = DateTime.MinValue;
            EnCours = t;
            SeanceArretee = false;
            secondesAvant = 0;
            debutSeance = dernierRappel = DateTime.Now;
            SecondesSeance = DureeSeance;
            Change();
        }

        public void Suspendre()
        {
            if (EnCours == null) return;
            if (SeanceArretee) debutSeance = DateTime.Now;
            else secondesAvant += (int)(DateTime.Now - debutSeance).TotalSeconds;
            SeanceArretee = !SeanceArretee;
            Change();
        }

        public void Arreter() { GarderTemps(); EnCours = null; Noter(); }

        void GarderTemps()
        {
            if (EnCours == null) return;
            int s = secondesAvant + (SeanceArretee ? 0 : (int)(DateTime.Now - debutSeance).TotalSeconds);
            int minutes = Math.Min(s, DureeSeance) / 60;
            EnCours.Faites += minutes;
            // Gardé jour par jour pour que le coach puisse comparer le travail et les notes.
            string jour = Temps.Cle(DateTime.Now);
            int avant; D.Etude.TryGetValue(jour, out avant);
            D.Etude[jour] = avant + minutes;
            secondesAvant = 0;
            debutSeance = DateTime.Now;
        }

        void FinirSeance()
        {
            Tache t = EnCours;
            GarderTemps();
            EnCours = null;
            libreJusqua = DateTime.Now.AddMinutes(10);
            dernierRappel = DateTime.Now;
            concentration.Finir(t, Evitees);
            Noter();
        }

        // ----- Tâches

        public void Terminer(Tache t, string bilan)
        {
            if (EnCours == t) { GarderTemps(); EnCours = null; }
            t.Finie = true;
            t.FinieLe = Temps.Cle(DateTime.Now);
            t.Bilan = bilan;
            Noter();
            if (D.AFaire(DateTime.Now).Count == 0) { barrage.Baisser(); Rappel.Montrer("Tout est fait pour aujourd'hui.", "Tu es libre, plus rien n'est bloqué.", null, null); }
        }

        public void Pause()
        {
            D.PrendrePause(DateTime.Now);
            libreJusqua = DateTime.Now.AddMinutes(D.Reglages.PauseMinutes);
            Noter();
        }

        // ----- Rappels

        void Rappeler(DateTime m)
        {
            int k = m.Hour * 60 + m.Minute;
            if (k < D.Reglages.DebutJour || k >= D.Reglages.FinJour || D.Reglages.RappelMinutes == 0) return;
            foreach (Creneau c in Programme.Creneaux.Where(c => c.Jour == m.Date))
            {
                int avant = c.Type == Creneau.Classe ? 10 : 0;
                if (k < c.Debut - avant || k > c.Debut - avant + 2 || !annonces.Add(Temps.Cle(m) + c.Debut + c.Nom)) continue;
                dernierRappel = m;
                if (c.Type == Creneau.Classe) Rappel.Montrer(c.Nom + " à " + Temps.Heure(c.Debut), c.Salle == "" ? "Ton cours commence dans 10 minutes." : "Dans 10 minutes, " + c.Salle + ".", null, null);
                else if (EnCours != null) return; // en pleine séance, seul un cours mérite un rappel
                else if (c.Type == Creneau.Passion) Rappel.Montrer("C'est l'heure : " + c.Nom, "Ce moment est pour toi, jusqu'à " + Temps.Heure(c.Fin) + ".", null, null);
                else
                {
                    Tache t = D.Taches.FirstOrDefault(x => x.Id == c.TacheId && !x.Finie);
                    Rappel.Montrer(c.Nom, "C'était prévu maintenant, jusqu'à " + Temps.Heure(c.Fin) + ".", t == null ? null : "Commencer", () => Preparer(t));
                }
                return;
            }
            if (EnCours != null || m < libreJusqua || (m - dernierRappel).TotalMinutes < D.Reglages.RappelMinutes || Natif.SecondesSansGeste() > 300 || Natif.NePasDeranger()) return;
            if (Programme.Creneaux.Any(c => c.Type != Creneau.Etude && c.Contient(m))) return;
            List<Tache> reste = D.AFaire(m);
            if (reste.Count == 0) return;
            dernierRappel = m;
            Tache p = reste[0];
            string texte = p.Date < m.Date ? "Tu devais le faire " + (p.Date == m.Date.AddDays(-1) ? "hier" : "le " + p.Date.ToString("d MMMM", Temps.Fr)) + "." : "Tu l'as prévu pour aujourd'hui.";
            if (reste.Count > 1) texte += " Il te reste " + reste.Count + " tâches en tout.";
            Rappel.Montrer("Pas encore fait : " + p.Titre, texte, "Commencer", () => { if (!p.Finie) Preparer(p); });
        }
    }
}
