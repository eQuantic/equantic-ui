import { $VariantValue } from "../runtime-exports";
import { Badge } from "./Badge";

export function UI$dotBadge(variant: $VariantValue = 'destructive', key: string | null = null) {
    return Badge.asDot(variant, key);
}

