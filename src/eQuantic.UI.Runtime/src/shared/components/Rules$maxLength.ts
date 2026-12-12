import { $eq } from "../runtime-exports";
import { FieldRule } from "./FieldRule";

export function Rules$maxLength(length: number, message: string | null = null) {
    return new FieldRule(message ?? `Use at most ${$eq.text.format(length, null, undefined, undefined, 'int32')} characters.`, (value: string) => value.length <= length);
}

