import { $SizeVariantValue, BuildContext, CornerRadii, PartStyle, Sizing } from "../runtime-exports";

export function ControlMetrics$corners(context: BuildContext, look: PartStyle, size: $SizeVariantValue) {
    let step: any; 
    return look.cornerRadius ?? new CornerRadii((step = look.shape) != null ? context.theme.shape(step) : Sizing.radius(size));
}

