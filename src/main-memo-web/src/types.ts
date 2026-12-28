export type Workspace = { id: number; name: string; kind: string; role: string };
export type Me = { personalWorkspaceId: number; workspaces: Workspace[] };

export type Node = { id: number; name: string; description?: string; memories: number };
export type Topic = Node & { subtopics: Node[] };
export type Area = Node & { topics: Topic[] };
export type Index = { workspaceId: number; areas: Area[] };

export type Link = { sourceId: number; targetId: number; kind: "part" | "continuation"; position: number };
export type Place = { workspace: Ref; area: Ref; topic: Ref; subtopic: Ref };
export type Ref = { id: number; name: string };
export type SubtopicPage = {
  place: Place;
  memories: { id: number; content: string; external: boolean; version: number; links: Link[] }[];
  nextCursor?: number;
};

export type Preview = { id: number; content: string };
export type Related = { id: number; kind: Link["kind"]; fromId: number; depth: number; content: string };
export type Memory = {
  place: Place;
  memory: { id: number; content: string; external: boolean; version: number; updatedAt: string; updatedBy: string; updatedVia?: string };
  related: Related[];
  partOf: Preview[];
  continues?: Preview;
  truncated: boolean;
};

export type History = {
  id: number;
  versions: { version: number; content: string; external: boolean; writtenAt: string; writtenBy: string; writtenVia?: string }[];
  events: { action: string; version?: number; relatedId?: number; actor?: string; client?: string; at: string }[];
};

export type Hit = { id: number; area: string; topic: string; subtopic: string; content: string };
export type Search = { results: Hit[] };
export type TrashItem = { id: number; content: string; deletedAt: string; deletedBy: string; purgeAt: string };

export type Client = {
  id: number; name: string; transport: string; tokenPrefix: string; permissions: string[];
  status: string; boundClientName?: string; blockedReason?: string; lastUsedAt?: string;
};

export type Job = {
  id: number; kind: "reminder" | "task"; title: string; body?: string; status: string;
  dueText?: string; recurrence: string; version: number; result?: string; lastError?: string;
};
