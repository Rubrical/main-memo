import { diff } from "./diff";

export function DiffText({ before, after }: { before: string; after: string }) {
  return (
    <p className="text">
      {diff(before, after).map((piece, index) => {
        if (piece.kind === "added") return <ins key={index}>{piece.text}</ins>;
        if (piece.kind === "removed") return <del key={index}>{piece.text}</del>;

        return piece.text;
      })}
    </p>
  );
}
