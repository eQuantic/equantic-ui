import { CodeSignature } from "./CodeSignature";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSignatureHelp { declare signatures: CodeSignature[]; declare activeSignature: number; declare activeParameter: number; constructor(signatures: any = null) {this.signatures = signatures;this.activeSignature = 0;this.activeParameter = 0;} equals(o: unknown) { return o instanceof CodeSignatureHelp && o.constructor === this.constructor && $eq$collections$sameItem(this.signatures, o.signatures) && $eq$equals(this.activeSignature, o.activeSignature) && $eq$equals(this.activeParameter, o.activeParameter); } with(patch: any): CodeSignatureHelp { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.signatures, this.activeSignature, this.activeParameter); } static get $hydration() { return { signatures: [CodeSignature] }; } toString() { return $eq$text$record(this, 'CodeSignatureHelp', [['Signatures', $eq$text$collection], ['ActiveSignature', 'int32'], ['ActiveParameter', 'int32']]); } }
