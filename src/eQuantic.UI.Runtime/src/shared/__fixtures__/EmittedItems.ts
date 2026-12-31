import { count as $eq$collections$count } from "../../utils/collections";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import * as $eq$query from "../../utils/query";
import { EmittedItem } from "./EmittedItem";

export class EmittedItems {
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (EmittedItems.$slots === null) {
            if (EmittedItems.$failure !== null) throw EmittedItems.$failure;
            let $slots: any = EmittedItems.$slots = {};
            try {
                $slots.byDepth = null;
                $slots.byDepth = ((a, b) => Math.sign(a.depth - b.depth)) satisfies (x: any, y: any) => number;
            } catch ($error) {
                EmittedItems.$slots = null;
                throw EmittedItems.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Web.Tests.Fixtures.EmittedItems', $error);
            }
        }
        return EmittedItems.$slots;
    }

    static get byDepth(): (x: any, y: any) => number {
        return EmittedItems.$init().byDepth;
    }

    static set byDepth(value: (x: any, y: any) => number) {
        EmittedItems.$init().byDepth = value;
    }

    static order(items: EmittedItem[]) {
        return $eq$collections$listSortBy(items, EmittedItems.byDepth, 'System.Comparison`1[eQuantic.UI.Web.Tests.Fixtures.EmittedItem]');
    }

    static has(items: EmittedItem[], known: any, depth: number) {
        let made = items.reduce(($groups: any[], $item) => { const $key = ((item) => item.depth)($item); let $g = $groups.find(($x) => $x.key === $key); if (!$g) { $g = []; $g.key = $key; $groups.push($g); } $g.push($item); return $groups; }, []);
        return (($0, $1) => (Array.isArray($0) ? $0.some(($g) => $g.key === $1) : ($0 as any).contains($1)))(made, depth) && (($0, $1) => (Array.isArray($0) ? $0.some(($g) => $g.key === $1) : ($0 as any).contains($1)))(known, depth) && ($eq$collections$count(made) + $eq$collections$count(known) | 0) > 1 && $eq$query.any((($0, $1) => (Array.isArray($0) ? ($0.find(($g) => $g.key === $1) ?? []) : ($0 as any).item($1)))(made, depth)) && $eq$query.any((($0, $1) => (Array.isArray($0) ? ($0.find(($g) => $g.key === $1) ?? []) : ($0 as any).item($1)))(known, depth));
    }
}

