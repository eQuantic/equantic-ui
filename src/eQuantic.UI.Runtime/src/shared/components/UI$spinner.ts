import { ColorToken, Spinner } from "../runtime-exports";

export function UI$spinner(size: number = 20, color: ColorToken | null = null) {
    return new Spinner(size, color);
}

