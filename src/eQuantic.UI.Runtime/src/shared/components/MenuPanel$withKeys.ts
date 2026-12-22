import { KeyChord, Shortcut, VisualNode } from "../runtime-exports";

export function MenuPanel$withKeys(menu: VisualNode, live: boolean, down: () => void, up: () => void, enter: () => void) {
    menu = new Shortcut(menu, KeyChord.arrowDown, down, false, live);
    menu = new Shortcut(menu, KeyChord.arrowUp, up, false, live);
    return new Shortcut(menu, KeyChord.enter, enter, false, live);
}

