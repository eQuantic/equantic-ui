import { FieldRule } from "./FieldRule";

export function Rules$custom(message: string, holds: (value: string) => boolean) {
    return new FieldRule(message, holds);
}

