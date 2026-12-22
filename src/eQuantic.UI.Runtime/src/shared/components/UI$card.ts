import { CardTheme, VisualNode } from "../runtime-exports";
import { Card } from "./Card";

export function UI$card(child: VisualNode, kind: string = 'elevated', style: CardTheme | null = null, key: string | null = null) {
    return new Card(child, kind, style, { key: key });
}

