import { ValueAxis } from "./ValueAxis";

export function ChartsUI$valueAxis(Title$: string | null = null, Min$: number | null = null, Max$: number | null = null, Format$: string = 'N0', Ticks$: number = 5) {
    return new ValueAxis(Title$, Min$, Max$, Format$, Ticks$);
}

