import { $AdjustableRoleValue, $DragAxisValue, Adjustable, RangeValue, VisualNode } from "../runtime-exports";

export function UI$adjustable(child: VisualNode, onAdjust: (int: number) => void, value: RangeValue | null = null, role: $AdjustableRoleValue = 'slider', valueText: string | null = null, axis: $DragAxisValue = 'horizontal') {
    return new Adjustable(child, onAdjust, { value: value, role: role, valueText: valueText, axis: axis });
}

