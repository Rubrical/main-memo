export type Piece = { text: string; kind: "same" | "added" | "removed" };

/** Diferença por palavras (maior subsequência comum). Textos têm no máximo 2.000 caracteres. */
export function diff(before: string, after: string): Piece[] {
  const a = before.split(/(\s+)/), b = after.split(/(\s+)/);
  const lcs = Array.from({ length: a.length + 1 }, () => new Array<number>(b.length + 1).fill(0));
  for (let i = a.length - 1; i >= 0; i--)
    for (let j = b.length - 1; j >= 0; j--) lcs[i][j] = a[i] === b[j] ? lcs[i + 1][j + 1] + 1 : Math.max(lcs[i + 1][j], lcs[i][j + 1]);

  const out: Piece[] = [];
  let i = 0, j = 0;
  while (i < a.length || j < b.length) {
    if (i < a.length && j < b.length && a[i] === b[j]) { out.push({ text: a[i++], kind: "same" }); j++; }
    else if (j >= b.length || (i < a.length && lcs[i + 1][j] >= lcs[i][j + 1])) out.push({ text: a[i++], kind: "removed" });
    else out.push({ text: b[j++], kind: "added" });
  }
  return out;
}
