// « Progrès » : la note, ce que l'IA propose, ce que le professeur propose, le plus important maintenant,
// ce que l'élève maîtrise et son plan de la semaine (FenetreProgres.cs de Dabord).
import { router } from 'expo-router';
import { useState } from 'react';
import { Alert, View } from 'react-native';

import { aFaire, ensuite } from '../../coeur/dabord.ts';
import { recevoir } from '../../coeur/eleve.ts';
import { lineaire } from '../../coeur/formules.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Champ, Ecran, EnTete, Etiquette, Icone, JAUNE, NUIT, Sous, Texte, Titre, useLarge, useTheme } from '../../ui.tsx';
import { LigneTache } from '../../composants/LigneTache.tsx';

export default function Progres() {
  const { etat, maj } = useEtat();
  const { c } = useTheme();
  const large = useLarge();
  const [coller, setColler] = useState(false);
  const [texte, setTexte] = useState('');
  const bilans = [...etat.eleve.bilans].sort((a, b) => (a.date < b.date ? 1 : -1));
  const b = bilans[0];
  const m = new Date();

  const importer = () => {
    const r = recevoir(etat.eleve, texte, m);
    if (!r) return Alert.alert('Ce n’est pas un résultat Relais', 'Colle le texte complet du paquet reçu (il commence par { ou par RELAIS1).');
    maj((e) => ({ ...e, eleve: { ...e.eleve, ...r.donnees } }));
    setTexte('');
    setColler(false);
    Alert.alert('Résultat reçu', `${r.bilan.note}/${r.bilan.sur}. ${r.ajoutees} séance(s) ajoutée(s) à ton programme.`);
  };

  const recevoirBoutons = (
    <Carte>
      <Titre>Recevoir mes résultats</Titre>
      <Sous>Scanne le code que ton professeur te montre, ou colle le paquet reçu par WhatsApp, Bluetooth ou fichier. Sans Internet.</Sous>
      <View style={{ flexDirection: 'row', gap: 10, flexWrap: 'wrap' }}>
        <Bouton titre="Scanner le code" onPress={() => router.push('/eleve/scanner')} />
        <Bouton titre="Coller un paquet" discret onPress={() => setColler(!coller)} />
      </View>
      {coller ? (
        <View style={{ gap: 8 }}>
          <Champ valeur={texte} changer={setTexte} indice="Colle ici le paquet reçu" lignes={4} />
          <Bouton titre="Importer" onPress={importer} desactive={!texte.trim()} />
        </View>
      ) : null}
    </Carte>
  );

  if (!b)
    return (
      <Ecran>
        <EnTete titre="Mes progrès" sous="Ici, tu verras ta note, ce qui te bloque vraiment et ton plan pour rattraper." />
        {recevoirBoutons}
      </Ecran>
    );

  const premiere = [...aFaire(etat.eleve.taches, m), ...ensuite(etat.eleve.taches, m)].find((t) => t.origine === 'rattrapage');
  const important = b.cause?.nom ?? (b.notions.find((n) => n.etat !== 'acquise')?.nom || '');
  const parEtat = (etatN: string) => b.notions.filter((n) => n.etat === etatN);
  const groupes: [string, string, string, string][] = [
    ['non acquise', 'À travailler', c.moyen, NUIT],
    ['incertaine', 'Presque', c.creux, c.texte],
    ['acquise', 'Acquis', c.ok, NUIT],
  ];

  return (
    <Ecran>
      <EnTete titre="Mes progrès" sous={`Contrôle « ${b.titre} »${b.date ? `, ${b.date.split('-').reverse().join('/')}` : ''}`} />
      <Carte style={{ backgroundColor: c.heros }}>
        <Sous style={{ color: '#DCE3FF' }}>Ta note</Sous>
        <Texte gras style={{ fontSize: 44, color: '#FFFFFF', lineHeight: 50 }}>
          {b.note}
          <Texte style={{ fontSize: 22, color: '#DCE3FF' }}> /{b.sur}</Texte>
        </Texte>
        {b.aVerifier.length ? <Sous style={{ color: '#DCE3FF' }}>Ton professeur vérifie encore {b.aVerifier.length} réponse(s) peu lisible(s).</Sous> : null}
      </Carte>

      <View style={{ flexDirection: large ? 'row' : 'column', gap: 14 }}>
        <Carte style={{ flex: large ? 1 : undefined }}>
          <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
            <Icone nom="ia" couleur={JAUNE} />
            <Titre>L'IA propose</Titre>
          </View>
          <Texte gras style={{ fontSize: 18 }}>{b.iaNom || 'Pas de blocage trouvé'}</Texte>
          {b.iaNom ? <Sous>Sûre à {Math.round(b.iaCertitude * 100)} %, d'après tes réponses.{b.iaCertitude < 0.5 ? ' C’est une piste à vérifier.' : ''}</Sous> : null}
        </Carte>
        <Carte style={{ flex: large ? 1 : undefined }}>
          <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
            <Icone nom="prof" couleur={JAUNE} />
            <Titre>Ton professeur propose</Titre>
          </View>
          {b.causeParProfesseur || b.avisProfesseur ? (
            <>
              <Texte gras style={{ fontSize: 18 }}>{b.cause?.nom ?? 'Pas de rattrapage pour l’instant'}</Texte>
              {b.profRemarque ? <Sous>« {b.profRemarque} »</Sous> : null}
            </>
          ) : (
            <Sous>Ton professeur est d'accord avec l'IA, ou n'a rien changé.</Sous>
          )}
        </Carte>
        <Carte style={{ flex: large ? 1 : undefined, backgroundColor: JAUNE }}>
          <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
            <Icone nom="etoile" couleur={NUIT} />
            <Titre style={{ color: NUIT }}>Le plus important maintenant</Titre>
          </View>
          <Texte gras style={{ fontSize: 18, color: NUIT }}>{important ? lineaire(important) : 'Garder le rythme'}</Texte>
          <Texte style={{ color: NUIT, fontSize: 14 }}>
            {b.causeParProfesseur ? 'Le choix de ton professeur passe en premier. ' : ''}
            {premiere ? `Ajouté à ton programme : ${premiere.pour === new Date().toISOString().slice(0, 10) ? 'aujourd’hui' : premiere.pour.split('-').reverse().join('/')}, ${premiere.minutes} min.` : ''}
          </Texte>
          {premiere ? (
            <Bouton titre="Commencer" bleu onPress={() => router.push({ pathname: '/concentration', params: { id: premiere.id } })} style={{ alignSelf: 'flex-start' }} />
          ) : null}
        </Carte>
      </View>

      {b.langue ? (
        <Carte>
          <Titre>En {b.langue.langue}</Titre>
          <Texte>{b.langue.titre}</Texte>
          <Sous>{b.langue.plan}</Sous>
          <Sous>{b.langue.statut}</Sous>
        </Carte>
      ) : null}

      <Carte>
        <Titre>Ce que tu maîtrises</Titre>
        {groupes.map(([etatN, mot, fond, encre]) =>
          parEtat(etatN).length ? (
            <View key={etatN} style={{ gap: 6 }}>
              <Sous>{mot} ({parEtat(etatN).length})</Sous>
              <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}>
                {parEtat(etatN).map((n) => <Etiquette key={n.id} texte={lineaire(n.nom)} fond={fond} encre={encre} />)}
              </View>
            </View>
          ) : null,
        )}
      </Carte>

      {b.conseils.length ? (
        <Carte>
          <Titre>Les conseils de ton coach</Titre>
          {b.conseils.map((k, i) => (
            <View key={i} style={{ gap: 2 }}>
              <Texte>{lineaire(k.texte)}</Texte>
              <Sous>Pourquoi : {lineaire(k.pourquoi)}</Sous>
            </View>
          ))}
        </Carte>
      ) : null}

      <Carte>
        <Titre>Ton plan de la semaine</Titre>
        {etat.eleve.taches.filter((t) => t.cle.startsWith(`${b.evaluation}/`) && !t.finie).sort((x, y) => (x.pour < y.pour ? -1 : 1)).map((t) => <LigneTache key={t.id} t={t} details />)}
      </Carte>

      {bilans.length > 1 ? (
        <Carte>
          <Titre>Mes contrôles</Titre>
          {bilans.map((x) => (
            <Texte key={x.evaluation + x.date}>{x.titre} : {x.note}/{x.sur}</Texte>
          ))}
        </Carte>
      ) : null}
      {recevoirBoutons}
    </Ecran>
  );
}
