export type Piece = {
  text: string;
  kind: "same" | "added" | "removed";
};

/** Diferença por palavras. Os textos têm no máximo 2.000 caracteres. */
export function diff(before: string, after: string): Piece[] {
  const oldWords = before.split(/(\s+)/);
  const newWords = after.split(/(\s+)/);
  const common = commonLengths(oldWords, newWords);

  const pieces: Piece[] = [];
  let i = 0;
  let j = 0;

  while (i < oldWords.length || j < newWords.length) {
    const hasBoth = i < oldWords.length && j < newWords.length;

    if (hasBoth && oldWords[i] === newWords[j]) {
      pieces.push({ text: oldWords[i++], kind: "same" });
      j++;
    } else if (j >= newWords.length || (hasBoth && common[i + 1][j] >= common[i][j + 1])) {
      pieces.push({ text: oldWords[i++], kind: "removed" });
    } else {
      pieces.push({ text: newWords[j++], kind: "added" });
    }
  }

  return pieces;
}

/** common[i][j]: tamanho da maior subsequência comum a partir das posições i e j. */
function commonLengths(a: string[], b: string[]) {
  const table = Array.from({ length: a.length + 1 }, () => new Array<number>(b.length + 1).fill(0));

  for (let i = a.length - 1; i >= 0; i--) {
    for (let j = b.length - 1; j >= 0; j--) {
      table[i][j] =
        a[i] === b[j] ? table[i + 1][j + 1] + 1 : Math.max(table[i + 1][j], table[i][j + 1]);
    }
  }

  return table;
}
