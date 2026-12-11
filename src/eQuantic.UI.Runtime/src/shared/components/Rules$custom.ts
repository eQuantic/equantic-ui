import { FieldRule } from "../runtime-exports";

export function Rules$custom(message: string, holds: (value: string) => boolean) {
    return new FieldRule(message, holds);
}

