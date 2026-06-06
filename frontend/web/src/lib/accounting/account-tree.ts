import type { AccountListItem } from "@/lib/api/accounting";

export type AccountTreeNode = AccountListItem & {
  children: AccountTreeNode[];
  depth: number;
};

export function buildAccountTree(accounts: AccountListItem[]): AccountTreeNode[] {
  const byId = new Map<number, AccountTreeNode>();
  for (const a of accounts) {
    byId.set(a.id, { ...a, children: [], depth: 0 });
  }

  const roots: AccountTreeNode[] = [];
  for (const node of byId.values()) {
    if (node.parentId && byId.has(node.parentId)) {
      byId.get(node.parentId)!.children.push(node);
    } else {
      roots.push(node);
    }
  }

  const sortNodes = (nodes: AccountTreeNode[], depth: number) => {
    nodes.sort((a, b) => a.accountCode.localeCompare(b.accountCode));
    for (const n of nodes) {
      n.depth = depth;
      sortNodes(n.children, depth + 1);
    }
  };
  sortNodes(roots, 0);
  return roots;
}

/** تسطيح الشجرة للعرض في جدول مع مسافة بادئة */
export function flattenAccountTree(nodes: AccountTreeNode[]): AccountTreeNode[] {
  const out: AccountTreeNode[] = [];
  const walk = (list: AccountTreeNode[]) => {
    for (const n of list) {
      out.push(n);
      if (n.children.length) walk(n.children);
    }
  };
  walk(nodes);
  return out;
}
