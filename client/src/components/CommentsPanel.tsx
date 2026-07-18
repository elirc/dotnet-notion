import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, MessageSquare } from 'lucide-react';
import { useState } from 'react';
import { endpoints } from '../api/queries';

export function CommentsPanel({ pageId }: { pageId: string }) {
  const queryClient = useQueryClient();
  const [body, setBody] = useState('');
  const comments = useQuery({ queryKey: ['comments', pageId], queryFn: () => endpoints.comments(pageId) });
  const create = useMutation({
    mutationFn: () => endpoints.createComment({ pageId, body }),
    onSuccess: async () => {
      setBody('');
      await queryClient.invalidateQueries({ queryKey: ['comments', pageId] });
    }
  });
  const resolve = useMutation({
    mutationFn: ({ threadId, resolved }: { threadId: string; resolved: boolean }) => endpoints.resolveComment(threadId, resolved),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['comments', pageId] })
  });

  return (
    <aside className="right-rail">
      <h2><MessageSquare size={16} /> Comments</h2>
      <form onSubmit={(event) => { event.preventDefault(); if (body.trim()) create.mutate(); }}>
        <textarea value={body} onChange={(event) => setBody(event.target.value)} placeholder="Add a page comment or @mention someone" />
        <button disabled={!body.trim() || create.isPending}>Comment</button>
      </form>
      {comments.isLoading && <div className="empty-state">Loading comments...</div>}
      {comments.data?.length === 0 && <div className="empty-state">No comments yet.</div>}
      {comments.data?.map((thread) => (
        <section className={thread.isResolved ? 'comment-thread resolved' : 'comment-thread'} key={thread.id}>
          {thread.comments.map((comment) => <p key={comment.id}>{comment.body}</p>)}
          <button onClick={() => resolve.mutate({ threadId: thread.id, resolved: !thread.isResolved })}>
            <CheckCircle2 size={14} /> {thread.isResolved ? 'Reopen' : 'Resolve'}
          </button>
        </section>
      ))}
    </aside>
  );
}
