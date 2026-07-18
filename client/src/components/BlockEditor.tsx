import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Clock3, MessageSquarePlus, Plus } from 'lucide-react';
import { endpoints } from '../api/queries';
import type { Block, BlockType } from '../api/types';

type SaveState = 'saved' | 'saving' | 'conflict' | 'error';

export function BlockEditor({ pageId }: { pageId: string }) {
  const queryClient = useQueryClient();
  const page = useQuery({ queryKey: ['page', pageId], queryFn: () => endpoints.page(pageId) });
  const [draftBlocks, setDraftBlocks] = useState<Block[]>([]);
  const [saveState, setSaveState] = useState<SaveState>('saved');

  useEffect(() => {
    if (page.data) setDraftBlocks(page.data.blocks);
  }, [page.data]);

  const roots = useMemo(() => toTree(draftBlocks, null), [draftBlocks]);
  const save = useMutation({
    mutationFn: endpoints.batchBlocks,
    onMutate: () => setSaveState('saving'),
    onSuccess: async (result) => {
      setSaveState(result.hadConflicts ? 'conflict' : 'saved');
      await queryClient.invalidateQueries({ queryKey: ['page', pageId] });
    },
    onError: () => setSaveState('error')
  });

  const updateBlock = (block: Block, text: string) => {
    const next = draftBlocks.map((item) => item.id === block.id ? { ...item, content: { ...item.content, text } } : item);
    setDraftBlocks(next);
    window.clearTimeout((updateBlock as unknown as { timer?: number }).timer);
    (updateBlock as unknown as { timer?: number }).timer = window.setTimeout(() => {
      save.mutate({
        pageId,
        clientPageVersion: page.data?.version ?? 0,
        idempotencyKey: crypto.randomUUID(),
        mutations: [{
          operation: 'update',
          blockId: block.id,
          type: block.type,
          content: { ...block.content, text },
          expectedVersion: block.version
        }]
      });
    }, 650);
  };

  const createBlock = (type: BlockType = 'Paragraph') => {
    save.mutate({
      pageId,
      clientPageVersion: page.data?.version ?? 0,
      idempotencyKey: crypto.randomUUID(),
      mutations: [{
        operation: 'create',
        parentBlockId: null,
        type,
        content: { text: type === 'Todo' ? 'New task' : '' },
        sortKey: crypto.randomUUID().replaceAll('-', '').slice(0, 12)
      }]
    });
  };

  if (page.isLoading) return <div className="screen-message">Loading page...</div>;
  if (page.error) return <div className="screen-message error-text">{page.error.message}</div>;
  if (!page.data) return <div className="screen-message">Page not found.</div>;

  return (
    <article className="editor">
      <div className="editor-title">
        <h1>{page.data.title}</h1>
        <span className={`save-status ${saveState}`}><Clock3 size={14} /> {statusText(saveState)}</span>
      </div>
      <div className="blocks">
        {roots.length === 0 && <button className="empty-block" onClick={() => createBlock()}><Plus size={16} /> Add your first block</button>}
        {roots.map((block) => <BlockRow key={block.id} block={block} onChange={updateBlock} onCreate={createBlock} />)}
      </div>
    </article>
  );
}

function BlockRow({ block, onChange, onCreate }: { block: BlockNode; onChange: (block: Block, text: string) => void; onCreate: (type?: BlockType) => void }) {
  const className = `block-row ${block.type.toLowerCase()}`;
  return (
    <div>
      <div className={className}>
        <button className="icon-button" title="Add block" onClick={() => onCreate()}><Plus size={14} /></button>
        <BlockInput block={block} onChange={onChange} onSlash={onCreate} />
        <button className="icon-button" title="Comment on block"><MessageSquarePlus size={14} /></button>
      </div>
      {block.children.length > 0 && <div className="block-children">{block.children.map((child) => <BlockRow key={child.id} block={child} onChange={onChange} onCreate={onCreate} />)}</div>}
    </div>
  );
}

function BlockInput({ block, onChange, onSlash }: { block: Block; onChange: (block: Block, text: string) => void; onSlash: (type?: BlockType) => void }) {
  const text = block.content.text ?? '';
  if (block.type === 'Todo') {
    return <label className="todo-input"><input type="checkbox" checked={!!block.content.checked} readOnly /><input value={text} onChange={(event) => onChange(block, event.target.value)} /></label>;
  }
  if (block.type === 'Code') {
    return <textarea value={text} onChange={(event) => onChange(block, event.target.value)} />;
  }
  const tag = block.type === 'Heading' ? 'h2' : 'p';
  return (
    <input
      className={tag}
      value={text}
      placeholder="Type / for blocks"
      onChange={(event) => {
        const value = event.target.value;
        if (value === '/todo') onSlash('Todo');
        else if (value === '/code') onSlash('Code');
        else if (value === '/heading') onSlash('Heading');
        else onChange(block, value);
      }}
    />
  );
}

type BlockNode = Block & { children: BlockNode[] };

function toTree(blocks: Block[], parentBlockId: string | null): BlockNode[] {
  return blocks
    .filter((block) => (block.parentBlockId ?? null) === parentBlockId)
    .sort((a, b) => a.sortKey.localeCompare(b.sortKey))
    .map((block) => ({ ...block, children: toTree(blocks, block.id) }));
}

function statusText(state: SaveState) {
  if (state === 'saving') return 'Saving';
  if (state === 'conflict') return 'Saved with newer remote changes';
  if (state === 'error') return 'Save failed';
  return 'Saved';
}
