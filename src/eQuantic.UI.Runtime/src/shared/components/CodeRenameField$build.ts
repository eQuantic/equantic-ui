import { BuildContext, KeyChord, Point, Positioned, Shortcut, Size, SizeValue, TextEntry } from "../runtime-exports";
import { CodeFindBar } from "./CodeFindBar";
import { CodeRename } from "./CodeRename";
import { CodeRenameField$height } from "./CodeRenameField$height";
import { CodeRenameField$width } from "./CodeRenameField$width";
import { FocusNode } from "./FocusNode";
import { SdkStrings } from "./SdkStrings";
import { Focus } from "../focus-nodes";

export function CodeRenameField$build(context: BuildContext, rename: CodeRename, stop: FocusNode, at: Point, lineHeight: number, view: Size, act: (action: () => void) => void) {
    let width = view.width > 0 ? Math.min(CodeRenameField$width, Math.max(Math.fround(16 * 6), Math.fround(view.width - Math.fround(2 * 8)))) : CodeRenameField$width;
    let x = view.width > 0 ? Math.max(8, Math.min(at.x, Math.fround(Math.fround(view.width - width) - 8))) : at.x;
    let below = Math.fround(at.y + lineHeight);
    let above = Math.fround(below + CodeRenameField$height) > view.height && at.y >= CodeRenameField$height;
    let lowest = view.height >= Math.fround(2 * CodeRenameField$height) ? Math.fround(view.height - CodeRenameField$height) : view.height;
    let top = Math.max(0, Math.min(above ? Math.fround(at.y - CodeRenameField$height) : below, lowest));
    let entry = new TextEntry(rename.text, (typed: string) => act(() => rename.text = typed), SdkStrings.newName, null, false, false, null, false, () => act(() => rename.accept()), null, 'text', null, 'bodyL', true, true);
    let field = new Shortcut(new Focus(entry, stop, false, (focused: boolean) => rename.fieldFocusChanged(focused)), KeyChord.escape, () => act(() => rename.close()), true);
    return new Positioned(CodeFindBar.coat(context.theme, field, SizeValue.fromFloat(width)), top, null, null, x);
}

