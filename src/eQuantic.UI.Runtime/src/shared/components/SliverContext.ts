import { VisualNode } from "../runtime-exports";
import { Sliver } from "./Sliver";
import { SliverConstraints } from "./SliverConstraints";
import { SliverExtents } from "./SliverExtents";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { Measured } from "../measured-node";

export class SliverContext { declare theme: any; declare extents: SliverExtents | null; declare place: string; constructor(theme: any = null) {this.theme = theme;this.extents = null;this.place = '';} equals(o: unknown) { return o instanceof SliverContext && o.constructor === this.constructor && $eq$collections$sameItem(this.theme, o.theme) && $eq$collections$sameItem(this.extents, o.extents) && $eq$equals(this.place, o.place); } with(patch: any): SliverContext { return $eq$withPatch(this, patch); } static $record = true; static $primary = ['theme']; getHashCode(): number { return $eq$hash$combine(this.theme, this.extents, this.place); } measuredExtent(constraints: SliverConstraints) {return this.extents?.ask(this.place, constraints) ?? 0;} measure(child: VisualNode) {return this.extents == null ? new Measured(child, (_) => {}, { key: child.key }) : this.extents.measure(this.place, child);} at(index: number, sliver: Sliver) {return this.extents == null ? this : this.with({ place: this.extents.placeOf(this.place, index, sliver.placeKey) });} toString() { return $eq$text$record(this, 'SliverContext', ['Theme']); } }
