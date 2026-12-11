import { InputTheme, OptionGroup, Select, VisualNode } from "../runtime-exports";

export function UI$select(options: string[] | null = null, selectedIndex: number = -1, onChanged: ((int: number) => void) | null = null, hint: VisualNode | null = null, groups: OptionGroup[] | null = null, style: InputTheme | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, title: VisualNode | null = null, semanticLabel: string | null = null, titleHidden: boolean = false) {
    return new Select(options, selectedIndex, onChanged, hint, groups, style, optionBuilder, title, semanticLabel, { titleHidden: titleHidden });
}

