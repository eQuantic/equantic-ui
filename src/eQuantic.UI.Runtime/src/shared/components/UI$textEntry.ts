import { $TextEntryKindValue, $TypeRoleValue, TextEntry } from "../runtime-exports";

export function UI$textEntry(value: string, onChanged: ((string: string) => void) | null = null, label: string | null = null, placeholder: string | null = null, disabled: boolean = false, obscure: boolean = false, description: string | null = null, invalid: boolean = false, onSubmit: (() => void) | null = null, onFocusChanged: ((bool: boolean) => void) | null = null, kind: $TextEntryKindValue = 'text', formatter: any = null, role: $TypeRoleValue | null = null, autofocus: boolean = false, selectOnFocus: boolean = false, lines: number = 1, drawsPlaceholder: boolean = true, readOnly: boolean = false, key: string | null = null) {
    return new TextEntry(value, onChanged, label, placeholder, disabled, obscure, description, invalid, onSubmit, onFocusChanged, kind, formatter, role, autofocus, selectOnFocus, lines, drawsPlaceholder, readOnly, { key: key });
}

