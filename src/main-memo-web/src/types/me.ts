export type Workspace = {
  id: number;
  name: string;
  kind: "personal" | "team";
  role: Role;
};

export type Role = "admin" | "member";

export type Me = {
  id: number;
  email: string;
  displayName: string;
  timeZone: string;
  isAdmin: boolean;
  personalWorkspaceId: number;
  workspaces: Workspace[];
};
