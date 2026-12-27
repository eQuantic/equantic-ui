import { $PressableRoleValue, Pressable, TreePlace, VisualNode } from "../runtime-exports";

export function UI$pressable(child: VisualNode, onPressed: (() => void) | null = null, label: string | null = null, selected: boolean | null = null, disabled: boolean = false, expanded: boolean | null = null, role: $PressableRoleValue = 'button', canRequestFocus: boolean = true, mixed: boolean = false, treePlace: TreePlace | null = null, key: string | null = null) {
    return new Pressable(child, onPressed, label, selected, disabled, expanded, role, canRequestFocus, mixed, treePlace, { key: key });
}

