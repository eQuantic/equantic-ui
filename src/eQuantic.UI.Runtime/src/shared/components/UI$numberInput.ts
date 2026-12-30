import { $SizeVariantValue, InputTheme, VisualNode } from "../runtime-exports";
import { FocusNode } from "./FocusNode";
import { NumberInput } from "./NumberInput";

export function UI$numberInput(value: number | null, onChanged: ((int: number | null) => void) | null, title: VisualNode | null, unit: string = '', min: number | null = null, max: number | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, size: $SizeVariantValue | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, focusNode: FocusNode | null = null, autofocus: boolean = false, key: string | null = null) {
    return new NumberInput(value, onChanged, title, unit, min, max, placeholder, helper, error, size, style, semanticLabel, disabled, focusNode, autofocus, { key: key });
}

