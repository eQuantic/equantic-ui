import { ColorToken, Icon, IconGlyph } from "../runtime-exports";

export function UI$icon(glyph: IconGlyph, size: number | null = null, color: ColorToken | null = null, label: string | null = null, key: string | null = null) {
    return new Icon(glyph, size, color, label, { key: key });
}

