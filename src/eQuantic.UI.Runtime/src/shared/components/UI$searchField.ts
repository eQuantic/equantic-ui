import { InputTheme } from "../runtime-exports";
import { SearchField } from "./SearchField";

export function UI$searchField(query: string, onChanged: ((string: string) => void) | null = null, placeholder: string | null = null, onSubmit: (() => void) | null = null, style: InputTheme | null = null, key: string | null = null) {
    return new SearchField(query, onChanged, placeholder, onSubmit, style, { key: key });
}

