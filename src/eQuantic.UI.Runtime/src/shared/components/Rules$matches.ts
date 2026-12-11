import { FieldRule } from "./FieldRule";
import { FormField } from "./FormField";

export function Rules$matches(other: FormField, message: string | null = null) {
    return new FieldRule(message ?? 'The two values do not match.', (value: string) => value === other.value);
}

