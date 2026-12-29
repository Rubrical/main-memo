import { useLoaderData } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import type { User } from "../../types/user";
import { InviteUserForm } from "./InviteUserForm";
import { UserCard } from "./UserCard";

export const usersLoader = () => api<User[]>("/users");

export const usersAction = action(({ intent, id, email, isAdmin }) => {
  switch (intent) {
    case "invite":
      return send("POST", "/users", { email, isAdmin: isAdmin === "on" });

    case "promote":
    case "demote":
      return send("PUT", `/users/${id}/admin`, { isAdmin: intent === "promote" });

    default:
      return send("POST", `/users/${id}/${intent}`);
  }
});

export function UsersPage() {
  const users = useLoaderData<typeof usersLoader>();

  return (
    <div className="content">
      <h2>Usuários</h2>
      <InviteUserForm key={users.length} />
      {users.map((user) => (
        <UserCard key={user.id} user={user} />
      ))}
    </div>
  );
}
