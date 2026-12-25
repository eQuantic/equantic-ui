import { $ScrollAxisValue, ScrollView, SizeValue, VisualNode } from "../runtime-exports";

export function UI$scrollView(child: VisualNode, axis: $ScrollAxisValue = 'vertical', width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), key: string | null = null) {
    return new ScrollView(child, axis, { width: width, height: height, key: key });
}

