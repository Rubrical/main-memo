import { useRouteLoaderData } from "react-router";
import type { WorkspaceIndex } from "../../types/structure";

export function useWorkspaceIndex() {
  return useRouteLoaderData("workspace") as WorkspaceIndex;
}
