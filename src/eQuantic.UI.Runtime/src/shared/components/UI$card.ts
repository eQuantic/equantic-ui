import { Card, CardTheme, VisualNode } from "../runtime-exports";

export function UI$card(child: VisualNode, kind: string = 'elevated', style: CardTheme | null = null) {
    return new Card(child, kind, style);
}

