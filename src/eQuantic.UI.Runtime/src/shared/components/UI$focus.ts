import { VisualNode } from "../runtime-exports";
import { FocusNode } from "./FocusNode";
import { Focus } from "../focus-nodes";

export function UI$focus(child: VisualNode, focusNode: FocusNode | null = null, autofocus: boolean = false, onFocusChange: ((bool: boolean) => void) | null = null, canRequestFocus: boolean | null = null, skipTraversal: boolean | null = null, key: string | null = null) {
    return Object.assign(new Focus(child, focusNode, autofocus, onFocusChange, canRequestFocus, skipTraversal), { key: key });
}

