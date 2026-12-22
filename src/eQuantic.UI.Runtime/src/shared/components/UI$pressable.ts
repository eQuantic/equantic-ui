import { $PressableRoleValue, Pressable, VisualNode } from "../runtime-exports";

export function UI$pressable(child: VisualNode, onPressed: (() => void) | null = null, label: string | null = null, selected: boolean | null = null, disabled: boolean = false, expanded: boolean | null = null, role: $PressableRoleValue = 'button', canRequestFocus: boolean = true, key: string | null = null) {
    return new Pressable(child, onPressed, { label: label, selected: selected, disabled: disabled, expanded: expanded, role: role, canRequestFocus: canRequestFocus, key: key });
}

