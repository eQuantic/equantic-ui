import { $SizeVariantValue, BuildContext, ControlsTheme, PartStyle } from "../runtime-exports";

export function ControlMetrics$laid(context: BuildContext, size: $SizeVariantValue, layer: ControlsTheme | null, under: PartStyle | null, kind: PartStyle | null = null) {
    let look = under;
    let table: any; 
    if ((table = (layer?.container ?? null)) != null) look = PartStyle.merge(look, table.of(size));
    let compact: any; 
    if (context.density === 'compact' && (compact = (layer?.compactContainer ?? null)) != null) look = PartStyle.merge(look, compact.of(size));
    return kind == null ? look : PartStyle.merge(look, kind);
}

