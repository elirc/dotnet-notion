import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { FilePlus, LogOut, Search, Star } from 'lucide-react';
import { Navigate } from 'react-router-dom';
import { getAuth, setAuth } from '../api/client';
import { endpoints } from '../api/queries';
import { SidebarTree } from '../components/SidebarTree';
import { BlockEditor } from '../components/BlockEditor';
import { CommentsPanel } from '../components/CommentsPanel';
import { VersionPanel } from '../components/VersionPanel';

export default function App() {
  const auth = getAuth();
  const queryClient = useQueryClient();
  const [activeWorkspaceId, setActiveWorkspaceId] = useState<string>();
  const [activePageId, setActivePageId] = useState<string>();
  const [searchText, setSearchText] = useState('');
  const [versionsOpen, setVersionsOpen] = useState(false);

  const workspaces = useQuery({ queryKey: ['workspaces'], queryFn: endpoints.workspaces, enabled: !!auth });
  const workspaceId = activeWorkspaceId ?? workspaces.data?.[0]?.id;
  const tree = useQuery({ queryKey: ['tree', workspaceId], queryFn: () => endpoints.tree(workspaceId!), enabled: !!workspaceId });
  const search = useQuery({ queryKey: ['search', workspaceId, searchText], queryFn: () => endpoints.search(workspaceId!, searchText), enabled: !!workspaceId && searchText.length > 1 });

  const createPage = useMutation({
    mutationFn: () => endpoints.createPage({ workspaceId: workspaceId!, title: 'Untitled' }),
    onSuccess: async ({ id }) => {
      setActivePageId(id);
      await queryClient.invalidateQueries({ queryKey: ['tree', workspaceId] });
    }
  });

  const firstPageId = useMemo(() => tree.data?.[0]?.id, [tree.data]);
  const selectedPageId = activePageId ?? firstPageId;

  if (!auth) return <Navigate to="/login" replace />;

  return (
    <main className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-header">
          <strong>NetNotion</strong>
          <button title="Sign out" onClick={() => { setAuth(null); window.location.href = '/login'; }}><LogOut size={16} /></button>
        </div>
        <select value={workspaceId ?? ''} onChange={(event) => setActiveWorkspaceId(event.target.value)}>
          {workspaces.data?.map((workspace) => <option key={workspace.id} value={workspace.id}>{workspace.name}</option>)}
        </select>
        <button className="create-button" onClick={() => createPage.mutate()} disabled={!workspaceId || createPage.isPending}>
          <FilePlus size={16} /> New page
        </button>
        {tree.isLoading && <div className="empty-state">Loading pages...</div>}
        {tree.error && <div className="error-text">{tree.error.message}</div>}
        {tree.data?.length === 0 && <div className="empty-state">No pages yet.</div>}
        {tree.data && <SidebarTree pages={tree.data} activePageId={selectedPageId} onSelect={setActivePageId} />}
      </aside>

      <section className="main-pane">
        <header className="topbar">
          <div className="searchbox">
            <Search size={16} />
            <input value={searchText} onChange={(event) => setSearchText(event.target.value)} placeholder="Search readable pages" />
          </div>
          <button onClick={() => setVersionsOpen((value) => !value)} disabled={!selectedPageId}>History</button>
          <button title="Favorite current page"><Star size={16} /></button>
        </header>
        {search.data && searchText.length > 1 && (
          <div className="search-results">
            {search.data.items.length === 0 && <span>No readable matches.</span>}
            {search.data.items.map((item) => <button key={item.pageId} onClick={() => { setActivePageId(item.pageId); setSearchText(''); }}>{item.title}</button>)}
          </div>
        )}
        {selectedPageId ? (
          <BlockEditor pageId={selectedPageId} />
        ) : (
          <div className="screen-message">Create a page to start writing.</div>
        )}
      </section>

      {selectedPageId && versionsOpen ? <VersionPanel pageId={selectedPageId} onClose={() => setVersionsOpen(false)} /> : selectedPageId ? <CommentsPanel pageId={selectedPageId} /> : null}
    </main>
  );
}
