import { $ScrollAxisValue, ScrollRequest, ScrollView, Size, SizeValue, VisualNode } from "../runtime-exports";

export function UI$scrollView(child: VisualNode, axis: $ScrollAxisValue = 'vertical', width?: SizeValue, height?: SizeValue, offsetCorrection: number | null = null, offset: number = 0, request: ScrollRequest | null = null, onScrolled: ((float: number) => void) | null = null, onViewportChanged: ((size: Size) => void) | null = null, fillViewport: boolean = false, key: string | null = null) {
    return new ScrollView(child, axis, width, height, offsetCorrection, offset, request, onScrolled, onViewportChanged, fillViewport, { key: key });
}

