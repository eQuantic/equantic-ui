import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";

export function SortPlacement$siblings(depths: number[], index: number, depth: number): [number, number, number] {
    let holder = -1;
    let position = 1;
    for (let i = index - 1 | 0; i >= 0; i = i - 1 | 0) {
        if ($eq$collections$item(depths, i) < depth) {
            if ($eq$collections$item(depths, i) === (depth - 1 | 0)) holder = i;
            break;
        }
        if ($eq$collections$item(depths, i) === depth) position = position + 1 | 0;
    }
    let count = position;
    for (let i = index; i < $eq$collections$count(depths) && $eq$collections$item(depths, i) >= depth; i = i + 1 | 0) {
        if ($eq$collections$item(depths, i) === depth) count = count + 1 | 0;
    }
    return [holder, position, count];
}

