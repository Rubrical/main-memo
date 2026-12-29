import { Link, Outlet } from "react-router";
import { LogoutButton } from "./LogoutButton";
import { useMe } from "./useMe";
import { WorkspaceSwitcher } from "./WorkspaceSwitcher";

export function Shell() {
  const me = useMe();

  return (
    <>
      <header>
        <Link to="/">Main Memo</Link>
        <WorkspaceSwitcher />
        <Link to="/equipes">Equipes</Link>
        <Link to="/jobs">Jobs</Link>
        <Link to="/clientes">Clientes</Link>
        {me.isAdmin && <Link to="/usuarios">Usuários</Link>}
        <Link to="/conta">{me.displayName}</Link>
        <LogoutButton />
      </header>
      <main>
        <Outlet />
      </main>
    </>
  );
}
