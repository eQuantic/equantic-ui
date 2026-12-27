import { ContextRequest, ContextTarget, VisualNode } from "../runtime-exports";

export function UI$contextTarget(child: VisualNode, onRequested: (contextRequest: ContextRequest) => void, enabled: boolean = true, key: string | null = null) {
    return new ContextTarget(child, onRequested, { enabled: enabled, key: key });
}

