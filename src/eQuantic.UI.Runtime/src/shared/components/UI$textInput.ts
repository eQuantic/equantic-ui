import { $SizeVariantValue, $TextEntryKindValue, InputTheme, VisualNode } from "../runtime-exports";
import { FocusNode } from "./FocusNode";
import { TextInput } from "./TextInput";

export function UI$textInput(value: string, onChanged: ((string: string) => void) | null = null, title: VisualNode | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, leading: VisualNode | null = null, size: $SizeVariantValue | null = null, trailing: VisualNode | null = null, kind: $TextEntryKindValue = 'text', prefix: string | null = null, suffix: string | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, autofocus: boolean = false, obscure: boolean = false, focusNode: FocusNode | null = null, formatter: any = null, lines: number = 1, readOnly: boolean = false, counter: VisualNode | null = null, titleHidden: boolean = false, key: string | null = null) {
    return new TextInput(value, onChanged, title, placeholder, helper, error, leading, size, trailing, kind, prefix, suffix, style, semanticLabel, disabled, autofocus, obscure, focusNode, formatter, lines, readOnly, counter, { titleHidden: titleHidden, key: key });
}

