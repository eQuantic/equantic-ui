import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { MenuItem } from "./MenuItem";

export function MenuPanel$step(items: MenuItem[], highlight: number, direction: number) {
    for (let i = highlight + direction | 0; i >= 0 && i < $eq$collections$count(items); i = i + direction | 0) if (!$eq$collections$item(items, i).disabled) return i;
    return highlight;
}

