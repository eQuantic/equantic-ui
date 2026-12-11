import { $SizeVariantValue, $VariantValue, Button, ButtonTheme, VisualNode } from "../runtime-exports";

export function UI$button(child: VisualNode, variant: $VariantValue = 'primary', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: ButtonTheme | null = null) {
    return new Button(child, variant, size, onPressed, style);
}

