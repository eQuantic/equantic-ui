import { CardTheme, EdgeInsets, SizeValue, VisualNode } from "../runtime-exports";
import { Card } from "./Card";

export function UI$card(child: VisualNode, kind: string = 'elevated', style: CardTheme | null = null, padding: EdgeInsets | null = null, width?: SizeValue, key: string | null = null) {
    return new Card(child, kind, style, padding, width, { key: key });
}

