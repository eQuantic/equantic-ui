import { $SizeVariantValue, BuildContext, PartStyle, Sizing } from "../runtime-exports";

export function ControlMetrics$labelType(context: BuildContext, look: PartStyle, size: $SizeVariantValue) {
    let role: any; 
    return look.type ?? ((role = look.role) != null ? context.theme.type(role) : context.theme.type('label').withSize(Sizing.labelSize(size, context.density)));
}

