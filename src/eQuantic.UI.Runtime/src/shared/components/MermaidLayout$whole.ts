import { $eq } from "../runtime-exports";

export function MermaidLayout$whole(v: number) {
    return $eq.num.saturate((v < 0 ? Math.fround(v - 0.5) : Math.fround(v + 0.5)));
}

