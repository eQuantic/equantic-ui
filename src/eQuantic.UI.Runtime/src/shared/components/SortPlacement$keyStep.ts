import { SortPlacement$step } from "./SortPlacement$step";

export function SortPlacement$keyStep(index: number, into: number, step: number, others: number, nests: boolean): [number, number] {
    if (!nests) return [SortPlacement$step(index, step, others + 1 | 0), -1];
    let place = into >= 0 ? Math.imul(into, 2) + 1 | 0 : Math.imul(index, 2);
    place = Math.max(0, Math.min(place + step | 0, Math.imul(others, 2)));
    return place % 2 === 1 ? [Math.trunc((place - 1 | 0) / 2), Math.trunc((place - 1 | 0) / 2)] : [Math.trunc(place / 2), -1];
}

