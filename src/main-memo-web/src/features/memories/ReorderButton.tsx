import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

type Props = {
  ids: number[];
  id: number;
  step: -1 | 1;
  label: string;
};

/** Troca a parte de lugar com a vizinha. Não aparece quando não há vizinha. */
export function ReorderButton({ ids, id, step, label }: Props) {
  const from = ids.indexOf(id);
  const to = from + step;
  if (from < 0 || to < 0 || to >= ids.length) return null;

  const order = [...ids];
  [order[from], order[to]] = [order[to], order[from]];

  return (
    <ActionForm>
      <HiddenFields values={{ order: order.join(",") }} />
      <button name="intent" value="order">
        {label}
      </button>
    </ActionForm>
  );
}
