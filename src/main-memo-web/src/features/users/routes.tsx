import { UsersPage, usersAction, usersLoader } from "./UsersPage";

export const userRoutes = [
  { path: "usuarios", element: <UsersPage />, loader: usersLoader, action: usersAction },
];
