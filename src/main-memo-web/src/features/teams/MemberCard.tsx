import { useMe } from "../../layout/useMe";
import { ActionForm } from "../../shared/ActionForm";
import { HiddenFields } from "../../shared/HiddenFields";
import type { TeamMember } from "../../types/team";

export function MemberCard({ member, canManage }: { member: TeamMember; canManage: boolean }) {
  const isMe = useMe().id === member.userId;
  const nextRole = member.role === "admin" ? "member" : "admin";

  return (
    <div className="card">
      <strong>{member.displayName}</strong>{" "}
      <small>
        {member.email} · {member.role === "admin" ? "admin" : "membro"}
      </small>
      <div className="row">
        {canManage && (
          <ActionForm>
            <HiddenFields values={{ intent: "role", userId: member.userId, role: nextRole }} />
            <button>{nextRole === "admin" ? "Tornar admin" : "Tornar membro"}</button>
          </ActionForm>
        )}
        {(canManage || isMe) && (
          <ActionForm confirm={isMe ? "Sair da equipe?" : `Remover ${member.displayName}?`}>
            <HiddenFields values={{ intent: "remove", userId: member.userId }} />
            <button className="danger">{isMe ? "Sair da equipe" : "Remover"}</button>
          </ActionForm>
        )}
      </div>
    </div>
  );
}
