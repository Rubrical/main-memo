import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";

export function CreateJobForm() {
  return (
    <ActionForm className="card stack">
      <HiddenFields values={{ intent: "create" }} />
      <select name="kind" aria-label="Tipo">
        <option value="reminder">Lembrete</option>
        <option value="task">Pendência</option>
      </select>
      <input name="title" placeholder="Título" aria-label="Título" maxLength={200} required />
      <textarea name="body" placeholder="Detalhes (opcional)" aria-label="Detalhes" rows={2} />
      <div className="row">
        <label>
          Quando (lembrete) <input name="when" type="datetime-local" />
        </label>
        <select name="recurrence" aria-label="Repetição">
          <option value="none">Uma vez</option>
          <option value="daily">Diário</option>
          <option value="weekly">Semanal</option>
          <option value="monthly">Mensal</option>
          <option value="yearly">Anual</option>
        </select>
      </div>
      <button>Criar</button>
    </ActionForm>
  );
}
