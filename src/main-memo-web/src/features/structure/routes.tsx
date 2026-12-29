import { memoryRoutes } from "../memories/routes";
import { Failure } from "../../layout/Failure";
import { StructurePage, structureAction } from "./StructurePage";
import { WorkspaceLayout, workspaceLoader } from "./WorkspaceLayout";

export const workspaceRoute = {
  id: "workspace",
  path: "workspaces/:workspaceId",
  element: <WorkspaceLayout />,
  loader: workspaceLoader,
  children: [
    {
      errorElement: <Failure />,
      children: [
        { index: true, element: <StructurePage />, action: structureAction },
        ...memoryRoutes,
      ],
    },
  ],
};
