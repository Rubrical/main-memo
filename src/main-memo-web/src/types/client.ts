export type Client = {
  id: number;
  name: string;
  transport: "header" | "url";
  tokenPrefix: string;
  permissions: string[];
  status: "active" | "blocked" | "revoked";
  boundClientName?: string;
  blockedReason?: string;
  lastUsedAt?: string;
};
