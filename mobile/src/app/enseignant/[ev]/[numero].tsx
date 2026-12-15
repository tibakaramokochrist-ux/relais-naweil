// Détail d'une copie : note, diagnostic, et le QR code à montrer à l'élève.
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Alert, Text, View } from 'react-native';
import QRCode from 'react-native-qrcode-svg';

import { diagnostiquer } from '../../../coeur/diagnostic.ts';
import { corriger } from '../../../coeur/evaluation.ts';
import { encoder, type Paquet } from '../../../coeur/paquet.ts';
import { VueDiagnostic } from '../../../composants/VueDiagnostic.tsx';
import { EVALUATIONS } from '../../../donnees/index.ts';
import { copies, supprimerCopie } from '../../../stockage.ts';
import { Bouton, Carte, Page, Sous, Surtitre, Titre, useUi } from '../../../ui.tsx';

export default function DetailCopie() {
  const { ev: id, numero } = useLocalSearchParams<{ ev: string; numero: string }>();
  const ev = EVALUATIONS[id];
  const { s } = useUi();
  const [paquet, setPaquet] = useState<Paquet | null>(null);

  useEffect(() => {
    copies(id).then((t) => setPaquet(t[numero] ?? null));
  }, [id, numero]);

  if (!ev || !paquet) return <Page />;
  const copie = corriger(ev, paquet.numero, paquet.reponses, paquet.douteuses);
  const diag = diagnostiquer(ev, copie);

  const supprimer = () =>
    Alert.alert('Supprimer cette copie ?', `Élève ${numero}`, [
      { text: 'Annuler', style: 'cancel' },
      {
        text: 'Supprimer',
        style: 'destructive',
        onPress: async () => {
          await supprimerCopie(id, numero);
          router.back();
        },
      },
    ]);

  return (
    <Page>
      <Carte>
        <Surtitre>Résultat</Surtitre>
        <Titre>
          Élève n° {copie.numero} : {copie.note}/{copie.sur}
        </Titre>
        {copie.a_verifier.length > 0 && <Sous>Questions à vérifier : {copie.a_verifier.join(', ')}</Sous>}
      </Carte>

      <Carte style={{ alignItems: 'center' }}>
        <Surtitre>À remettre</Surtitre>
        <Titre>Le QR du résultat</Titre>
        <Sous>L’élève scanne ce code avec son téléphone, dans l’espace Élève.</Sous>
        <View style={{ padding: 12, backgroundColor: '#FFFFFF', borderRadius: 12 }}>
          <QRCode value={encoder(paquet)} size={220} ecl="M" />
        </View>
      </Carte>

      <VueDiagnostic ev={ev} diag={diag} />

      <Carte>
        <Surtitre>Réponses</Surtitre>
        <Text style={s.texte}>
          {copie.details.map((d) => `${d.n}:${d.reponse ?? '–'}${d.juste ? '✓' : '✗'}`).join('  ')}
        </Text>
      </Carte>

      <Bouton titre="Supprimer la copie" discret onPress={supprimer} />
    </Page>
  );
}
