import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { sameKey as $eq$collections$sameKey } from "../../utils/key-equality";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { FocusScopeNode } from "./FocusScopeNode";

export class ModalLayer { declare scope: FocusScopeNode; declare position: any; declare onScreen: boolean; constructor(scope: any = null, position: any = null, onScreen: any = false) {this.scope = scope;this.position = position;this.onScreen = onScreen;} equals(o: unknown) { return o instanceof ModalLayer && o.constructor === this.constructor && $eq$collections$sameItem(this.scope, o.scope) && $eq$collections$sameKey(this.position, o.position) && $eq$equals(this.onScreen, o.onScreen); } with(patch: any): ModalLayer { return $eq$withPatch(this, patch); } static $record = true; static $zero(): ModalLayer { const $self: any = Object.create(ModalLayer.prototype); $self.scope = null; $self.position = null; $self.onScreen = false; return $self; } getHashCode(): number { return $eq$hash$combine(this.scope, this.position, this.onScreen); } toString() { return $eq$text$record(this, 'ModalLayer', ['Scope', 'Position', 'OnScreen']); } }
