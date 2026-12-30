import { $HitTestBehaviorValue, PointerEvent, VisualNode } from "../runtime-exports";
import { Listener } from "../listener-node";

export function UI$listener(child: VisualNode, onPointerDown: ((pointerEvent: PointerEvent) => void) | null = null, onPointerMove: ((pointerEvent: PointerEvent) => void) | null = null, onPointerUp: ((pointerEvent: PointerEvent) => void) | null = null, onPointerCancel: ((pointerEvent: PointerEvent) => void) | null = null, onPointerHover: ((pointerEvent: PointerEvent) => void) | null = null, onPointerScroll: ((pointerEvent: PointerEvent) => void) | null = null, onPointerPanZoomStart: ((pointerEvent: PointerEvent) => void) | null = null, onPointerPanZoomUpdate: ((pointerEvent: PointerEvent) => void) | null = null, onPointerPanZoomEnd: ((pointerEvent: PointerEvent) => void) | null = null, behavior: $HitTestBehaviorValue = 'deferToChild', holdsPointer: boolean = false, key: string | null = null) {
    return new Listener(child, { onPointerDown: onPointerDown, onPointerMove: onPointerMove, onPointerUp: onPointerUp, onPointerCancel: onPointerCancel, onPointerHover: onPointerHover, onPointerScroll: onPointerScroll, onPointerPanZoomStart: onPointerPanZoomStart, onPointerPanZoomUpdate: onPointerPanZoomUpdate, onPointerPanZoomEnd: onPointerPanZoomEnd, behavior: behavior, holdsPointer: holdsPointer, key: key });
}

