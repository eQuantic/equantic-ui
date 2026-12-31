import { $DensityValue, BuildContext, StatefulComponent, UiComponent, VisualNode } from "../runtime-exports";
import { equalsInstance as $eq$equalsInstance } from "../../utils/equals";
import { throwIfNull as $eq$guard$throwIfNull } from "../../utils/guards";
import { sameKey as $eq$collections$sameKey } from "../../utils/key-equality";
import { held as $eq$held } from "../../utils/marks";

export class Memo extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Primitives.Memo';
    _builder: () => VisualNode;
    _built: any = null;
    _builtFrom: any = null;
    _theme: any = null;
    _density: $DensityValue = 'comfortable';
    _typeScale: any = null;
    declare value: any;

    constructor(value?: any, builder?: any, props?: any) {
        super();
        $eq$guard$throwIfNull($eq$held(builder, 'System.Func`1[eQuantic.UI.Primitives.VisualNode]'), 'builder');
        this.value = value;
        this._builder = builder;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let density: $DensityValue = context.density;
        let typeScale = context.typeScale;
        let kept: any; let at: any; 
        if ((kept = this._built) != null && (at = this.mountedAt) != null && !at.owner.rebuildingAll && $eq$collections$sameKey(this.value, this._builtFrom) && (theme === this._theme) && density === this._density && $eq$equalsInstance(typeScale, this._typeScale)) {
            return kept;
        }
        let built = this._builder();
        this._built = built;
        this._builtFrom = this.value;
        this._theme = theme;
        this._density = density;
        this._typeScale = typeScale;
        return built;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof Memo && (fresh = next, true)))) return;
        this.value = fresh.value;
        this._builder = fresh._builder;
    }
}

