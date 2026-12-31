import { VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class DataRow { declare key: string; declare cells: VisualNode[]; constructor(key: any = null, cells: any = null) {this.key = key;this.cells = cells;} equals(o: unknown) { return o instanceof DataRow && o.constructor === this.constructor && $eq$equals(this.key, o.key) && $eq$collections$sameItem(this.cells, o.cells); } with(patch: any): DataRow { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.key, this.cells); } static get $hydration() { return { cells: [{ of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } }] }; } toString() { return $eq$text$record(this, 'DataRow', ['Key', ['Cells', $eq$text$collection]]); } }
