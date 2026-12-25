import { Box, BoxStyle, BuildContext, ColorToken, Positioned, SizeValue, Stack, StatelessComponent } from "../runtime-exports";

export class DashedOutline extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.DashedOutline';
    static dash: number = 4;
    static gap: number = 3;
    static thickness: number = 2;
    _width: number = 0;
    _height: number = 0;
    _tone: ColorToken = ColorToken.$zero();
    _sides: number = 0;

    constructor(width?: any, height?: any, tone?: any, sides?: any, props?: any) {
        super();
        this._width = width;
        this._height = height;
        this._tone = tone;
        this._sides = sides;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let dashes = new Stack();
        dashes.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill })));
        if ((this._sides & 1) !== 0) this.across(dashes, 0);
        if ((this._sides & 4) !== 0) this.across(dashes, Math.fround(this._height - DashedOutline.thickness));
        if ((this._sides & 8) !== 0) this.down(dashes, 0);
        if ((this._sides & 2) !== 0) this.down(dashes, Math.fround(this._width - DashedOutline.thickness));
        return dashes;
    }

    across(dashes: Stack, top: number) {
        for (let x = 0; x < this._width; x = Math.fround(x + Math.fround(DashedOutline.dash + DashedOutline.gap))) dashes.add(this.piece(Math.min(DashedOutline.dash, Math.fround(this._width - x)), DashedOutline.thickness, top, x));
    }

    down(dashes: Stack, start: number) {
        for (let y = 0; y < this._height; y = Math.fround(y + Math.fround(DashedOutline.dash + DashedOutline.gap))) dashes.add(this.piece(DashedOutline.thickness, Math.min(DashedOutline.dash, Math.fround(this._height - y)), y, start));
    }

    piece(width: number, height: number, top: number, start: number) {
        return new Positioned(new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height), background: this._tone })), top, null, null, start);
    }
}

