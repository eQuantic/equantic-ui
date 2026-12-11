import { $eq } from "../runtime-exports";
import { MenuItem } from "./MenuItem";

export function MenuPanel$firstEnabled(items: MenuItem[]) {
    for (let i = 0; i < $eq.collections.count(items); i = i + 1 | 0) if (!$eq.collections.item(items, i).disabled) return i;
    return 0;
}

