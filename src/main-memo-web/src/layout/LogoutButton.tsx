import { useNavigate } from "react-router";
import { send } from "../api/client";

export function LogoutButton() {
  const navigate = useNavigate();

  async function logout() {
    await send("POST", "/auth/logout");
    navigate("/entrar");
  }

  return (
    <button type="button" onClick={logout}>
      Sair
    </button>
  );
}
