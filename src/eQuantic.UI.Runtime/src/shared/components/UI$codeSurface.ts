import { VisualNode } from "../runtime-exports";
import { CodeSurface } from "../code-surface-node";

export function UI$codeSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null, autofocus: boolean = false, description: string | null = null, invalid: boolean = false) {
    return new CodeSurface(child, model, { onChanged: onChanged, label: label, autofocus: autofocus, description: description, invalid: invalid });
}

