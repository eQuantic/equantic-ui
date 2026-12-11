import { $VariantValue, Badge } from "../runtime-exports";

export function UI$dotBadge(variant: $VariantValue = 'destructive') {
    return Badge.asDot(variant);
}

