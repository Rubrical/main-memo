export type TreeNode = {
  id: number;
  name: string;
  description?: string;
  memories: number;
};

export type Topic = TreeNode & { subtopics: TreeNode[] };

export type Area = TreeNode & { topics: Topic[] };

export type WorkspaceIndex = {
  workspaceId: number;
  areas: Area[];
};
