import { Size, VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum, singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class HeroShuttle { declare progress: number; declare size: Size; declare from: VisualNode; declare to: VisualNode; constructor(progress: any = 0, size: any = new Size(), from: any = null, to: any = null) {this.progress = progress;this.size = size;this.from = from;this.to = to;} equals(o: unknown) { return o instanceof HeroShuttle && o.constructor === this.constructor && $eq$equals(this.progress, o.progress) && $eq$equals(this.size, o.size) && $eq$collections$sameItem(this.from, o.from) && $eq$collections$sameItem(this.to, o.to); } with(patch: any): HeroShuttle { return $eq$withPatch(this, patch); } static $record = true; static $zero(): HeroShuttle { const $self: any = Object.create(HeroShuttle.prototype); $self.progress = 0; $self.size = new Size(); $self.from = null; $self.to = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.progress, this.size, this.from, this.to); } static get $hydration() { return { size: { of: Size, members: { width: $eq$hydrate$single, height: $eq$hydrate$single } }, from: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } }, to: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } } }; } toString() { return $eq$text$record(this, 'HeroShuttle', ['Progress', 'Size', 'From', 'To']); } }
