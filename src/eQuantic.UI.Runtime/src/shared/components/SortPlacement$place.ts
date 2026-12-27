import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";

export function SortPlacement$place(starts: number[], extents: number[], at: number, nests: boolean): [number, number] {
    for (let i = 0; i < $eq$collections$count(starts); i = i + 1 | 0) {
        let start = $eq$collections$item(starts, i);
        let size = $eq$collections$item(extents, i);
        if (nests && at >= Math.fround(start + Math.fround(size / 4)) && at <= Math.fround(start + Math.fround(Math.fround(size * 3) / 4))) return [i, i];
        if (at < Math.fround(start + Math.fround(size / 2))) return [i, -1];
    }
    return [$eq$collections$count(starts), -1];
}

