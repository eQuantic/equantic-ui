import { FieldRule } from "./FieldRule";
import { plain as $eq$text$plain } from "../../utils/plain-text";

export function Rules$minLength(length: number, message: string | null = null) {
    return new FieldRule(message ?? `Use at least ${$eq$text$plain(length, 'int32')} characters.`, (value: string) => value.length === 0 || value.length >= length);
}

