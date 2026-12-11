import { CultureOption, CultureSwitcher, SegmentedTheme } from "../runtime-exports";

export function UI$cultureSwitcher(options: CultureOption[], style: SegmentedTheme | null = null) {
    return new CultureSwitcher(options, style);
}

