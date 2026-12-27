import { FieldRule } from "./FieldRule";
import { trim as $eq$text$trim } from "../../utils/white-space";

export function Rules$required(message: string = 'This field is required.') {
    return new FieldRule(message, (value: string) => $eq$text$trim(value).length > 0);
}

