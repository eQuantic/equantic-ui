import { CodePatchHunk } from "./CodePatchHunk";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodePatchFile { declare originalPath: string | null; declare modifiedPath: string | null; declare hunks: CodePatchHunk[]; declare binary: boolean; constructor(originalPath: any = null, modifiedPath: any = null, hunks: any = null) {this.originalPath = originalPath;this.modifiedPath = modifiedPath;this.hunks = hunks;this.binary = false;} equals(o: unknown) { return o instanceof CodePatchFile && o.constructor === this.constructor && $eq$equals(this.originalPath, o.originalPath) && $eq$equals(this.modifiedPath, o.modifiedPath) && $eq$collections$sameItem(this.hunks, o.hunks) && $eq$equals(this.binary, o.binary); } with(patch: any): CodePatchFile { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.originalPath, this.modifiedPath, this.hunks, this.binary); } static get $hydration() { return { hunks: [CodePatchHunk] }; } toString() { return $eq$text$record(this, 'CodePatchFile', ['OriginalPath', 'ModifiedPath', ['Hunks', $eq$text$collection], 'Binary']); } }
