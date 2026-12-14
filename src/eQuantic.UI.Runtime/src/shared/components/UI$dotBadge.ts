import { $VariantValue } from "../runtime-exports";
import { Badge } from "./Badge";

export function UI$dotBadge(variant: $VariantValue = 'destructive') {
    return Badge.asDot(variant);
}

