import { ChevronRight, FileText } from 'lucide-react';
import type { PageTreeItem } from '../api/types';

type Props = {
  pages: PageTreeItem[];
  activePageId?: string;
  onSelect: (pageId: string) => void;
  level?: number;
};

export function SidebarTree({ pages, activePageId, onSelect, level = 0 }: Props) {
  return (
    <nav className="page-tree" aria-label={level === 0 ? 'Pages' : undefined}>
      {pages.map((page) => (
        <div key={page.id}>
          <button
            className={page.id === activePageId ? 'tree-row active' : 'tree-row'}
            style={{ paddingLeft: 10 + level * 14 }}
            onClick={() => onSelect(page.id)}
          >
            {page.children.length > 0 ? <ChevronRight size={14} /> : <FileText size={14} />}
            <span>{page.title}</span>
          </button>
          {page.children.length > 0 && <SidebarTree pages={page.children} activePageId={activePageId} onSelect={onSelect} level={level + 1} />}
        </div>
      ))}
    </nav>
  );
}
