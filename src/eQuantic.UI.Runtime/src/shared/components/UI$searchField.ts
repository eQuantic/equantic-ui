import { InputTheme } from "../runtime-exports";
import { FocusNode } from "./FocusNode";
import { SearchField } from "./SearchField";

export function UI$searchField(query: string, onChanged: ((string: string) => void) | null = null, placeholder: string | null = null, onSubmit: (() => void) | null = null, style: InputTheme | null = null, focusNode: FocusNode | null = null, autofocus: boolean = false, key: string | null = null) {
    return new SearchField(query, onChanged, placeholder, onSubmit, style, focusNode, autofocus, { key: key });
}

