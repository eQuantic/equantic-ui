import { $eq } from "../runtime-exports";
import { FieldRule } from "./FieldRule";

export function Rules$required(message: string = 'This field is required.') {
    return new FieldRule(message, (value: string) => $eq.text.trim(value).length > 0);
}

