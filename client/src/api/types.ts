export type WorkspaceRole = 'Guest' | 'Member' | 'Admin' | 'Owner';
export type PageAccess = 'None' | 'View' | 'Comment' | 'Edit' | 'FullAccess';
export type BlockType = 'Paragraph' | 'Heading' | 'BulletedList' | 'NumberedList' | 'Todo' | 'Toggle' | 'Code' | 'Image';

export type AuthResponse = {
  userId: string;
  email: string;
  displayName: string;
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
};

export type Workspace = {
  id: string;
  name: string;
  role: WorkspaceRole;
};

export type PageTreeItem = {
  id: string;
  parentPageId?: string | null;
  title: string;
  sortKey: string;
  isFavorite: boolean;
  children: PageTreeItem[];
};

export type Block = {
  id: string;
  parentBlockId?: string | null;
  type: BlockType;
  content: { text?: string; checked?: boolean; language?: string; url?: string };
  sortKey: string;
  version: number;
};

export type Page = {
  id: string;
  workspaceId: string;
  parentPageId?: string | null;
  title: string;
  version: number;
  access: PageAccess;
  blocks: Block[];
};

export type CommentThread = {
  id: string;
  pageId: string;
  blockId?: string | null;
  selectedText?: string | null;
  isResolved: boolean;
  comments: { id: string; authorId: string; body: string; createdAt: string }[];
};

export type PageVersion = {
  id: string;
  version: number;
  createdAt: string;
  reason: string;
  snapshot: unknown;
};

export type SearchResult = {
  pageId: string;
  title: string;
  snippet: string;
  rank: number;
};
