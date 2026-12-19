using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dabord
{
    // L'onglet « Envoyer » du professeur, et le geste « Recevoir de mon professeur » de l'élève.
    partial class Fenetre
    {
        ServeurClasse serveur;

        static string Heure(object quand)
        {
            DateTime d;
            return DateTime.TryParseExact(Convert.ToString(quand), "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d)
                ? (d.Date == DateTime.Today ? d.ToString("HH:mm") : d.ToString("d MMM HH:mm", Temps.Fr)) : "";
        }

        /// <summary>Sur la carte d'un élève : a-t-il reçu son paquet ?</summary>
        FrameworkElement RecuBadge(BilanClasse b, EleveClasse x)
        {
            Dictionary<string, object> r;
            if (!ServeurClasse.Recus(b.Dossier).TryGetValue(x.Numero, out r)) return new Border();
            if (r.ContainsKey("copie")) return Etiquette("copie reçue " + Heure(r["copie"]), Ui.Accent, Ui.Nuit);
            if (r.ContainsKey("retour")) return Etiquette("retour reçu " + Heure(r["retour"]), Ui.Accent, Ui.Nuit);
            bool ouvert = r.ContainsKey("ouvert");
            if (!r.ContainsKey("recu") && !ouvert) return new Border();
            return Etiquette((ouvert ? "✓ ouvert " + Heure(r["ouvert"]) : "✓ reçu " + Heure(r["recu"])), Ui.Accent, Ui.Nuit);
        }

        void DemarrerEnvoi(BilanClasse b)
        {
            if (serveur == null)
            {
                serveur = new ServeurClasse();
                serveur.Recu += n => Dispatcher.BeginInvoke(new Action(() => { if (page == PageClasse && (onglet == 7 || onglet == 3)) Dessiner(); }));
            }
            try { serveur.Demarrer(b.Dossier); }
            catch (SocketException ex) { Question.Poser(this, "Envoi rapide", "Le port " + ServeurClasse.Port + " est déjà pris sur ce PC (" + ex.Message + ").", "OK"); return; }
            Dessiner();
        }

        void ArreterEnvoi() { if (serveur != null) serveur.Arreter(); Dessiner(); }

        static void Lancer(string quoi, string secours)
        {
            try { Process.Start(new ProcessStartInfo(quoi) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { if (secours != null) Montrer(secours); }
        }

        /// <summary>L'onglet Envoyer : l'envoi rapide sur le réseau local, le scan du code de l'élève, et sans réseau.</summary>
        FrameworkElement PanneauEnvoi(BilanClasse b)
        {
            StackPanel p = Ui.Pile();
            if (!b.AvecPaquets)
            {
                Button preparer = Ui.Bouton("Préparer les paquets", () => PreparerPaquets(b), "Fort");
                preparer.IsEnabled = !occupe && pret == 1;
                p.Children.Add(Ui.Panneau(Ui.Pile(Sous("D'abord : un paquet par élève"),
                    Ui.T("Chaque élève reçoit un petit fichier avec sa note, sa vraie cause et son rattrapage. Il entre dans son programme Dabord.", 15, Ui.Gris).Marge(0, 0, 0, 14), preparer.Gauche())));
                return p;
            }
            Dictionary<string, Dictionary<string, object>> recus = ServeurClasse.Recus(b.Dossier);
            int faits = b.Eleves.Count(x => recus.ContainsKey(x.Numero) && (recus[x.Numero].ContainsKey("recu") || recus[x.Numero].ContainsKey("ouvert")));
            string paquets = Path.Combine(b.Dossier, "paquets");

            // 1. L'envoi rapide.
            bool actif = serveur != null && serveur.Actif && serveur.Dossier == b.Dossier;
            StackPanel rapide = Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Envoi rapide à toute la classe", 20, null, true),
                Etiquette(faits + " / " + b.Eleves.Count + " ont reçu", faits == b.Eleves.Count ? Ui.Accent : Pale(40), faits == b.Eleves.Count ? Ui.Nuit : Ui.Encre)));
            if (!actif)
            {
                rapide.Children.Add(Ui.T("Allumez le partage de connexion de votre téléphone (ou utilisez le Wi-Fi de l'école) : les élèves s'y connectent et prennent leur fichier. Il n'y a pas besoin de forfait Internet : rien ne sort du réseau de la classe.", 14.5, Ui.Gris).Marge(0, 6, 0, 14));
                Button go = Ui.Bouton("Démarrer l'envoi rapide", () => DemarrerEnvoi(b), "Fort");
                rapide.Children.Add(go.Gauche());
            }
            else
            {
                List<string> adresses = ServeurClasse.Adresses();
                string adresse = adresses.FirstOrDefault() ?? "127.0.0.1";
                List<string[]> dem = serveur.Demandes();
                StackPanel blocDem = Ui.Pile();
                if (dem.Count > 0)
                {
                    blocDem.Children.Add(Ui.T("Demandes pour entrer dans la classe : comparez le code avec celui affiché sur le téléphone de l'élève.", 14.5, Ui.Encre, true).Marge(0, 0, 0, 6));
                    foreach (string[] d in dem)
                    {
                        string n = d[0], k = d[1];
                        blocDem.Children.Add(Ui.Suite(Ui.T("Élève " + n + "   code " + k, 16, Ui.Jaune, true).Marge(0, 8, 14, 0), Ui.Bouton("Admettre", () => { serveur.Admettre(n, k); Dessiner(); }, "Fort")).Marge(0, 0, 0, 6));
                    }
                    if (dem.Select(d => d[0]).Distinct().Count() == dem.Count)
                        blocDem.Children.Add(Ui.Bouton("Admettre tout le monde", () => { foreach (string[] d in dem) serveur.Admettre(d[0], d[1]); Dessiner(); }).Gauche().Marge(0, 4, 0, 10));
                }
                if (dem.Count > 0) rapide.Children.Insert(1, Ui.Panneau(blocDem, 14).Marge(0, 8, 0, 10));
                Image qrClasse = new Image { Source = Qr.Image("http://" + adresse + ":" + ServeurClasse.Port + "/classe"), Width = 260, Height = 260, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 6) };
                RenderOptions.SetBitmapScalingMode(qrClasse, BitmapScalingMode.NearestNeighbor);
                rapide.Children.Add(Ui.T("Le plus simple : les élèves scannent ce code avec Dabord-Relais (Progrès, « Rejoindre la classe »), puis entrent leur numéro. Leur téléphone affiche un code : vous le comparez ici et vous admettez l'élève. Personne ne voit les notes des autres.", 14.5, Ui.Encre, true));
                rapide.Children.Add(qrClasse);
                rapide.Children.Add(Ui.T("Sinon, adresse à taper :", 13.5, Ui.Gris));
                rapide.Children.Add(Ui.Titre(adresse, 28, Ui.Jaune));
                rapide.Children.Add(Ui.T("Sur un téléphone, dans le navigateur : http://" + adresse + ":" + ServeurClasse.Port + (adresses.Count > 1 ? "   (autres adresses de ce PC : " + string.Join(", ", adresses.Skip(1)) + ")" : ""), 13.5, Ui.Gris).Marge(0, 4, 0, 14));
                List<string> la = serveur.Connectes();
                rapide.Children.Add(Ui.T(la.Count == 0 ? "Classe virtuelle : personne n'a encore rejoint. Les élèves tapent cette adresse et leur numéro dans Dabord (« Rejoindre la classe »)."
                    : "Classe virtuelle : " + la.Count + " / " + b.Eleves.Count + " dans la classe (" + string.Join(", ", la) + ")", 14.5, la.Count == 0 ? Ui.Gris : Ui.Accent, la.Count > 0).Marge(0, 0, 0, 10));
                rapide.Children.Add(Ui.Pile(
                    Ui.Bouton(serveur.NbPublies == 0 ? "Envoyer à toute la classe" : "Renvoyer à toute la classe", () => { serveur.Publier(); Dessiner(); }, "Fort").Gauche(),
                    Ui.T(serveur.NbPublies == 0 ? "Chaque élève dans la classe reçoit son paquet tout seul, sans rien taper." : "Envoyé à " + serveur.NbPublies + " élèves : ceux qui sont dans la classe l'ont reçu ou le reçoivent dans quelques secondes.", 13.5, Ui.Gris).Marge(0, 6, 0, 12)));
                rapide.Children.Add(Ui.Bouton("Arrêter l'envoi", ArreterEnvoi).Gauche());
            }
            p.Children.Add(Ui.Panneau(rapide, 22));

            // Le code QR de chaque élève, pour les téléphones.
            p.Children.Add(Ui.Panneau(Ui.Pile(Ui.T("Codes QR pour les téléphones", 17, null, true),
                Ui.T(b.Manuscrit ? "L'élève scanne son code : son fichier arrive par le Wi-Fi de la classe, sans Internet."
                                 : "L'élève ouvre Dabord-Relais sur son téléphone, Progrès, « Scanner le code ». Il n'y a besoin d'aucun réseau : tout son résultat est dans le code.", 14, Ui.Gris).Marge(0, 2, 0, 12),
                Ui.Bouton("Montrer les codes QR", () => MontrerCodes(b, b.Eleves.Count > 0 ? b.Eleves[0].Numero : ""), "Fort").Gauche()), 22).Marge(0, 16, 0, 0));

            // 2. Les accusés de réception, élève par élève.
            UniformGrid grille = new UniformGrid { Columns = 6 };
            foreach (EleveClasse x in b.Eleves)
            {
                Dictionary<string, object> r;
                bool ok = recus.TryGetValue(x.Numero, out r) && (r.ContainsKey("recu") || r.ContainsKey("ouvert")); // un élève qui a seulement rejoint la classe n'a pas encore reçu
                string etat = !ok ? (actif && serveur.Connectes().Contains(x.Numero) ? "dans la classe" : "pas encore") : r.ContainsKey("ouvert") ? "ouvert " + Heure(r["ouvert"]) : "reçu " + Heure(r["recu"]);
                StackPanel c = Ui.Pile(Ui.T(x.Numero, 16, ok ? Ui.Nuit : Ui.Encre, true), Ui.T((ok ? "✓ " : "") + etat, 12.5, ok ? Ui.Nuit : Ui.Gris));
                grille.Children.Add(new Border { Background = ok ? Ui.Accent : Ui.Creux, CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 8, 12, 9), Margin = new Thickness(0, 0, 8, 8), Child = c });
            }
            p.Children.Add(Ui.Panneau(Ui.Pile(Ui.T("Accusés de réception", 17, null, true), Ui.T("« reçu » : le fichier a été pris. « ouvert » : il est entré dans le Dabord de l'élève.", 13.5, Ui.Gris).Marge(0, 2, 0, 12), grille), 22).Marge(0, 16, 0, 0));

            // 3. Le scan du code de l'élève.
            Button scanner = Ui.Bouton("Scanner le code d'un élève", () => ScannerEleve(b), "Fort");
            scanner.IsEnabled = !occupe && pret == 1;
            p.Children.Add(Ui.Panneau(Ui.Pile(Ui.T("Scanner le code de l'élève", 17, null, true),
                Ui.T("L'élève ouvre Dabord, Progrès, « Mon code », et montre son écran à la webcam. Relais le reconnaît et lui envoie son paquet tout de suite, sur le même réseau.", 14, Ui.Gris).Marge(0, 2, 0, 12),
                scanner.Gauche()), 22).Marge(0, 16, 0, 0));

            // 4. Sans réseau du tout.
            string fiches = Path.Combine(b.Dossier, "fiches-papier.pdf");
            Button papier = Ui.Bouton("Fiches papier (PDF)", () => Montrer(fiches));
            papier.IsEnabled = File.Exists(fiches);
            WrapPanel autres = Ui.Suite(
                Ui.Bouton("Bluetooth", () => { Montrer(paquets); Lancer("fsquirt.exe", null); }).Marge(0, 0, 10, 8),
                Ui.Bouton("WhatsApp", () => { Montrer(paquets); Lancer("whatsapp:", "https://web.whatsapp.com"); }).Marge(0, 0, 10, 8),
                Ui.Bouton("Clé USB : ouvrir le dossier", () => Montrer(paquets)).Marge(0, 0, 10, 8),
                papier.Marge(0, 0, 0, 8));
            p.Children.Add(Ui.Panneau(Ui.Pile(Ui.T("Sans réseau", 17, null, true),
                Ui.T("Bluetooth ouvre l'assistant de Windows : choisissez le téléphone de l'élève, puis son fichier (Élève 004 : 004.relais.json). WhatsApp : glissez le fichier dans la discussion. Sans téléphone ni ordinateur : la fiche papier.", 14, Ui.Gris).Marge(0, 2, 0, 12),
                autres), 22).Marge(0, 16, 0, 0));
            return p;
        }

        /// <summary>
        /// Professeur : le code QR d'un élève, en grand, avec Précédent et Suivant.
        /// Feuille à cocher : tout le résultat est dans le code, sans réseau. Copie écrite à la main : le code donne l'adresse du paquet sur ce PC.
        /// </summary>
        void MontrerCodes(BilanClasse b, string numero)
        {
            int i = Math.Max(0, b.Eleves.FindIndex(x => x.Numero == numero));
            if (b.Eleves.Count == 0) return;
            if (b.Eleves.Any(x => x.CodeTelephone == "") && !(serveur != null && serveur.Actif && serveur.Dossier == b.Dossier)) DemarrerEnvoi(b);
            string adresse = (ServeurClasse.Adresses().FirstOrDefault() ?? "127.0.0.1") + ":" + ServeurClasse.Port;
            Window w = new Window { Title = "Codes QR", Width = 560, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, Background = Ui.Fond, FontFamily = Ui.Texte, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            w.Resources.MergedDictionaries.Add(Ui.Styles);
            Action dessiner = null;
            dessiner = () =>
            {
                EleveClasse x = b.Eleves[i];
                bool direct = x.CodeTelephone != "";
                Image image = new Image { Source = Qr.Image(direct ? x.CodeTelephone : "http://" + adresse + "/paquet/" + x.Numero + "?c=" + (ServeurClasse.CodesDe(b.Dossier).ContainsKey(x.Numero) ? ServeurClasse.CodesDe(b.Dossier)[x.Numero] : "")), Width = 400, Height = 400, Margin = new Thickness(0, 16, 0, 16) };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
                w.Content = Ui.Pile(Ui.Titre("Élève " + x.Numero, 28),
                    Ui.T(direct ? "Sur le téléphone : Dabord-Relais, Progrès, « Scanner le code ». Sans réseau." : "Le téléphone doit être sur le même Wi-Fi que ce PC. Internet n'est pas nécessaire.", 15, Ui.Gris).Marge(0, 6, 0, 0),
                    image, Ui.Suite(Ui.Bouton("Précédent", () => { i = (i + b.Eleves.Count - 1) % b.Eleves.Count; dessiner(); }).Marge(0, 0, 10, 0), Ui.Bouton("Suivant", () => { i = (i + 1) % b.Eleves.Count; dessiner(); }, "Fort"),
                        Ui.T((i + 1) + " / " + b.Eleves.Count, 15, Ui.Gris).Marge(16, 10, 0, 0))).Marge(28, 24, 28, 28);
            };
            dessiner();
            w.ShowDialog();
        }

        /// <summary>Côté élève : prendre son paquet chez le professeur, sur le même réseau.</summary>
        void RecevoirDuProfesseur()
        {
            string[] r = DemandeTexte.Demander(this, "Recevoir de mon professeur", "Connecte-toi au même Wi-Fi que ton professeur, puis tape l'adresse qu'il affiche.",
                new[] { "Adresse du professeur", "Ton numéro d'élève" }, new[] { adresseProf ?? "", m.D.Eleve ?? "" });
            if (r == null || r[0] == "" || r[1] == "") return;
            adresseProf = r[0];
            string adresse = r[0], eleve = r[1];
            Task.Run(() => ServeurClasse.Prendre(adresse, eleve)).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (t.Exception != null)
                {
                    Question.Poser(this, "Pas reçu", "Le PC du professeur ne répond pas. Vérifie que tu es sur le même Wi-Fi et que l'adresse est la bonne.\n\n(" + t.Exception.GetBaseException().Message + ")", "OK");
                    return;
                }
                if (ImporterTexte(t.Result)) Task.Run(() => ServeurClasse.DireOuvert(adresse, eleve));
            })));
        }

        string adresseProf;

        /// <summary>
        /// Professeur : la webcam lit le code de l'élève (son numéro et son adresse sur le réseau),
        /// puis Relais lui envoie son paquet directement. L'élève répond quand il l'a rangé : c'est l'accusé de réception.
        /// </summary>
        void ScannerEleve(BilanClasse b)
        {
            Travailler("La caméra s'ouvre : l'élève montre son code (Dabord, Progrès, « Mon code »). Échap pour annuler.", e =>
            {
                string code = Correcteur.Script("code_eleve.py --camera 0", 120000).Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("CODE:", StringComparison.Ordinal));
                if (code == null) return "!Aucun code lu. L'élève doit afficher « Mon code » dans Dabord, bien en face de la webcam.";
                string[] c = code.Substring(5).Split('|'); // RELAIS|numéro|adresse:port
                if (c.Length < 3) return "!Ce code n'est pas un code d'élève Relais.";
                string eleve = c[1], paquet = Path.Combine(b.Dossier, "paquets", eleve + ".relais.json");
                if (!File.Exists(paquet)) return "!Élève " + eleve + " : pas de paquet dans cette classe.";
                e("Élève " + eleve + " reconnu. J'envoie son paquet…");
                try
                {
                    using (WebClient w = new WebClient { Encoding = System.Text.Encoding.UTF8 })
                        w.UploadString("http://" + c[2] + "/paquet", File.ReadAllText(paquet, System.Text.Encoding.UTF8));
                }
                catch (WebException ex) { return "!Élève " + eleve + " reconnu, mais son ordinateur ne répond pas : êtes-vous sur le même Wi-Fi ? (" + ex.Message + ")"; }
                ServeurClasse.NoterDans(b.Dossier, eleve, "ouvert", "scan");
                return "Élève " + eleve + " : paquet envoyé et rangé dans son Dabord.";
            }, null);
        }

        /// <summary>
        /// Élève : affiche son code (numéro + adresse sur le réseau) et attend que le professeur le scanne
        /// pour recevoir son paquet. La fenêtre se ferme toute seule quand le paquet est arrivé.
        /// </summary>
        void MontrerMonCode()
        {
            string eleve = m.D.Eleve;
            if (string.IsNullOrEmpty(eleve))
            {
                string[] r = DemandeTexte.Demander(this, "Mon code", "Quel est ton numéro d'élève ? Il est écrit sur ta copie.", new[] { "Ton numéro d'élève" }, new[] { "" });
                if (r == null || r[0] == "") return;
                eleve = r[0];
            }
            TcpListener ecoute = new TcpListener(IPAddress.Any, ServeurClasse.Port + 1);
            try { ecoute.Start(); }
            catch (SocketException ex) { Question.Poser(this, "Mon code", "Impossible d'attendre le paquet sur ce PC (" + ex.Message + ").", "OK"); return; }
            string adresse = (ServeurClasse.Adresses().FirstOrDefault() ?? "127.0.0.1") + ":" + (ServeurClasse.Port + 1);
            Window w = new Window { Title = "Mon code", Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, Background = Ui.Fond, FontFamily = Ui.Texte, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            w.Resources.MergedDictionaries.Add(Ui.Styles);
            TextBlock etat = Ui.T("J'attends que ton professeur scanne ce code…", 14, Ui.Gris);
            Image image = new Image { Source = Qr.Image("RELAIS|" + eleve + "|" + adresse), Width = 320, Height = 320, Margin = new Thickness(0, 16, 0, 16) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
            w.Content = Ui.Pile(Ui.Titre("Élève " + eleve, 28), Ui.T("Montre cet écran à la webcam de ton professeur. Il faut être sur le même Wi-Fi.", 15, Ui.Gris).Marge(0, 6, 0, 0), image, etat).Marge(28, 24, 28, 28);
            w.Closed += (s, e) => { try { ecoute.Stop(); } catch (SocketException) { } };
            Task.Run(() =>
            {
                while (true)
                {
                    TcpClient c;
                    try { c = ecoute.AcceptTcpClient(); }
                    catch (SocketException) { return; }
                    catch (ObjectDisposedException) { return; }
                    catch (InvalidOperationException) { return; }
                    string json = ServeurClasse.LirePost(c);
                    if (json == null) continue;
                    Dispatcher.Invoke(new Action(() => { w.Close(); ImporterTexte(json); }));
                    return;
                }
            });
            w.ShowDialog();
        }
    }
}
