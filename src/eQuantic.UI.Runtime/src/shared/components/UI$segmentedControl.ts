import { SegmentedTheme, VisualNode } from "../runtime-exports";
import { SegmentedControl } from "./SegmentedControl";

export function UI$segmentedControl(segments: string[], selectedIndex: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null, segmentBuilder: ((value: number) => VisualNode) | null = null, stretch: boolean = true) {
    return new SegmentedControl(segments, selectedIndex, onChanged, style, segmentBuilder, { stretch: stretch });
}

