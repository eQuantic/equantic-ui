import { $eq } from "../runtime-exports";
import { FieldRule } from "./FieldRule";

export function Rules$range(min: number, max: number, message: string | null = null) {
    return new FieldRule(message ?? `Enter a number between ${$eq.text.format(min, null)} and ${$eq.text.format(max, null)}.`, (value: string) => {
        if (value.length === 0) return true;
        let number: any; 
        return ((number = $eq.num.realTryParse(value, 'double', 511, true)) !== undefined || ((number = 0), false)) && number >= min && number <= max;
    });
}

