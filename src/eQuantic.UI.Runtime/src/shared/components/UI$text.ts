import { $TextAlignmentValue, $TypeRoleValue, ColorToken, Text, TypeStyle } from "../runtime-exports";

export function UI$text(content: string, role: $TypeRoleValue | null = null, color: ColorToken | null = null, maxLines: number | null = null, align: $TextAlignmentValue | null = null, mono: boolean = false, tabular: boolean = false, styleOverride: TypeStyle | null = null, headingLevel: number = 0) {
    return new Text(content, role, color, maxLines, align, mono, tabular, styleOverride, headingLevel);
}

