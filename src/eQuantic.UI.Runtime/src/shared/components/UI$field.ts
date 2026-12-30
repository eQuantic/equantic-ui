import { $SizeVariantValue, InputTheme, VisualNode } from "../runtime-exports";
import { Field } from "./Field";

export function UI$field(child: VisualNode, title: VisualNode | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, leading: VisualNode | null = null, trailing: VisualNode | null = null, prefix: VisualNode | null = null, suffix: VisualNode | null = null, placeholder: VisualNode | null = null, counter: VisualNode | null = null, populated: boolean | null = null, disabled: boolean = false, readOnly: boolean = false, titleHidden: boolean = false, size: $SizeVariantValue | null = null, style: InputTheme | null = null, titleNames: boolean = true, multiline: boolean = false, containerBuilder: ((value: VisualNode) => VisualNode) | null = null, key: string | null = null) {
    return new Field(child, title, helper, error, leading, trailing, prefix, suffix, placeholder, counter, populated, disabled, readOnly, titleHidden, size, style, titleNames, multiline, containerBuilder, { key: key });
}

