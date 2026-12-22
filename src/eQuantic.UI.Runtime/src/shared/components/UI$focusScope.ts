import { $TraversalEdgeBehaviorValue, VisualNode } from "../runtime-exports";
import { FocusScopeNode } from "./FocusScopeNode";
import { FocusScope } from "../focus-nodes";

export function UI$focusScope(child: VisualNode, node: FocusScopeNode | null = null, autofocus: boolean = false, onFocusChange: ((bool: boolean) => void) | null = null, traversalEdgeBehavior: $TraversalEdgeBehaviorValue | null = null, key: string | null = null) {
    return Object.assign(new FocusScope(child, node, autofocus, onFocusChange, traversalEdgeBehavior), { key: key });
}

