import { ListTheme, SizeValue, VisualNode } from "../runtime-exports";
import { MenuItem } from "./MenuItem";
import { TreeEditRequest } from "./TreeEditRequest";
import { TreeMove } from "./TreeMove";
import { TreeNode } from "./TreeNode";
import { TreeReloadRequest } from "./TreeReloadRequest";
import { TreeRowState } from "./TreeRowState";
import { TreeView } from "./TreeView";

export function UI$treeView(roots: TreeNode[], selectedKey: string | null = null, onPressed: ((treeNode: TreeNode) => void) | null = null, style: ListTheme | null = null, loadChildren: ((value: TreeNode) => TreeNode[]) | null = null, onToggled: ((arg1: TreeNode, arg2: boolean) => void) | null = null, expandedKeys: string[] | null = null, revealPath: string[] | null = null, label: string = '', height: SizeValue | null = null, rowBuilder: ((value: TreeRowState) => VisualNode) | null = null, onRenamed: ((arg1: TreeNode, arg2: string) => void) | null = null, onCreated: ((arg1: TreeNode, arg2: string) => void) | null = null, edit: TreeEditRequest | null = null, reload: TreeReloadRequest | null = null, busyKeys: string[] | null = null, menuBuilder: ((value: TreeNode) => MenuItem[]) | null = null, onMenuSelect: ((arg1: TreeNode, arg2: number) => void) | null = null, onMoved: ((value: TreeMove) => void) | null = null, canMove: ((value: TreeMove) => boolean) | null = null, width: SizeValue | null = null, key: string | null = null) {
    return new TreeView(roots, selectedKey, onPressed, style, loadChildren, onToggled, expandedKeys, revealPath, label, height, rowBuilder, onRenamed, onCreated, edit, reload, busyKeys, menuBuilder, onMenuSelect, onMoved, canMove, width, { key: key });
}

