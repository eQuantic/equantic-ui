import { $VariantValue, VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class DialogAction { declare child: VisualNode; declare onPressed: (() => void) | null; declare variant: $VariantValue; constructor(child: any = null, onPressed: any = null, variant: any = 'primary') {this.child = child;this.onPressed = onPressed;this.variant = variant;} equals(o: unknown) { return o instanceof DialogAction && o.constructor === this.constructor && $eq$collections$sameItem(this.child, o.child) && $eq$equals(this.onPressed, o.onPressed) && $eq$equals(this.variant, o.variant); } with(patch: any): DialogAction { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.child, this.onPressed, this.variant); } static get $hydration() { return { child: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } }, variant: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'DialogAction', ['Child', ['OnPressed', ($v: any) => $v == null ? '' : 'System.Action'], ['Variant', ($v: any) => $eq$enums$text($v, { names: ['Primary', 'Secondary', 'Destructive', 'Outline', 'Ghost', 'Link', 'Success', 'Warning', 'Info', 'Tertiary'], keys: ['primary', 'secondary', 'destructive', 'outline', 'ghost', 'link', 'success', 'warning', 'info', 'tertiary'], values: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], flags: false, digits: 2, unsigned: true })]]); } }
