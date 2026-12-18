// Le code de chaque élève, en grand, à scanner avec son téléphone. « Suivant » passe à l'élève d'après.
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect } from 'react';
import { View } from 'react-native';
import QRCode from 'react-native-qrcode-svg';

import { codeEleve, useClasses } from '../../classes.ts';
import { lineaire } from '../../coeur/formules.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Ecran, EnTete, Sous, Texte } from '../../ui.tsx';

export default function CodeQr() {
  const { classe, numero } = useLocalSearchParams<{ classe: string; numero: string }>();
  const b = useClasses().find((x) => x.id === classe);
  const { maj } = useEtat();
  const i = b ? b.eleves.findIndex((x) => x.numero === numero) : -1;
  const e = b?.eleves[i];
  useEffect(() => {
    if (!e) return;
    maj((x) => {
      const deja = x.prof.montres[classe] ?? [];
      return deja.includes(e.numero) ? x : { ...x, prof: { ...x.prof, montres: { ...x.prof.montres, [classe]: [...deja, e.numero] } } };
    });
  }, [classe, e, maj]);
  if (!b || !e) return null;
  const aller = (k: number) => router.setParams({ numero: b.eleves[(k + b.eleves.length) % b.eleves.length].numero });
  return (
    <Ecran>
      <EnTete titre={`Élève ${e.numero}`} sous={`${b.classe} · ${b.ev.titre}`} />
      <Carte style={{ alignItems: 'center', backgroundColor: '#FFFFFF', paddingVertical: 24 }}>
        <QRCode value={codeEleve(b, e)} size={260} backgroundColor="#FFFFFF" color="#0A1436" ecl="M" />
      </Carte>
      <Texte style={{ textAlign: 'center' }}>
        {e.note}/{e.sur} · {e.cause ? `rattrapage : ${lineaire(e.cause.nom)}` : 'pas de rattrapage'}
        {e.cause?.par === 'professeur' ? ' (votre choix)' : ''}
      </Texte>
      <Sous style={{ textAlign: 'center' }}>L'élève ouvre Relais, Progrès, « Scanner le code ». Rien ne passe par Internet.</Sous>
      <View style={{ flexDirection: 'row', gap: 10 }}>
        <Bouton titre="Précédent" discret style={{ flex: 1 }} onPress={() => aller(i - 1)} />
        <Bouton titre="Suivant" style={{ flex: 1 }} onPress={() => aller(i + 1)} />
      </View>
      <Bouton titre="Retour à la classe" discret onPress={() => router.back()} />
    </Ecran>
  );
}
