import { Spacer } from "../runtime-exports";

export function UI$spacer(flex: number = 1, animateChanges: boolean = false, key: string | null = null) {
    return new Spacer(flex, animateChanges, { key: key });
}

