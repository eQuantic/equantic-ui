import { KeyChord, Shortcut, VisualNode } from "../runtime-exports";

export function UI$shortcut(child: VisualNode, chord: KeyChord, onPressed: () => void, focusScoped: boolean = false, enabled: boolean = true, key: string | null = null) {
    return new Shortcut(child, chord, onPressed, focusScoped, enabled, { key: key });
}

