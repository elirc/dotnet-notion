import { api } from './client';
import type { AuthResponse, CommentThread, Page, PageTreeItem, PageVersion, SearchResult, Workspace } from './types';

export const endpoints = {
  login: (body: { email: string; password: string }) => api<AuthResponse>('/auth/login', { method: 'POST', body: JSON.stringify(body) }),
  register: (body: { email: string; displayName: string; password: string }) => api<AuthResponse>('/auth/register', { method: 'POST', body: JSON.stringify(body) }),
  workspaces: () => api<Workspace[]>('/workspaces'),
  createWorkspace: (name: string) => api<{ id: string }>('/workspaces', { method: 'POST', body: JSON.stringify({ name }) }),
  tree: (workspaceId: string) => api<PageTreeItem[]>(`/workspaces/${workspaceId}/tree`),
  page: (pageId: string) => api<Page>(`/pages/${pageId}`),
  createPage: (body: { workspaceId: string; parentPageId?: string | null; title: string }) => api<{ id: string }>('/pages', { method: 'POST', body: JSON.stringify(body) }),
  renamePage: (pageId: string, title: string) => api<void>(`/pages/${pageId}/title`, { method: 'PATCH', body: JSON.stringify({ pageId, title }) }),
  batchBlocks: (body: unknown) => api<{ pageVersion: number; hadConflicts: boolean; changedBlockIds: string[] }>('/blocks/batch', { method: 'POST', body: JSON.stringify(body) }),
  comments: (pageId: string) => api<CommentThread[]>(`/comments/page/${pageId}`),
  createComment: (body: { pageId: string; blockId?: string | null; selectedText?: string | null; body: string }) => api<string>('/comments/threads', { method: 'POST', body: JSON.stringify(body) }),
  resolveComment: (threadId: string, resolved: boolean) => api<void>(`/comments/threads/${threadId}/resolution`, { method: 'PATCH', body: JSON.stringify({ threadId, resolved }) }),
  search: (workspaceId: string, query: string) => api<{ items: SearchResult[] }>(`/search?workspaceId=${workspaceId}&query=${encodeURIComponent(query)}`),
  versions: (pageId: string) => api<PageVersion[]>(`/pages/${pageId}/versions`),
  createVersion: (pageId: string, reason: string) => api<string>(`/pages/${pageId}/versions`, { method: 'POST', body: JSON.stringify({ pageId, reason }) }),
  restoreVersion: (pageId: string, versionId: string) => api<void>(`/pages/${pageId}/versions/${versionId}/restore`, { method: 'POST' })
};
