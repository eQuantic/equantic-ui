import { ListTheme, Space } from "../runtime-exports";
import { Divider } from "./Divider";

export function UI$divider(inset: string = 'none', axis: string = 'horizontal', style: ListTheme | null = null, leadingInset: Space | null = null, key: string | null = null) {
    return new Divider(inset, axis, style, leadingInset, { key: key });
}

