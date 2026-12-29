import { ClientsPage, clientsAction, clientsLoader } from "./ClientsPage";

export const clientRoutes = [
  { path: "clientes", element: <ClientsPage />, loader: clientsLoader, action: clientsAction },
];
