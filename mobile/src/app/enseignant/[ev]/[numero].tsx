// Détail d'une copie : note, diagnostic, et le QR code à montrer à l'élève.
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Alert, ScrollView, Text, View } from 'react-native';
import QRCode from 'react-native-qrcode-svg';

import { diagnostiquer } from '../../../coeur/diagnostic.ts';
import { corriger } from '../../../coeur/evaluation.ts';
import { encoder, type Paquet } from '../../../coeur/paquet.ts';
import { VueDiagnostic } from '../../../composants/VueDiagnostic.tsx';
import { EVALUATIONS } from '../../../donnees/index.ts';
import { copies, supprimerCopie } from '../../../stockage.ts';
import { Bouton, Carte, POLICE, Sous, Titre, useTheme } from '../../../ui.tsx';

export default function DetailCopie() {
  const { c, s } = useTheme();
  const { ev: id, numero } = useLocalSearchParams<{ ev: string; numero: string }>();
  const ev = EVALUATIONS[id];
  const [paquet, setPaquet] = useState<Paquet | null>(null);

  useEffect(() => {
    copies(id).then((t) => setPaquet(t[numero] ?? null));
  }, [id, numero]);

  if (!ev || !paquet) return <ScrollView style={s.ecran} />;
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
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu}>
      <Carte>
        <Titre>
          Élève n° {copie.numero} : {copie.note}/{copie.sur}
        </Titre>
        {copie.a_verifier.length > 0 && <Sous>Questions à vérifier : {copie.a_verifier.join(', ')}</Sous>}
      </Carte>

      <Carte style={{ alignItems: 'center' }}>
        <Titre>Résultat à remettre</Titre>
        <Sous>L’élève scanne ce code avec son téléphone, dans l’espace Élève.</Sous>
        {/* Toujours blanc, même en mode sombre : un QR code se lit mieux en noir sur blanc. */}
        <View style={{ padding: 12, backgroundColor: '#fff', borderRadius: 12 }}>
          <QRCode value={encoder(paquet)} size={220} ecl="M" />
        </View>
      </Carte>

      <VueDiagnostic ev={ev} diag={diag} />

      <Carte>
        <Titre>Réponses</Titre>
        <Text style={s.texte}>
          {copie.details.map((d) => `${d.n}:${d.reponse ?? '–'}${d.juste ? '✓' : '✗'}`).join('  ')}
        </Text>
      </Carte>

      <Bouton titre="Supprimer la copie" discret onPress={supprimer} />
    </ScrollView>
  );
}
