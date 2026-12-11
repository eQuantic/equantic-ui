import { FieldRule, FormField } from "../runtime-exports";

export function Rules$matches(other: FormField, message: string | null = null) {
    return new FieldRule(message ?? 'The two values do not match.', (value: string) => value === other.value);
}

