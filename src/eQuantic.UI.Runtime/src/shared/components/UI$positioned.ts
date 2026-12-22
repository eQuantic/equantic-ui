import { Positioned, VisualNode } from "../runtime-exports";

export function UI$positioned(child: VisualNode, top: number | null = null, end: number | null = null, bottom: number | null = null, start: number | null = null, topFraction: number | null = null, endFraction: number | null = null, bottomFraction: number | null = null, startFraction: number | null = null, shiftX: number = 0, shiftY: number = 0, key: string | null = null) {
    return new Positioned(child, top, end, bottom, start, { topFraction: topFraction, endFraction: endFraction, bottomFraction: bottomFraction, startFraction: startFraction, shiftX: shiftX, shiftY: shiftY, key: key });
}

