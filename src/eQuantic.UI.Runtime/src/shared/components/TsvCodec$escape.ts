import { $eq } from "../runtime-exports";

export function TsvCodec$escape(value: string) {
    if (value.indexOf('\t') < 0 && value.indexOf('\n') < 0 && value.indexOf('"') < 0) return value;
    return '"' + $eq.text.replace(value, '"', '""', 'ordinal') + '"';
}

