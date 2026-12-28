import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, Link, Outlet, redirect, useRouteError } from "react-router";
import { RouterProvider } from "react-router/dom";
import { api } from "./api";
import { ClientsPage, clientsAction, loader as clientsLoader } from "./routes/clients";
import { HistoryPage, loader as historyLoader, revertAction } from "./routes/history";
import { JobsPage, jobsAction, loader as jobsLoader } from "./routes/jobs";
import { MemoryPage, loader as memoryLoader, memoryAction } from "./routes/memory";
import { SearchPage, loader as searchLoader } from "./routes/search";
import { Subtopic, createAction, loader as subtopicLoader } from "./routes/subtopic";
import { TrashPage, loader as trashLoader, trashAction } from "./routes/trash";
import { Layout, Structure, loader as workspaceLoader, structureAction } from "./routes/workspace";
import type { Me } from "./types";
import "./styles.css";

function Shell() {
  return (
    <>
      <header><Link to="/">Main Memo</Link><Link to="/jobs">Jobs</Link><Link to="/clientes">Clientes</Link></header>
      <main><Outlet /></main>
    </>
  );
}

function Failure() {
  const error = useRouteError();
  return <p className="error" role="alert">{error instanceof Error ? error.message : "Algo falhou."} <a href="/">Voltar ao início</a></p>;
}

const router = createBrowserRouter([
  {
    path: "/",
    element: <Shell />,
    errorElement: <Failure />,
    HydrateFallback: () => <p>Carregando…</p>,
    children: [
      { index: true, loader: async () => redirect(`/workspaces/${(await api<Me>("/me")).personalWorkspaceId}`) },
      { path: "clientes", element: <ClientsPage />, loader: clientsLoader, action: clientsAction, errorElement: <Failure /> },
      { path: "jobs", element: <JobsPage />, loader: jobsLoader, action: jobsAction, errorElement: <Failure /> },
      {
        id: "workspace",
        path: "workspaces/:workspaceId",
        element: <Layout />,
        loader: workspaceLoader,
        children: [
          {
            errorElement: <Failure />,
            children: [
              { index: true, element: <Structure />, action: structureAction },
              { path: "subtopicos/:subtopicId", element: <Subtopic />, loader: subtopicLoader, action: createAction },
              { path: "memorias/:memoryId", element: <MemoryPage />, loader: memoryLoader, action: memoryAction },
              { path: "memorias/:memoryId/historico", element: <HistoryPage />, loader: historyLoader, action: revertAction },
              { path: "busca", element: <SearchPage />, loader: searchLoader },
              { path: "lixeira", element: <TrashPage />, loader: trashLoader, action: trashAction },
            ],
          },
        ],
      },
    ],
  },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <RouterProvider router={router} />
  </StrictMode>,
);
