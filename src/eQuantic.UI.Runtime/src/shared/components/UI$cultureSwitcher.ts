import { SegmentedTheme } from "../runtime-exports";
import { CultureOption } from "./CultureOption";
import { CultureSwitcher } from "./CultureSwitcher";

export function UI$cultureSwitcher(options: CultureOption[], style: SegmentedTheme | null = null) {
    return new CultureSwitcher(options, style);
}

