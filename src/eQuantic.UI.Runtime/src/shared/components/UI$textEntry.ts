import { $AutofillValue, $TextEntryKindValue, $TypeRoleValue, TextEntry } from "../runtime-exports";

export function UI$textEntry(value: string, onChanged: ((string: string) => void) | null = null, label: string | null = null, placeholder: string | null = null, disabled: boolean = false, obscure: boolean = false, description: string | null = null, invalid: boolean = false, onSubmit: (() => void) | null = null, kind: $TextEntryKindValue = 'text', formatter: any = null, role: $TypeRoleValue | null = null, selectOnFocus: boolean = false, lines: number = 1, drawsPlaceholder: boolean = true, readOnly: boolean = false, autofill: $AutofillValue | null = null, key: string | null = null) {
    return new TextEntry(value, onChanged, label, placeholder, disabled, obscure, description, invalid, onSubmit, kind, formatter, role, selectOnFocus, lines, drawsPlaceholder, readOnly, autofill, { key: key });
}

