import { Divider, ListTheme } from "../runtime-exports";

export function UI$divider(inset: string = 'none', axis: string = 'horizontal', style: ListTheme | null = null) {
    return new Divider(inset, axis, style);
}

