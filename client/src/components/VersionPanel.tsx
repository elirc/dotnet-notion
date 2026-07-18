import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { History, X } from 'lucide-react';
import { endpoints } from '../api/queries';

export function VersionPanel({ pageId, onClose }: { pageId: string; onClose: () => void }) {
  const queryClient = useQueryClient();
  const versions = useQuery({ queryKey: ['versions', pageId], queryFn: () => endpoints.versions(pageId) });
  const snapshot = useMutation({
    mutationFn: () => endpoints.createVersion(pageId, 'Manual snapshot'),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['versions', pageId] })
  });
  const restore = useMutation({
    mutationFn: (versionId: string) => endpoints.restoreVersion(pageId, versionId),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['versions', pageId] });
      await queryClient.invalidateQueries({ queryKey: ['page', pageId] });
    }
  });

  return (
    <aside className="right-rail">
      <div className="rail-title">
        <h2><History size={16} /> History</h2>
        <button title="Close history" onClick={onClose}><X size={16} /></button>
      </div>
      <button onClick={() => snapshot.mutate()} disabled={snapshot.isPending}>Create snapshot</button>
      {versions.isLoading && <div className="empty-state">Loading history...</div>}
      {versions.data?.length === 0 && <div className="empty-state">No snapshots yet.</div>}
      {versions.data?.map((version) => (
        <section className="version-row" key={version.id}>
          <strong>Version {version.version}</strong>
          <span>{new Date(version.createdAt).toLocaleString()}</span>
          <p>{version.reason}</p>
          <button onClick={() => restore.mutate(version.id)}>Restore</button>
        </section>
      ))}
    </aside>
  );
}
