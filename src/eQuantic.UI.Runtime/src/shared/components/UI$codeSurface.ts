import { EdgeInsets, Point, Positioned, SurfaceRoom, VisualNode } from "../runtime-exports";
import { CodeSurface } from "../code-surface-node";

export function UI$codeSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null, description: string | null = null, invalid: boolean = false, options: VisualNode | null = null, optionsOrigin: Point = new Point(), highlightedOption: number = -1, notes: Positioned[] | null = null, onRoomChanged: ((surfaceRoom: SurfaceRoom) => void) | null = null, scrollPadding: EdgeInsets = new EdgeInsets(), key: string | null = null) {
    return new CodeSurface(child, model, { onChanged: onChanged, label: label, description: description, invalid: invalid, options: options, optionsOrigin: optionsOrigin, highlightedOption: highlightedOption, notes: notes ?? [], onRoomChanged: onRoomChanged, scrollPadding: scrollPadding, key: key });
}

