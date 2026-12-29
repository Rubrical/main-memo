import type { RouteObject } from "react-router";
import { Failure } from "../../layout/Failure";
import { AcceptInvitationPage, acceptInvitationAction } from "./AcceptInvitationPage";
import { ConfirmEmailPage, confirmEmailAction } from "./ConfirmEmailPage";
import { ForgotPasswordPage, forgotPasswordAction } from "./ForgotPasswordPage";
import { LoginPage, loginAction } from "./LoginPage";
import { ResetPasswordPage, resetPasswordAction } from "./ResetPasswordPage";

/** Telas que funcionam sem sessão. */
export const authRoutes: RouteObject[] = [
  { path: "/entrar", element: <LoginPage />, action: loginAction },
  { path: "/esqueci-senha", element: <ForgotPasswordPage />, action: forgotPasswordAction },
  { path: "/redefinir-senha", element: <ResetPasswordPage />, action: resetPasswordAction },
  { path: "/aceitar-convite", element: <AcceptInvitationPage />, action: acceptInvitationAction },
  { path: "/confirmar-email", element: <ConfirmEmailPage />, action: confirmEmailAction },
].map((route) => ({ ...route, errorElement: <Failure /> }));
