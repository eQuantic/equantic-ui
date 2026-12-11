import { $eq, FieldRule } from "../runtime-exports";

export function Rules$minLength(length: number, message: string | null = null) {
    return new FieldRule(message ?? `Use at least ${$eq.text.format(length, null, undefined, undefined, 'int32')} characters.`, (value: string) => value.length === 0 || value.length >= length);
}

