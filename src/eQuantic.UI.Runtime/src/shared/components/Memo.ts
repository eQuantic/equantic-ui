import { $eq, BuildContext, StatefulComponent, UiComponent, VisualNode } from "../runtime-exports";

export class Memo extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Primitives.Memo';
    declare _builder: any;
    _built: any = null;
    _builtFrom: any = null;
    _theme: any = null;
    _density: any = 'comfortable';
    _typeScale: any = null;
    declare value: any;

    constructor(value?: any, builder?: any, props?: any) {
        super();
        this.value = value;
        this._builder = builder;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    adoptConfig(next: UiComponent) {
        if (!(next instanceof Memo)) return;
        this.value = next.value;
        this._builder = next._builder;
    }

    build(context: BuildContext): VisualNode {
        let theme = context.theme;
        let density = context.density;
        let typeScale = context.typeScale;
        let kept: any; let at: any;
        if ((kept = this._built) != null && (at = this.mountedAt) != null && !at.owner.rebuildingAll && $eq.equals(this.value, this._builtFrom) && (theme === this._theme) && density === this._density && typeScale.equals(this._typeScale)) {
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
}
