import { TeamInvitationPage, teamInvitationAction } from "./TeamInvitationPage";
import { TeamPage, teamAction, teamLoader } from "./TeamPage";
import { TeamsPage, teamsAction } from "./TeamsPage";

export const teamRoutes = [
  { path: "equipes", element: <TeamsPage />, action: teamsAction },
  { path: "equipes/:teamId", element: <TeamPage />, loader: teamLoader, action: teamAction },
  { path: "convite-equipe", element: <TeamInvitationPage />, action: teamInvitationAction },
];
