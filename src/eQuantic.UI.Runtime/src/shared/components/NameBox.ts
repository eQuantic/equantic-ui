import { $TypeRoleValue, Box, BoxStyle, BuildContext, EdgeInsets, Point, Size, SizeValue, Space, Text } from "../runtime-exports";
import { CodeGrid } from "./CodeGrid";
import { EntryDecorator } from "./EntryDecorator";
import { EntryLines } from "./EntryLines";
import { SdkStrings } from "./SdkStrings";
import { SheetController } from "./SheetController";
import { SheetPalette } from "./SheetPalette";
import { SheetView } from "./SheetView";

export class NameBox extends SheetView {
    static $typeId = 'eQuantic.UI.Spreadsheets.NameBox';
    static defaultWidth: number = 96;
    static boxType: $TypeRoleValue = 'bodyM';
    _config: NameBox;
    _decorator: EntryDecorator;

    static get padding() {
        return EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(5));
    }

    declare width: SizeValue;

    constructor(controller?: any, props?: any) {
        const $$width: SizeValue = SizeValue.fixed(NameBox.defaultWidth);
        super(controller, NameBox.place, NameBox.leave);
        if (this.width === undefined) this.width = $$width;
        this._config = this;
        this._decorator = new EntryDecorator(this.rebuild, () => false);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let palette = SheetPalette.of(theme);
        let type = theme.type(NameBox.boxType);
        let padding = NameBox.padding;
        let insets = padding.resolve(theme.spacing);
        let box = this.controller.nameBox;
        let measure = (text: string) => context.measureText(text, type);
        box.grid = new CodeGrid(new Point(insets.start, insets.top), new Size(4, type.lineHeight), undefined, measure);
        let shown = box.typing ? box.entry.document.line(0) : this.label();
        let text = box.typing ? new EntryLines(box.entry, box.grid, Point.zero, NameBox.boxType, palette, true, []) : new Box(new BoxStyle({ padding: padding }), new Text(shown, NameBox.boxType, palette.cellText, 1));
        let height = Math.fround(type.lineHeight + insets.vertical);
        return this._decorator.decorate(theme, this.controller, box, text, measure(shown), height, padding, this._config.width, SdkStrings.nameBox, box.invalid ? SdkStrings.invalidReference : null);
    }

    adopts(fresh: SheetView) {
        let box: any; 
        if (!((fresh instanceof NameBox && (box = fresh, true)))) return false;
        this._config = box;
        return true;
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

