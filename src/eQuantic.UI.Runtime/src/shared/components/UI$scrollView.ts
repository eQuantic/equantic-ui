import { $ScrollAxisValue, ScrollView, SizeValue, VisualNode } from "../runtime-exports";

export function UI$scrollView(child: VisualNode, axis: $ScrollAxisValue = 'vertical', width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), offsetCorrection: number | null = null, key: string | null = null) {
    return new ScrollView(child, axis, { width: width, height: height, offsetCorrection: offsetCorrection, key: key });
}

