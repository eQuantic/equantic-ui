import { $SizeVariantValue, Icon, IconButton, IconButtonTheme } from "../runtime-exports";

export function UI$iconButton(glyph: Icon, label: string, kind: string = 'standard', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: IconButtonTheme | null = null) {
    return new IconButton(glyph, label, kind, size, onPressed, style);
}

