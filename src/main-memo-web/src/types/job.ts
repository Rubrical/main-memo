export type Job = {
  id: number;
  kind: "reminder" | "task";
  title: string;
  body?: string;
  status: string;
  dueText?: string;
  recurrence: string;
  version: number;
  result?: string;
  lastError?: string;
};
