import { Box, BoxStyle, PartStyle, Positioned, Stack, VisualNode } from "../runtime-exports";

export function SelectionParts$around(mark: VisualNode, width: number, height: number, layer: PartStyle | null, theme: any, disabled: boolean) {
    if (layer == null || layer.statesNothing()) return mark;
    let drawn = layer.applyTo(new BoxStyle(), theme, 'primary', disabled);
    let stack = new Stack();
    stack.add(mark);
    stack.add(new Positioned(new Box(drawn), Math.fround(Math.fround(height - drawn.height.value) / 2), null, null, Math.fround(Math.fround(width - drawn.width.value) / 2)));
    return stack;
}

