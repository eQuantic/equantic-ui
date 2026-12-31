import { $CodeCommandValue, $IconsValue, $KeyboardConventionValue, Border, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, Icon, IconGlyph, KeyChord, LiveRegion, Row, Shortcut, SizeValue, Space, Text, TextEntry, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFind } from "./CodeFind";
import { CodeKeymap } from "./CodeKeymap";
import { FocusNode } from "./FocusNode";
import { IconButton } from "./IconButton";
import { SdkStrings } from "./SdkStrings";
import { count as $eq$collections$count } from "../../utils/collections";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { Focus } from "../focus-nodes";

export class CodeFindBar {
    static fieldWidth: number = 168;
    static oneRowWidth: number = 480;
    static besideField: number = 190;
    static leastFieldWidth: number = 80;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CodeFindBar.$slots === null) {
            if (CodeFindBar.$failure !== null) throw CodeFindBar.$failure;
            let $slots: any = CodeFindBar.$slots = {};
            try {
                $slots.conventions = null;
                $slots.conventions = ['apple', 'standard'];
            } catch ($error) {
                CodeFindBar.$slots = null;
                throw CodeFindBar.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Components.CodeFindBar', $error);
            }
        }
        return CodeFindBar.$slots;
    }

    static get conventions(): $KeyboardConventionValue[] {
        return CodeFindBar.$init().conventions;
    }

    static set conventions(value: $KeyboardConventionValue[]) {
        CodeFindBar.$init().conventions = value;
    }

    static build(context: BuildContext, editor: CodeEditorController, available: number, field: FocusNode, act: (action: () => void) => void) {
        let theme = context.theme;
        let find = editor.find;
        let replacing = find.isReplacing;
        let narrow = available > 0 && available < CodeFindBar.oneRowWidth;
        let fieldWidth = narrow ? Math.max(CodeFindBar.leastFieldWidth, Math.min(CodeFindBar.fieldWidth, Math.fround(available - CodeFindBar.besideField))) : CodeFindBar.fieldWidth;
        let row = new Row(4, 'start', 'center', false, null, null, { cross: 'center' });
        if (!editor.readOnly) row.add(CodeFindBar.press(replacing ? 'chevronDown' : 'chevronRight', SdkStrings.toggleReplace, () => act(() => find.isReplacing = !replacing)));
        row.add(new Shortcut(new Focus(new Box(new BoxStyle({ width: fieldWidth }), new TextEntry(find.search.text, (typed: string) => act(() => find.search = $eq$withPatch(find.search, { text: typed })), SdkStrings.find, SdkStrings.find, false, false, find.error, !(find.error == null), () => act(() => find.next()), 'text', null, 'bodyL', true)), field, true), new KeyChord('Enter', 1), () => act(() => find.previous()), true));
        let choices = new Row(4, 'start', 'center', false, null, null, { cross: 'center' });
        choices.add(CodeFindBar.choice('Aa', SdkStrings.matchCase, find.search.matchCase, () => act(() => find.search = $eq$withPatch(find.search, { matchCase: !find.search.matchCase }))));
        choices.add(CodeFindBar.choice('ab', SdkStrings.wholeWord, find.search.wholeWord, () => act(() => find.search = $eq$withPatch(find.search, { wholeWord: !find.search.wholeWord }))));
        choices.add(CodeFindBar.choice('.*', SdkStrings.useRegex, find.search.isRegex, () => act(() => find.search = $eq$withPatch(find.search, { isRegex: !find.search.isRegex }))));
        if (!narrow) row.add(choices);
        row.add(new LiveRegion(new Text(CodeFindBar.counted(find), 'labelSmall', theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { tabular: true })));
        row.add(CodeFindBar.press('chevronUp', SdkStrings.previousMatch, () => act(() => find.previous())));
        row.add(CodeFindBar.press('chevronDown', SdkStrings.nextMatch, () => act(() => find.next())));
        row.add(CodeFindBar.press('close', SdkStrings.closeFind, () => act(() => find.close())));
        let bar = new Column(4);
        bar.add(row);
        if (narrow) bar.add(choices);
        let error: any; 
        if ((error = find.error) != null) bar.add(new LiveRegion(new Box(new BoxStyle({ maxWidth: Math.fround(CodeFindBar.oneRowWidth - Math.fround(2 * 16)) }), new Text(error, 'labelSmall', theme.colors('destructive').base))));
        if (replacing) bar.add(CodeFindBar.replacement(editor, fieldWidth, act));
        return CodeFindBar.keyed(CodeFindBar.coat(theme, bar, SizeValue.hug), editor, CodeFindBar.isFind, act);
    }

    static coat(theme: any, child: VisualNode, width: SizeValue) {
        return new Box(new BoxStyle({ width: width, background: theme.surface, foreground: theme.textPrimary, border: new Border(1, theme.border), cornerRadius: new CornerRadii(theme.shape('medium')), padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)), elevation: 2 }), child);
    }

    static keyed(child: VisualNode, editor: CodeEditorController, which: (value: $CodeCommandValue) => boolean, act: (action: () => void) => void) {
        let keyed = child;
        for (const convention of CodeFindBar.conventions) {
            for (const binding of $eq$collections$sequenceWalk(CodeKeymap.bindings(editor, convention))) {
                if (!(binding.first == null) || !which(binding.command)) continue;
                let chord = binding.chord;
                keyed = new Shortcut(keyed, chord, () => act(() => CodeKeymap.handle(editor, chord.key, chord.modifiers, convention)), true, editor.canExecute(binding.command), convention);
            }
        }
        return keyed;
    }

    static opens(command: $CodeCommandValue) {
        return (command === 'find' || command === 'findReplace');
    }

    static isFind(command: $CodeCommandValue) {
        return CodeFindBar.opens(command) || (((((((command === 'findNext' || command === 'findPrevious') || command === 'toggleFindMatchCase') || command === 'toggleFindWholeWord') || command === 'toggleFindRegex') || command === 'replaceOne') || command === 'replaceAll') || command === 'selectAllMatches');
    }

    static replacement(editor: CodeEditorController, fieldWidth: number, act: (action: () => void) => void) {
        let find = editor.find;
        let row = new Row(4, 'start', 'center', false, null, null, { cross: 'center' });
        row.add(new Shortcut(new Box(new BoxStyle({ width: fieldWidth }), new TextEntry(find.replacement, (typed: string) => act(() => find.replacement = typed), SdkStrings.replace, SdkStrings.replace, false, false, null, false, () => act(() => find.replace()), 'text', null, 'bodyL')), new KeyChord('Enter', 4), () => act(() => find.replaceAll()), true, true, 'apple'));
        row.add(new Button(VisualNode.fromString(SdkStrings.replace), 'ghost', 'small', () => act(() => find.replace())));
        row.add(new Button(VisualNode.fromString(SdkStrings.replaceAll), 'ghost', 'small', () => act(() => find.replaceAll())));
        return row;
    }

    static counted(find: CodeFind) {
        if (find.search.text.length === 0) return '';
        let count = $eq$collections$count(find.matches);
        if (count === 0) return SdkStrings.noMatches;
        let current = find.current;
        return SdkStrings.matchPosition(current < 0 ? '?' : `${$eq$text$plain(current + 1 | 0, 'int32')}`, `${$eq$text$plain(count, 'int32')}`);
    }

    static press(icon: $IconsValue, label: string, pressed: () => void) {
        return new IconButton(new Icon(IconGlyph.fromIcons(icon)), label, 'standard', 'small', pressed);
    }

    static choice(mark: string, label: string, on: boolean, pressed: () => void) {
        return new IconButton(new Text(mark, 'labelSmall'), label, on ? 'tonal' : 'standard', 'small', pressed, null, new Text(mark, 'labelSmall'), false, on);
    }
}

