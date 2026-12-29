import type { ReactNode } from "react";

export function AuthCard({ title, children }: { title: string; children: ReactNode }) {
  return (
    <main className="auth">
      <h1>Main Memo</h1>
      <h2>{title}</h2>
      {children}
    </main>
  );
}
