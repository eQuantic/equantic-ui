import { Point, Positioned, SurfaceRoom, VisualNode } from "../runtime-exports";
import { SheetSurface } from "../sheet-surface-node";

export function UI$sheetSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null, options: VisualNode | null = null, optionsOrigin: Point = new Point(), highlightedOption: number = -1, notes: Positioned[] | null = null, onRoomChanged: ((surfaceRoom: SurfaceRoom) => void) | null = null, key: string | null = null) {
    return new SheetSurface(child, model, { onChanged: onChanged, label: label, options: options, optionsOrigin: optionsOrigin, highlightedOption: highlightedOption, notes: notes ?? [], onRoomChanged: onRoomChanged, key: key });
}

