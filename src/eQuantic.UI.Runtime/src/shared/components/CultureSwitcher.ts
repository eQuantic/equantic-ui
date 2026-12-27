import { $SizeVariantValue, Box, BuildContext, StatelessComponent, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { CultureOption } from "./CultureOption";
import { Menu } from "./Menu";
import { MenuItem } from "./MenuItem";
import { SegmentedControl } from "./SegmentedControl";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { provideService as $eq$services$provide } from "../../utils/services";
import { WebCultureController as $WebCultureController } from "../devices/culture-controller";

export class CultureSwitcher extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.CultureSwitcher';
    declare options: CultureOption[];
    declare style: any;
    declare size: $SizeVariantValue;
    declare shape: string;
    declare icon: any;
    declare onChanged: ((string: string) => void) | null;

    constructor(options?: any, style: any = null, icon: any = null, size: any = 'small', shape: any = 'auto', onChanged: any = null, props?: any) {
        super();
        if (this.size === undefined) this.size = 'small';
        if (this.shape === undefined) this.shape = 'auto';
        this.options = options;
        this.style = style;
        this.icon = icon;
        this.size = size;
        this.shape = shape;
        this.onChanged = onChanged;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        if ($eq$collections$count(this.options) === 0) return new Box();
        let controller = context.getService($eq$services$provide('ICultureController', () => new $WebCultureController(), 'singleton'));
        let current = controller?.uICulture ?? '';
        let selected = 0;
        for (let i = 0; i < $eq$collections$count(this.options); i = i + 1 | 0) {
            if ($eq$collections$item(this.options, i).name === current) {
                selected = i;
                break;
            }
            if (CultureSwitcher.languageOf($eq$collections$item(this.options, i).name) === CultureSwitcher.languageOf(current)) selected = i;
        }
        if (this.shape !== 'menu' && (this.shape === 'segments' || $eq$collections$count(this.options) <= 3)) {
            let labels: string[] = [];
            for (const option of $eq$collections$sequenceWalk(this.options)) $eq$collections$listAdd(labels, option.label);
            return new SegmentedControl(labels, selected, (index: number) => this.switch(controller, index), this.style, null, false, this.size);
        }
        let items: MenuItem[] = [];
        for (const option of $eq$collections$sequenceWalk(this.options)) {
            let flag: any; 
            $eq$collections$listAdd(items, new MenuItem((($0) => (($0 != null && $0.length > 0) && (flag = $0, true)))(option.flag) ? `${flag}  ${option.label}` : option.label));
        }
        let chosen = $eq$collections$item(this.options, selected);
        let code: any; 
        return new Menu(new Button(VisualNode.fromString((($0) => (($0 != null && $0.length > 0) && (code = $0, true)))(chosen.short) ? code : chosen.label), 'ghost', this.size, null, null, this.icon), items, (index: number) => this.switch(controller, index));
    }

    switch(controller: any, index: number) {
        if (index < 0 || index >= $eq$collections$count(this.options)) return;
        let option = $eq$collections$item(this.options, index);
        controller?.apply(option.name, option.name);
        this.onChanged?.(option.name);
    }

    static languageOf(name: string) {
        let cut = name.indexOf('-');
        return cut < 0 ? name : name.slice(0, cut);
    }
}

