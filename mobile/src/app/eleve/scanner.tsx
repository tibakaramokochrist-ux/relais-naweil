// L'élève scanne le QR montré par l'enseignant. Tout le résultat est dans le QR :
// aucun réseau, aucun Bluetooth. Le diagnostic et le programme sont recalculés ici.
import { CameraView, useCameraPermissions } from 'expo-camera';
import { router } from 'expo-router';
import { useRef, useState } from 'react';
import { Text, View } from 'react-native';

import { diagnostiquer } from '../../coeur/diagnostic.ts';
import { corriger } from '../../coeur/evaluation.ts';
import { decoder } from '../../coeur/paquet.ts';
import { programmeDepuis } from '../../coeur/programme.ts';
import { EVALUATIONS } from '../../donnees/index.ts';
import { recevoir } from '../../stockage.ts';
import { Bouton, Carte, POLICE, Sous, Titre, useTheme } from '../../ui.tsx';

export default function Scanner() {
  const { c, s } = useTheme();
  const [permission, demander] = useCameraPermissions();
  const [message, setMessage] = useState('Vise le QR code affiché par ton enseignant.');
  const occupe = useRef(false);

  if (!permission) return <View style={s.ecran} />;
  if (!permission.granted) {
    return (
      <View style={[s.ecran, s.contenu]}>
        <Carte>
          <Titre>Caméra</Titre>
          <Sous>La caméra sert seulement à lire le QR code. Aucune image n’est gardée.</Sous>
          <Bouton titre="Autoriser la caméra" onPress={demander} />
        </Carte>
      </View>
    );
  }

  const lu = async (texte: string) => {
    if (occupe.current) return;
    occupe.current = true;
    const p = decoder(texte);
    const ev = p && EVALUATIONS[p.evaluation];
    if (!p || !ev) {
      setMessage(p ? 'Cette évaluation est inconnue : mets l’application à jour.' : 'Ce QR code n’est pas un résultat Relais.');
      setTimeout(() => (occupe.current = false), 1500);
      return;
    }
    const diag = diagnostiquer(ev, corriger(ev, p.numero, p.reponses, p.douteuses));
    await recevoir(p, programmeDepuis(diag, new Date(), `${p.evaluation}-`));
    router.back();
  };

  return (
    <View style={s.ecran}>
      <CameraView
        style={{ flex: 1 }}
        facing="back"
        barcodeScannerSettings={{ barcodeTypes: ['qr'] }}
        onBarcodeScanned={({ data }) => lu(data)}
      />
      <View style={{ padding: 16 }}>
        <Text style={[s.texte, { textAlign: 'center' }]}>{message}</Text>
      </View>
    </View>
  );
}
