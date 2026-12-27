import { plain as $eq$text$plain } from "../../utils/plain-text";
import { FieldRule } from "./FieldRule";

export function Rules$maxLength(length: number, message: string | null = null) {
    return new FieldRule(message ?? `Use at most ${$eq$text$plain(length, 'int32')} characters.`, (value: string) => value.length <= length);
}

