// Le logo Relais, en vectoriel : un relais (la piste) et un témoin qui change de main.
// Même dessin que l'icône de l'application (mobile/tools/logo.py).
import Svg, { Circle, G, Rect } from 'react-native-svg';

import { useTheme } from '../theme.tsx';

export function Logo({ taille = 64, avecFond = true }: { taille?: number; avecFond?: boolean }) {
  const { mode } = useTheme();
  const rayon = 300;
  const circonference = 2 * Math.PI * rayon;
  const trou = circonference * 0.1; // 36° de vide, en haut à droite
  const centreX = 724;
  const centreY = 300;

  return (
    <Svg width={taille} height={taille} viewBox="0 0 1024 1024">
      {avecFond && (
        <Rect
          x="4"
          y="4"
          width="1016"
          height="1016"
          rx="212"
          fill="#16224A"
          stroke={mode === 'sombre' ? 'rgba(244, 239, 228, 0.28)' : 'transparent'}
          strokeWidth="8"
        />
      )}
      <G rotation={-27} origin="512, 512">
        <Circle
          cx="512"
          cy="512"
          r={rayon}
          fill="none"
          stroke="#F7F1E3"
          strokeWidth="92"
          strokeLinecap="round"
          strokeDasharray={`${circonference - trou} ${trou}`}
        />
      </G>
      <Rect
        x={centreX - 56}
        y={centreY - 150}
        width="112"
        height="300"
        rx="56"
        fill="#F2A93B"
        transform={`rotate(45 ${centreX} ${centreY})`}
      />
    </Svg>
  );
}
