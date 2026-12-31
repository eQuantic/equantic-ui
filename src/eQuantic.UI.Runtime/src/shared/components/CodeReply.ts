import { $CodeReplyKindValue } from "../runtime-exports";
import { CodeFold } from "./CodeFold";
import { CodeHover } from "./CodeHover";
import { CodeListedEntry } from "./CodeListedEntry";
import { CodeListing } from "./CodeListing";
import { CodeLocation } from "./CodeLocation";
import { CodeServes } from "./CodeServes";
import { CodeSignatureHelp } from "./CodeSignatureHelp";
import { CodeSymbol } from "./CodeSymbol";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeReply { declare kind: $CodeReplyKindValue; declare holds: number; declare serves: CodeServes | null; declare list: CodeListing | null; declare entry: CodeListedEntry | null; declare hover: CodeHover | null; declare signature: CodeSignatureHelp | null; declare places: CodeLocation[] | null; declare symbols: CodeSymbol[] | null; declare folds: CodeFold[] | null; constructor(kind: any = 'answered') {this.kind = kind;this.holds = 0;this.serves = null;this.list = null;this.entry = null;this.hover = null;this.signature = null;this.places = null;this.symbols = null;this.folds = null;} equals(o: unknown) { return o instanceof CodeReply && o.constructor === this.constructor && $eq$equals(this.kind, o.kind) && $eq$equals(this.holds, o.holds) && $eq$equals(this.serves, o.serves) && $eq$equals(this.list, o.list) && $eq$equals(this.entry, o.entry) && $eq$equals(this.hover, o.hover) && $eq$equals(this.signature, o.signature) && $eq$collections$sameItem(this.places, o.places) && $eq$collections$sameItem(this.symbols, o.symbols) && $eq$collections$sameItem(this.folds, o.folds); } with(patch: any): CodeReply { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.kind, this.holds, this.serves, this.list, this.entry, this.hover, this.signature, this.places, this.symbols, this.folds); } static get $hydration() { return { kind: $eq$hydrate$enum, serves: CodeServes, list: CodeListing, entry: CodeListedEntry, hover: CodeHover, signature: CodeSignatureHelp, places: [CodeLocation], symbols: [CodeSymbol], folds: [CodeFold] }; } static ofStatus(status: number) {return (() => { const $s = status; if (((($s === 401 || $s === 403) || $s === 404) || $s === 405)) return new CodeReply('refused'); if ($s === 413) return new CodeReply('tooLong'); if (($s === 429 || $s === 503)) return new CodeReply('busy'); return null; })();} toString() { return $eq$text$record(this, 'CodeReply', [['Kind', ($v: any) => $eq$enums$text($v, { names: ['Answered', 'Lost', 'Refused', 'TooLong', 'Busy'], keys: ['answered', 'lost', 'refused', 'tooLong', 'busy'], values: [0, 1, 2, 3, 4], flags: false, digits: 2, unsigned: true })], ['Holds', 'int32'], 'Serves', 'List', 'Entry', 'Hover', 'Signature', ['Places', $eq$text$collection], ['Symbols', $eq$text$collection], ['Folds', $eq$text$collection]]); } }
