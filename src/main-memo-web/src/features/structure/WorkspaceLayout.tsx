import { Outlet, type LoaderFunctionArgs } from "react-router";
import { api } from "../../api/client";
import type { WorkspaceIndex } from "../../types/structure";
import { Sidebar } from "./Sidebar";

export const workspaceLoader = ({ params }: LoaderFunctionArgs) =>
  api<WorkspaceIndex>(`/workspaces/${params.workspaceId}/index`);

export function WorkspaceLayout() {
  return (
    <div className="columns">
      <Sidebar />
      <section className="content">
        <Outlet />
      </section>
    </div>
  );
}
