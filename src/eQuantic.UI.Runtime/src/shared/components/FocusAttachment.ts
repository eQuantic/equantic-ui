import { FocusNode } from "./FocusNode";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class FocusAttachment { declare node: FocusNode; declare onFocusChange: ((bool: boolean) => void) | null; declare autofocus: boolean; constructor(node: any = null, onFocusChange: any = null, autofocus: any = false) {this.node = node;this.onFocusChange = onFocusChange;this.autofocus = autofocus;} equals(o: unknown) { return o instanceof FocusAttachment && o.constructor === this.constructor && $eq$collections$sameItem(this.node, o.node) && $eq$equals(this.onFocusChange, o.onFocusChange) && $eq$equals(this.autofocus, o.autofocus); } with(patch: any): FocusAttachment { return $eq$withPatch(this, patch); } static $record = true; static $zero(): FocusAttachment { const $self: any = Object.create(FocusAttachment.prototype); $self.node = null; $self.onFocusChange = null; $self.autofocus = false; return $self; } getHashCode(): number { return $eq$hash$combine(this.node, this.onFocusChange, this.autofocus); } toString() { return $eq$text$record(this, 'FocusAttachment', ['Node', ['OnFocusChange', ($v: any) => $v == null ? '' : 'System.Action`1[System.Boolean]'], 'Autofocus']); } }
