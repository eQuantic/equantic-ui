import { ColorToken, Drawing, SizeValue, VectorDrawing } from "../runtime-exports";

export function UI$drawing(artwork: VectorDrawing, width: SizeValue, height: number = 0, tint: ColorToken | null = null, label: string | null = null, key: string | null = null) {
    return new Drawing(artwork, width, height, tint, label, { key: key });
}

