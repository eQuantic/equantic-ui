import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { mapSet as $eq$mapSet } from "../../utils/overflow";

export function CodeDiffer$idsOf(items: string[], ids: any) {
    let result = new Array($eq$collections$count(items)).fill(0);
    let next = ids.size;
    for (let i = 0; i < $eq$collections$count(items); i = i + 1 | 0) {
        let id: any; 
        if (!(($0, $1) => ($0.has($1) ? ((id = $0.get($1)), true) : ((id = 0), false)))(ids, $eq$collections$item(items, i))) {
            id = (($old) => (next = $old + 1 | 0, $old))(next);
            $eq$mapSet(ids, $eq$collections$item(items, i), id);
        }
        $eq$collections$arraySet(result, i, id);
    }
    return result;
}

