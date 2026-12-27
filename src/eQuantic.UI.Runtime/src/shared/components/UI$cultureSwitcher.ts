import { SegmentedTheme, VisualNode } from "../runtime-exports";
import { CultureOption } from "./CultureOption";
import { CultureSwitcher } from "./CultureSwitcher";

export function UI$cultureSwitcher(options: CultureOption[], style: SegmentedTheme | null = null, icon: VisualNode | null = null, key: string | null = null) {
    return new CultureSwitcher(options, style, icon, { key: key });
}

