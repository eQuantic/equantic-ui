import { $SizeVariantValue, SegmentedTheme, VisualNode } from "../runtime-exports";
import { CultureOption } from "./CultureOption";
import { CultureSwitcher } from "./CultureSwitcher";

export function UI$cultureSwitcher(options: CultureOption[], style: SegmentedTheme | null = null, icon: VisualNode | null = null, size: $SizeVariantValue = 'small', shape: string = 'auto', onChanged: ((string: string) => void) | null = null, key: string | null = null) {
    return new CultureSwitcher(options, style, icon, size, shape, onChanged, { key: key });
}

