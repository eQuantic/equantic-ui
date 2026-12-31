import { VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class NavItem { declare icon: VisualNode; declare label: string; declare selectedIcon: VisualNode | null; declare badgeCount: number; constructor(icon: any = null, label: any = null, selectedIcon: any = null) {this.icon = icon;this.label = label;this.selectedIcon = selectedIcon;this.badgeCount = 0;} equals(o: unknown) { return o instanceof NavItem && o.constructor === this.constructor && $eq$collections$sameItem(this.icon, o.icon) && $eq$equals(this.label, o.label) && $eq$collections$sameItem(this.selectedIcon, o.selectedIcon) && $eq$equals(this.badgeCount, o.badgeCount); } with(patch: any): NavItem { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.icon, this.label, this.selectedIcon, this.badgeCount); } static get $hydration() { return { icon: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } }, selectedIcon: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } } }; } toString() { return $eq$text$record(this, 'NavItem', ['Icon', 'Label', 'SelectedIcon', ['BadgeCount', 'int32']]); } }
