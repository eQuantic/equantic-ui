import { Point, Positioned, VisualNode } from "../runtime-exports";
import { CodeSurface } from "../code-surface-node";

export function UI$codeSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null, autofocus: boolean = false, description: string | null = null, invalid: boolean = false, options: VisualNode | null = null, optionsOrigin: Point = Point.$zero(), highlightedOption: number = -1, notes: Positioned[] | null = null, key: string | null = null) {
    return new CodeSurface(child, model, { onChanged: onChanged, label: label, autofocus: autofocus, description: description, invalid: invalid, options: options, optionsOrigin: optionsOrigin, highlightedOption: highlightedOption, notes: notes ?? [], key: key });
}

