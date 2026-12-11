import { $SizeVariantValue, $VariantValue, ButtonTheme, VisualNode } from "../runtime-exports";
import { Button } from "./Button";

export function UI$button(child: VisualNode, variant: $VariantValue = 'primary', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: ButtonTheme | null = null) {
    return new Button(child, variant, size, onPressed, style);
}

