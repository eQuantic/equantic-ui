import { FieldRule } from "./FieldRule";

export function Rules$when(condition: () => boolean, rule: FieldRule) {
    return new FieldRule(rule.message, (value: string) => !condition() || rule.holds(value));
}

