import { $SizeVariantValue, InputTheme, VisualNode } from "../runtime-exports";
import { Currency } from "./Currency";
import { FocusNode } from "./FocusNode";
import { MoneyInput } from "./MoneyInput";

export function UI$moneyInput(amount: bigint | null, onChanged: ((long: bigint | null) => void) | null, title: VisualNode | null, currency: Currency, min: bigint | null = null, max: bigint | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, size: $SizeVariantValue | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, focusNode: FocusNode | null = null, autofocus: boolean = false, key: string | null = null) {
    return new MoneyInput(amount, onChanged, title, currency, min, max, placeholder, helper, error, size, style, semanticLabel, disabled, focusNode, autofocus, { key: key });
}

