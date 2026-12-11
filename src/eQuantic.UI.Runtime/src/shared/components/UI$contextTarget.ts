import { ContextRequest, ContextTarget, VisualNode } from "../runtime-exports";

export function UI$contextTarget(child: VisualNode, onRequested: (contextRequest: ContextRequest) => void, enabled: boolean = true) {
    return new ContextTarget(child, onRequested, { enabled: enabled });
}

