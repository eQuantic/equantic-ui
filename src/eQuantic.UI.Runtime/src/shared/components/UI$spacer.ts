import { Spacer } from "../runtime-exports";

export function UI$spacer(flex: number = 1, key: string | null = null) {
    return new Spacer(flex, { key: key });
}

