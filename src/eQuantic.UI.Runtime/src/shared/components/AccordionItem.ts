import { VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class AccordionItem { declare title: VisualNode; declare content: VisualNode | null; constructor(title: any = null) {this.title = title;this.content = null;} equals(o: unknown) { return o instanceof AccordionItem && o.constructor === this.constructor && $eq$collections$sameItem(this.title, o.title) && $eq$collections$sameItem(this.content, o.content); } with(patch: any): AccordionItem { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.title, this.content); } static get $hydration() { return { title: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } }, content: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } } }; } toString() { return $eq$text$record(this, 'AccordionItem', ['Title', 'Content']); } }
