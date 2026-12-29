import { ApiError } from "../../api/ApiError";

export function requireSamePassword(password: string, confirmation: string) {
  if (password === confirmation) return;

  throw new ApiError(400, "validation", "As senhas não conferem.");
}
