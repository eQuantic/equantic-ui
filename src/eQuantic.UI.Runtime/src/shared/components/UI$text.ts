import { $TextAlignmentValue, $TypeRoleValue, ColorToken, LinearGradient, Text, TextRun, TransitionSpec, TypeStyle } from "../runtime-exports";

export function UI$text(content: string, role: $TypeRoleValue | null = null, color: ColorToken | null = null, maxLines: number | null = null, align: $TextAlignmentValue | null = null, mono: boolean = false, tabular: boolean = false, styleOverride: TypeStyle | null = null, headingLevel: number = 0, italic: boolean = false, excludeFromSemantics: boolean = false, spans: TextRun[] | null = null, gradient: LinearGradient | null = null, transition: TransitionSpec | null = null, key: string | null = null) {
    return new Text(content, role, color, maxLines, align, mono, tabular, styleOverride, headingLevel, italic, excludeFromSemantics, spans, gradient, transition, { key: key });
}

