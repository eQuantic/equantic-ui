import { ColorToken, IconGlyph, Vector } from "../runtime-exports";

export function UI$vector(glyph: IconGlyph, size: number, color: ColorToken | null = null, label: string | null = null, height: number = 0, key: string | null = null) {
    return new Vector(glyph, size, color, label, height, { key: key });
}

