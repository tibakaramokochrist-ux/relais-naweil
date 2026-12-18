// Les formules du contenu s'écrivent en LaTeX entre deux $ (correcteur/FORMULES.md).
// Sur le téléphone, on les écrit en caractères simples : $e^{3x}$ → e³ˣ, $\frac{3}{4}$ → 3/4.
// Même résultat que formules.lineaire() du correcteur.

const HAUT: Record<string, string> = {
  '0': '⁰', '1': '¹', '2': '²', '3': '³', '4': '⁴', '5': '⁵', '6': '⁶', '7': '⁷', '8': '⁸', '9': '⁹',
  '+': '⁺', '-': '⁻', '−': '⁻', '=': '⁼', '(': '⁽', ')': '⁾', n: 'ⁿ', i: 'ⁱ', x: 'ˣ', u: 'ᵘ', a: 'ᵃ', b: 'ᵇ', c: 'ᶜ', e: 'ᵉ', k: 'ᵏ', t: 'ᵗ',
};
const BAS: Record<string, string> = {
  '0': '₀', '1': '₁', '2': '₂', '3': '₃', '4': '₄', '5': '₅', '6': '₆', '7': '₇', '8': '₈', '9': '₉',
  '+': '₊', '-': '₋', '=': '₌', '(': '₍', ')': '₎', n: 'ₙ', a: 'ₐ', e: 'ₑ', x: 'ₓ', k: 'ₖ',
};
const SYMBOLES: Record<string, string> = {
  times: '×', div: '÷', cdot: '·', pm: '±', leq: '≤', geq: '≥', neq: '≠', approx: '≈', infty: '∞', to: '→',
  Rightarrow: '⇒', Leftrightarrow: '⇔', in: '∈', notin: '∉', subset: '⊂', cup: '∪', cap: '∩', pi: 'π', alpha: 'α',
  beta: 'β', gamma: 'γ', delta: 'δ', Delta: 'Δ', theta: 'θ', lambda: 'λ', mu: 'μ', sigma: 'σ', omega: 'ω', Omega: 'Ω',
  varphi: 'φ', circ: '∘', ldots: '…', left: '', right: '', ',': ' ', ';': ' ', '{': '{', '}': '}',
};
const ENSEMBLES: Record<string, string> = { R: 'ℝ', N: 'ℕ', Z: 'ℤ', Q: 'ℚ' };

function groupe(s: string, i: number): [string, number] {
  // Un argument : {…} (accolades imbriquées) ou un seul caractère.
  if (s[i] === '{') {
    let n = 1;
    let j = i + 1;
    while (j < s.length && n > 0) {
      if (s[j] === '{') n++;
      else if (s[j] === '}') n--;
      j++;
    }
    return [s.slice(i + 1, j - 1), j];
  }
  return [s[i] ?? '', i + 1];
}

const simple = (x: string) => /^[A-Za-z0-9.,]+$/.test(x);

function maths(s: string): string {
  let out = '';
  let i = 0;
  while (i < s.length) {
    const ch = s[i];
    if (ch === '^' || ch === '_') {
      const [g, j] = groupe(s, i + 1);
      const dedans = maths(g);
      const table = ch === '^' ? HAUT : BAS;
      out += dedans && [...dedans].every((c) => table[c]) ? [...dedans].map((c) => table[c]).join('') : `${ch}${dedans.length === 1 ? dedans : `(${dedans})`}`;
      i = j;
    } else if (ch === '\\') {
      const m = /^\\([A-Za-z]+|.)/.exec(s.slice(i));
      const nom = m ? m[1] : '';
      i += 1 + nom.length;
      if (nom === 'frac') {
        const [a, j] = groupe(s, i);
        const [b, k] = groupe(s, j);
        const x = maths(a), y = maths(b);
        out += (simple(x) ? x : `(${x})`) + '/' + (simple(y) ? y : `(${y})`);
        i = k;
      } else if (nom === 'sqrt') {
        const [a, j] = groupe(s, i);
        const x = maths(a);
        out += '√' + (simple(x) ? x : `(${x})`);
        i = j;
      } else if (nom === 'text') {
        const [a, j] = groupe(s, i);
        out += a;
        i = j;
      } else if (nom === 'mathbb') {
        const [a, j] = groupe(s, i);
        out += ENSEMBLES[a] ?? a;
        i = j;
      } else out += SYMBOLES[nom] ?? nom;
    } else if (ch === '{' || ch === '}') i++;
    else {
      out += ch;
      i++;
    }
  }
  return out;
}

/** Le texte sans LaTeX, en caractères simples. */
export function lineaire(texte: string): string {
  if (!texte || !texte.includes('$')) return texte ?? '';
  // Comme en LaTeX, plusieurs espaces dans une formule n'en font qu'un.
  return texte.split('$').map((morceau, k) => (k % 2 === 1 ? maths(morceau).replace(/ {2,}/g, ' ') : morceau)).join('');
}
