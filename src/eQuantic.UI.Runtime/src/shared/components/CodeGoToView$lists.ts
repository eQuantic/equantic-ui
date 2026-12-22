import { $CodeGoToModeValue } from "../runtime-exports";

export function CodeGoToView$lists(mode: $CodeGoToModeValue) {
    return mode === 'definitions' || mode === 'references';
}

