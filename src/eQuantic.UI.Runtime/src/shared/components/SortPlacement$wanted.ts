import { SortPlacement$hasDepths } from "./SortPlacement$hasDepths";
import { saturate as $eq$num$saturate } from "../../utils/overflow";

export function SortPlacement$wanted(depth: number, travelled: number, indent: number) {
    return SortPlacement$hasDepths(indent) ? depth + $eq$num$saturate(Math.floor(Math.fround(Math.fround(travelled / indent) + 0.5))) | 0 : depth;
}

