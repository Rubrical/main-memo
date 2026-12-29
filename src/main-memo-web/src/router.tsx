import { createBrowserRouter, redirect } from "react-router";
import { api } from "./api/client";
import { accountRoutes } from "./features/account/routes";
import { authRoutes } from "./features/auth/routes";
import { clientRoutes } from "./features/clients/routes";
import { jobRoutes } from "./features/jobs/routes";
import { workspaceRoute } from "./features/structure/routes";
import { teamRoutes } from "./features/teams/routes";
import { userRoutes } from "./features/users/routes";
import { Failure } from "./layout/Failure";
import { Shell } from "./layout/Shell";
import type { Me } from "./types/me";

async function redirectHome() {
  const me = await api<Me>("/me");
  return redirect(`/workspaces/${me.personalWorkspaceId}`);
}

const signedInRoutes = [
  { index: true, loader: redirectHome },
  ...accountRoutes,
  ...userRoutes,
  ...teamRoutes,
  ...clientRoutes,
  ...jobRoutes,
  workspaceRoute,
];

export const router = createBrowserRouter([
  ...authRoutes,
  {
    id: "shell",
    path: "/",
    element: <Shell />,
    loader: () => api<Me>("/me"),
    errorElement: <Failure />,
    HydrateFallback: () => <p>Carregando…</p>,
    children: [{ errorElement: <Failure />, children: signedInRoutes }],
  },
]);
