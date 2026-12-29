import { send } from "../../api/client";
import { action } from "../../shared/action";
import { requireSamePassword } from "../auth/requireSamePassword";
import { EmailForm } from "./EmailForm";
import { PasswordForm } from "./PasswordForm";
import { ProfileForm } from "./ProfileForm";

export const accountAction = action((form) => {
  switch (form.intent) {
    case "profile":
      return send("PUT", "/account/profile", {
        displayName: form.displayName,
        timeZone: form.timeZone,
      });

    case "password":
      requireSamePassword(form.password, form.confirmation);
      return send("POST", "/account/password", {
        currentPassword: form.currentPassword,
        newPassword: form.password,
      });

    default:
      return send("POST", "/account/email", {
        newEmail: form.newEmail,
        password: form.currentPassword,
      });
  }
});

export function AccountPage() {
  return (
    <div className="content">
      <h2>Sua conta</h2>
      <ProfileForm />
      <PasswordForm />
      <EmailForm />
    </div>
  );
}
