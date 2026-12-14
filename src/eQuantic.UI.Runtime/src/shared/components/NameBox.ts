import { $TypeRoleValue, Box, BoxStyle, BuildContext, EdgeInsets, Point, Size, SizeValue, StatefulComponent, Text, UiComponent } from "../runtime-exports";
import { CodeGrid } from "./CodeGrid";
import { EntryDecorator } from "./EntryDecorator";
import { EntryLines } from "./EntryLines";
import { SdkStrings } from "./SdkStrings";
import { SheetController } from "./SheetController";
import { SheetPalette } from "./SheetPalette";
import { SheetSubscription } from "./SheetSubscription";

export class NameBox extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.NameBox';
    static defaultWidth: number = 96;
    static boxType: $TypeRoleValue = 'bodyM';
    _config: NameBox;
    _rebuild: () => void;
    _subscription: SheetSubscription;
    _decorator: EntryDecorator;

    static get padding() {
        return EdgeInsets.symmetric(8, 5);
    }

    declare controller: SheetController;
    declare width: SizeValue;

    constructor(controller?: any, props?: any) {
        super();
        if (controller !== undefined) this.controller = controller;
        if (this.width === undefined) this.width = SizeValue.fixed(NameBox.defaultWidth);
        this.controller = controller;
        this._config = this;
        this._rebuild = () => this.setState(() => {});
        this._subscription = new SheetSubscription(this._rebuild, NameBox.place, NameBox.leave);
        this._decorator = new EntryDecorator(this._rebuild, () => false);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let palette = SheetPalette.of(theme);
        let type = theme.type(NameBox.boxType);
        let padding = NameBox.padding;
        let box = this.controller.nameBox;
        let measure = (text: string) => context.measureText(text, type);
        box.grid = new CodeGrid(new Point(padding.start, padding.top), new Size(4, type.lineHeight), undefined, measure);
        let shown = box.typing ? box.entry.document.line(0) : this.label();
        let text = box.typing ? new EntryLines(box.entry, box.grid, Point.zero, NameBox.boxType, palette, true, []) : new Box(new BoxStyle({ padding: padding }), new Text(shown, NameBox.boxType, palette.cellText, 1));
        let height = Math.fround(Math.fround(type.lineHeight + padding.top) + padding.bottom);
        return this._decorator.decorate(theme, this.controller, box, text, measure(shown), height, padding, this._config.width, SdkStrings.nameBox, box.invalid ? SdkStrings.invalidReference : null);
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof NameBox && (fresh = next, true)))) return;
        this._subscription.follow(fresh.controller);
        this.controller = fresh.controller;
        this._config = fresh;
    }

    onMount() {
        return this._subscription.listen(this.controller);
    }

    onUnmount() {
        return this._subscription.listen(null);
    }

    static place(controller: SheetController) {
        return controller.nameBox.placed();
    }

    static leave(controller: SheetController) {
        return controller.nameBox.removed();
    }

    label() {
        let selection = this.controller.selection;
        return this.controller.selecting ? SdkStrings.rangeSize(selection.rowCount, selection.colCount) : this.controller.activeCell.toA1();
    }
}

