import { $IconsValue, $SizeVariantValue, $TextEntryKindValue, InputTheme, VisualNode } from "../runtime-exports";
import { TextInput } from "./TextInput";

export function UI$textInput(value: string, onChanged: ((string: string) => void) | null = null, title: VisualNode | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, leading: $IconsValue | null = null, size: $SizeVariantValue = 'large', trailing: VisualNode | null = null, kind: $TextEntryKindValue = 'text', prefix: string | null = null, suffix: string | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, autofocus: boolean = false, obscure: boolean = false, onFocusChanged: ((bool: boolean) => void) | null = null, formatter: any = null, titleHidden: boolean = false) {
    return new TextInput(value, onChanged, title, placeholder, helper, error, leading, size, trailing, kind, prefix, suffix, style, semanticLabel, disabled, autofocus, obscure, onFocusChanged, { titleHidden: titleHidden, formatter: formatter });
}

