import { PanelPlacement$inset } from "./PanelPlacement$inset";

export function PanelPlacement$across(start: number, extent: number, window: number) {
    let x = Math.fround(start + extent) > Math.fround(window - PanelPlacement$inset) ? Math.fround(Math.fround(window - PanelPlacement$inset) - extent) : start;
    return x < PanelPlacement$inset ? PanelPlacement$inset : x;
}

