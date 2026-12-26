import { $eq, Box, BoxStyle, BuildContext, Draggable, PartStyle, Positioned, Pressable, Stack, StatelessComponent, SwitchParts } from "../runtime-exports";
import { SelectionParts$around } from "./SelectionParts$around";
import { SelectionParts$lay } from "./SelectionParts$lay";
import { SelectionParts$layers } from "./SelectionParts$layers";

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
        let layers = SelectionParts$layers(theme, this.style, (slot) => slot.switch);
        let parts = SelectionParts$lay(layers, context.density === 'compact', (set) => set.rest, (set) => set.compact, $eq.delegates.bound(SwitchParts, SwitchParts.merge), this.on ? (set) => set.selected : null);
        let track = (parts?.track ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
        let handle = (parts?.handle ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
        let width = track.width.value;
        let height = track.height.value;
        let side = Math.fround(Math.fround(height - handle.width.value) / 2);
        let top = Math.fround(Math.fround(height - handle.height.value) / 2);
        let travel = Math.fround(width - height);
        let thumb = SelectionParts$around(new Box(handle), handle.width.value, handle.height.value, (parts?.stateLayer ?? null), theme, this.disabled);
        let draggableThumb = this.disabled ? thumb : new Draggable(thumb, (offset: number) => this.release(offset, travel), 'horizontal', this.on ? -travel : 0, this.on ? 0 : travel);
        let stack = new Stack('topStart', { width: width, height: height });
        stack.add(new Box(track));
        stack.add(this.on ? new Positioned(draggableThumb, top, side) : new Positioned(draggableThumb, top, null, null, side));
        return new Pressable(stack, this.disabled ? null : this.onChanged, { disabled: this.disabled, role: 'switch', selected: this.on, label: this.label });
    }

    release(offset: number, travel: number) {
        let next = this.on ? offset > Math.fround(-travel / 2) : offset >= Math.fround(travel / 2);
        if (next !== this.on) this.onChanged?.();
    }
}

