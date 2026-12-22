import { $SizeVariantValue, $VariantValue, ButtonTheme, VisualNode } from "../runtime-exports";
import { Button } from "./Button";

export function UI$button(child: VisualNode, variant: $VariantValue = 'primary', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: ButtonTheme | null = null, leading: VisualNode | null = null, disabled: boolean = false, expand: boolean = false, initialFocus: boolean = false, loading: boolean = false, key: string | null = null) {
    return new Button(child, variant, size, onPressed, style, leading, disabled, expand, initialFocus, loading, { key: key });
}

