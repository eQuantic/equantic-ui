import { InputTheme, VisualNode } from "../runtime-exports";
import { OptionGroup } from "./OptionGroup";
import { Select } from "./Select";

export function UI$select(options: string[] | null = null, selectedIndex: number = -1, onChanged: ((int: number) => void) | null = null, hint: VisualNode | null = null, groups: OptionGroup[] | null = null, style: InputTheme | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, title: VisualNode | null = null, semanticLabel: string | null = null, titleHidden: boolean = false, disabled: boolean = false, key: string | null = null) {
    return new Select(options, selectedIndex, onChanged, hint, groups, style, optionBuilder, title, semanticLabel, titleHidden, disabled, { key: key });
}

