import { $SizeVariantValue, $VariantValue, ButtonTheme, VisualNode } from "../runtime-exports";
import { Button } from "./Button";

export function UI$button(child: VisualNode, variant: $VariantValue = 'primary', size: $SizeVariantValue | null = null, onPressed: (() => void) | null = null, style: ButtonTheme | null = null, leading: VisualNode | null = null, key: string | null = null) {
    return new Button(child, variant, size, onPressed, style, leading, { key: key });
}

