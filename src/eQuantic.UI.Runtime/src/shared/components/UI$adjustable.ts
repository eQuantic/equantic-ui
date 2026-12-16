import { $AdjustableRoleValue, $DragAxisValue, Adjustable, RangeValue, VisualNode } from "../runtime-exports";

export function UI$adjustable(child: VisualNode, onAdjust: (int: number) => void, value: RangeValue | null = null, role: $AdjustableRoleValue = 'slider', valueText: string | null = null, axis: $DragAxisValue = 'horizontal', label: string = '') {
    return new Adjustable(child, onAdjust, value, role, valueText, axis, label);
}

