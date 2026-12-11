import { ProgressTheme } from "../runtime-exports";
import { Skeleton } from "./Skeleton";

export function UI$skeleton(shape: string, width: number, height: number = 0, style: ProgressTheme | null = null) {
    return new Skeleton(shape, width, height, style);
}

