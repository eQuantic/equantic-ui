import { VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { setAdd as $eq$collections$setAdd } from "../../utils/collections";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { hashSet as $eq$collections$hashSet } from "../../utils/hash-set";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { mapGet as $eq$mapGet, mapSet as $eq$mapSet } from "../../utils/overflow";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { Measured } from "../measured-node";

export class SliverExtents {
    constructor(report: (arg1: string, arg2: number) => void) {
        this._extents = $eq$collections$dictionary<string, number>();
        this._stood = $eq$collections$dictionary<string, SliverConstraints>();
        this._keys = $eq$collections$dictionary<string, number>();
        this._asked = $eq$collections$hashSet<string>();
        this._measured = $eq$collections$hashSet<string>();
        this._report = null!;
        this._report = report;
    }

    _extents!: any;
    _stood!: any;
    _keys!: any;
    _asked!: Set<string>;
    _measured!: Set<string>;
    _report!: (arg1: string, arg2: number) => void;

    beginBuild() {
        this._asked.clear();
        this._measured.clear();
        this._keys.clear();
    }

    endBuild() {
        let gone: string[] = [];
        for (const place of this._stood.keys()) if (!this._asked.has(place)) $eq$collections$listAdd(gone, place);
        for (const place of $eq$collections$listWalk(gone)) {
            this._stood.delete(place);
            this._extents.delete(place);
        }
    }

    placeOf(parent: string, index: number, key: string | null) {
        if (key == null) return parent + '/' + $eq$text$plain(index, 'int32');
        let keyed = parent + '#' + key;
        if (!this._keys.has(keyed)) $eq$mapSet(this._keys, keyed, index);
        return $eq$mapGet(this._keys, keyed) === index ? keyed : parent + '/' + $eq$text$plain(index, 'int32');
    }

    ask(place: string, constraints: SliverConstraints) {
        $eq$collections$setAdd(this._asked, place);
        $eq$mapSet(this._stood, place, constraints);
        return this.extentAt(place);
    }

    extentAt(place: string) {
        return this._extents.has(place) ? $eq$mapGet(this._extents, place) : 0;
    }

    stoodAt(place: string) {
        return this._stood.has(place) ? $eq$mapGet(this._stood, place) : null;
    }

    keep(place: string, extent: number) {
        $eq$mapSet(this._extents, place, extent);
    }

    measure(place: string, child: VisualNode) {
        if (this._measured.has(place)) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'Two boxes were measured at one place in one build, and would share one number. A sliver that holds more ' + 'than one gives each its own context, context.At(index, sliver) (SliverContext.At), to Layout and to ' + 'Build.');
        $eq$collections$setAdd(this._measured, place);
        let report = this._report;
        return new Measured(child, (size) => report(place, size.height), { key: SliverExtents.keyOf(child) ?? place });
    }

    static keyOf(child: VisualNode) {
        let key: any; 
        return (($0) => (($0 != null && $0.length > 0) && (key = $0, true)))(child.key) ? key : null;
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverExtents';
    }
}

