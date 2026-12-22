import { $DensityValue, Box, BoxStyle, BuildContext, CornerRadii, Draggable, Positioned, Pressable, SelectionControlsTheme, Sizing, Stack, StatelessComponent } from "../runtime-exports";
import { ControlMetrics$atDensity } from "./ControlMetrics$atDensity";

export class Switch extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Switch';
    declare on: boolean;
    declare onChanged: (() => void) | null;
    declare disabled: boolean;
    declare label: any;
    declare style: any;

    constructor(on?: any, onChanged: any = null, style: any = null, props?: any) {
        super();
        if (on !== undefined) this.on = on;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (style !== undefined) this.style = style;
        if (this.on === undefined) this.on = false;
        if (this.disabled === undefined) this.disabled = false;
        this.on = on;
        this.onChanged = onChanged;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = SelectionControlsTheme.merge(theme.selectionControls, this.style);
        let trackFill = this.on ? theme.colors('primary').base : slot?.switchOffTrack ?? theme.borderStrong;
        if (this.disabled) trackFill = trackFill.withOpacity(theme.disabledOpacity);
        let density: $DensityValue = context.density;
        let width = ControlMetrics$atDensity((slot?.switchWidth ?? null), density) ?? Sizing.switchWidth(density);
        let height = ControlMetrics$atDensity((slot?.switchHeight ?? null), density) ?? Sizing.switchHeight(density);
        let knob = ControlMetrics$atDensity((slot?.switchThumb ?? null), density) ?? Sizing.switchThumb(density);
        let inset = slot?.switchInset ?? 3;
        let travel = Math.fround(Math.fround(width - knob) - Math.fround(inset * 2));
        let track = new Box(new BoxStyle({ width: width, height: height, background: trackFill, cornerRadius: new CornerRadii(theme.shape('full')) }));
        let thumb = new Box(new BoxStyle({ width: knob, height: knob, background: slot?.thumbFill ?? theme.surface, cornerRadius: new CornerRadii(theme.shape('full')), elevation: slot?.switchThumbElevation ?? 1 }));
        let draggableThumb = this.disabled ? thumb : new Draggable(thumb, (offset: number) => this.release(offset, travel), 'horizontal', this.on ? -travel : 0, this.on ? 0 : travel);
        let stack = new Stack();
        stack.add(track);
        stack.add(this.on ? new Positioned(draggableThumb, inset, inset) : new Positioned(draggableThumb, inset, null, null, inset));
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
        return new Pressable(($n0 = stack, $n1 = this.disabled ? null : this.onChanged, $n2 = this.disabled, $n3 = this.on, $n4 = this.label, $n0), $n1, $n4, $n3, $n2, null, 'switch');
    }

    release(offset: number, travel: number) {
        let next = this.on ? offset > Math.fround(-travel / 2) : offset >= Math.fround(travel / 2);
        if (next !== this.on) this.onChanged?.();
    }
}

