import { SizeValue } from "../runtime-exports";
import { Canvas } from "../canvas-node";
import { CanvasPointer } from "../canvas-node";

export function UI$canvas(draw: (iCanvasPainter: any) => void, width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), onPointerDown: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerMove: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerUp: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerLeave: (() => void) | null = null, onPointerCancel: (() => void) | null = null, label: string | null = null, key: string | null = null) {
    return new Canvas(draw, width, height, { onPointerDown: onPointerDown, onPointerMove: onPointerMove, onPointerUp: onPointerUp, onPointerLeave: onPointerLeave, onPointerCancel: onPointerCancel, label: label, key: key });
}

