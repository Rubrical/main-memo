import { useLoaderData } from "react-router";
import { api, send } from "../../api/client";
import { action } from "../../shared/action";
import type { Client } from "../../types/client";
import { ClientCard } from "./ClientCard";
import { CreateClientForm } from "./CreateClientForm";

export const clientsLoader = () => api<Client[]>("/clients");

export const clientsAction = action(({ intent, id, name, transport }) => {
  if (intent === "create") return send("POST", "/clients", { name, transport });

  return send("POST", `/clients/${id}/${intent}`);
});

export function ClientsPage() {
  const clients = useLoaderData<typeof clientsLoader>();

  return (
    <div className="content">
      <h2>Clientes</h2>
      <CreateClientForm />
      {clients.map((client) => (
        <ClientCard key={client.id} client={client} />
      ))}
    </div>
  );
}
