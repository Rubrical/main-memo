import type { Role } from "./me";

export type TeamMember = {
  userId: number;
  displayName: string;
  email: string;
  role: Role;
};

export type PendingInvite = {
  id: number;
  email: string;
  role: Role;
  expiresAt: string;
};

export type Team = {
  id: number;
  name: string;
  myRole: Role;
  members: TeamMember[];
  invitations: PendingInvite[];
};
