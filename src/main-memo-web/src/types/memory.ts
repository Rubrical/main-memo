export type LinkKind = "part" | "continuation";

export type MemoryLink = {
  sourceId: number;
  targetId: number;
  kind: LinkKind;
  position: number;
};

export type Ref = { id: number; name: string };

export type Place = {
  workspace: Ref;
  area: Ref;
  topic: Ref;
  subtopic: Ref;
};

export type ListedMemory = {
  id: number;
  content: string;
  external: boolean;
  version: number;
  links: MemoryLink[];
};

export type SubtopicPage = {
  place: Place;
  memories: ListedMemory[];
  nextCursor?: number;
};

export type Preview = { id: number; content: string };

export type Related = {
  id: number;
  kind: LinkKind;
  fromId: number;
  depth: number;
  content: string;
};

export type MemoryDetails = {
  id: number;
  content: string;
  external: boolean;
  version: number;
  updatedAt: string;
  updatedBy: string;
  updatedVia?: string;
};

export type ReadResult = {
  place: Place;
  memory: MemoryDetails;
  related: Related[];
  partOf: Preview[];
  continues?: Preview;
  truncated: boolean;
};

export type Version = {
  version: number;
  content: string;
  external: boolean;
  writtenAt: string;
  writtenBy: string;
  writtenVia?: string;
};

export type HistoryEvent = {
  action: string;
  version?: number;
  relatedId?: number;
  actor?: string;
  client?: string;
  at: string;
};

export type History = {
  id: number;
  versions: Version[];
  events: HistoryEvent[];
};

export type SearchHit = {
  id: number;
  area: string;
  topic: string;
  subtopic: string;
  content: string;
};

export type SearchResult = { results: SearchHit[] };

export type TrashItem = {
  id: number;
  content: string;
  deletedAt: string;
  deletedBy: string;
  purgeAt: string;
};
