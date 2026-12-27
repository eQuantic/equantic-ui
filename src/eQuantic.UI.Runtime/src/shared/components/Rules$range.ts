import { FieldRule } from "./FieldRule";
import { realTryParse as $eq$num$realTryParse } from "../../utils/number-parse";
import { plain as $eq$text$plain } from "../../utils/plain-text";

export function Rules$range(min: number, max: number, message: string | null = null) {
    return new FieldRule(message ?? `Enter a number between ${$eq$text$plain(min)} and ${$eq$text$plain(max)}.`, (value: string) => {
        if (value.length === 0) return true;
        let number: any; 
        return ((number = $eq$num$realTryParse(value, 'double', 511, true)) !== undefined || ((number = 0), false)) && number >= min && number <= max;
    });
}

