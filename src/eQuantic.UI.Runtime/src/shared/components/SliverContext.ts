import { $eq } from "../runtime-exports";

export class SliverContext { declare theme: any; constructor(theme: any = null) {this.theme = theme;} equals(o: unknown) { return o instanceof SliverContext && o.constructor === this.constructor && $eq.collections.sameItem(this.theme, o.theme); } with(patch: any): SliverContext { return $eq.withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq.hash.combine(this.theme); } toString() { return $eq.text.record(this, 'SliverContext', ['Theme']); } }
