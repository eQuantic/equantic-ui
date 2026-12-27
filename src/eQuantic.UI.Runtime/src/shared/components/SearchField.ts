import { Box, BoxStyle, BuildContext, Icon, IconGlyph, InputTheme, PartStyle, Pressable, StatelessComponent, Text, TextEntry, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { Field } from "./Field";
import { SdkStrings } from "./SdkStrings";

export class SearchField extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.SearchField';
    declare query: string;
    declare onChanged: ((string: string) => void) | null;
    declare placeholder: string;
    declare onSubmit: (() => void) | null;
    declare style: any;

    constructor(query?: any, onChanged: any = null, placeholder: any = null, onSubmit: any = null, style: any = null, props?: any) {
        super();
        this.query = query;
        this.onChanged = onChanged;
        this.placeholder = placeholder ?? SdkStrings.searchPlaceholder;
        this.onSubmit = onSubmit;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let themed = InputTheme.merge(InputTheme.default, theme.input)!;
        let style = InputTheme.merge(InputTheme.merge(themed.search, this.style), (this.style?.search ?? null));
        let slot = InputTheme.merge(themed, style)!;
        let entry = new TextEntry(this.query, this.onChanged, this.placeholder.length > 0 ? this.placeholder : null, this.placeholder, false, false, null, false, this.onSubmit, null, 'text', null, null, false, false, 1, false);
        return new Field(entry, null, null, null, new Icon(IconGlyph.fromIcons('search')), this.query.length > 0 ? this.clearButton(context, slot) : null, null, null, this.placeholder.length > 0 ? new Text(this.placeholder) : null, null, null, false, false, false, 'medium', style, true, false, null, { trailingDressed: true });
    }

    clearButton(context: BuildContext, slot: InputTheme) {
        let look = slot.rest?.trailing ?? new PartStyle();
        let box = look.applyTo(new BoxStyle({ width: 48, height: ControlMetrics$height(context, 'medium', slot.controls) }), context.theme);
        return new Pressable(new Box(box, VisualNodeExtensions.centered(new Icon(IconGlyph.fromIcons('close')))), () => this.onChanged?.(''), SdkStrings.clearSearch);
    }
}

