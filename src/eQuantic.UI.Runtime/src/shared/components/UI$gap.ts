import { Space, Spacer } from "../runtime-exports";

export function UI$gap(space: Space, key: string | null = null) {
    return Spacer.fixed(space, key);
}

