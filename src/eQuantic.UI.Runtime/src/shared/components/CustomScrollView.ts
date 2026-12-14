import { $eq, BuildContext, Column, ScrollView, SizeValue, StatefulComponent, UiComponent } from "../runtime-exports";
import { Sliver } from "./Sliver";
import { SliverConstraints } from "./SliverConstraints";
import { SliverGeometry } from "./SliverGeometry";

export class CustomScrollView extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CustomScrollView';
    _offset: number = 0;
    _viewport: number = 0;
    _built: SliverGeometry[] = [];
    _cacheExtent: number = 250;
    _width!: SizeValue;
    _height!: SizeValue;
    _viewportGuess: number = 800;
    declare slivers: Sliver[];

    get cacheExtent() {
        return this._cacheExtent;
    }

    set cacheExtent(value) {
        this._cacheExtent = value;
    }

    get width() {
        return this._width;
    }

    set width(value) {
        this._width = value;
    }

    get height() {
        return this._height;
    }

    set height(value) {
        this._height = value;
    }

    get viewportGuess() {
        return this._viewportGuess;
    }

    set viewportGuess(value) {
        this._viewportGuess = value;
    }

    constructor(slivers?: any, props?: any) {
        super();
        if (slivers !== undefined) this.slivers = slivers;
        this.slivers = slivers;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let laid = this.layOut(this._offset, this.viewport());
        let built: SliverGeometry[] = [];
        for (const sliver of $eq.collections.listWalk(laid)) $eq.collections.listAdd(built, sliver[1]);
        this._built = built;
        let content = null;
        if ($eq.collections.count(this.slivers) === 1) content = $eq.collections.item(this.slivers, 0).build(laid[0][0]); else {
            let stacked = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
            for (let i = 0; i < $eq.collections.count(this.slivers); i = i + 1 | 0) stacked.add($eq.collections.item(this.slivers, i).build(laid[i][0]));
            content = stacked;
        }
        return new ScrollView(content, 'vertical', { width: this.width, height: this.height, onScrolled: $eq.delegates.bound(this, this.onScrolled).bind(this), onViewportChanged: $eq.delegates.bound(this, this.onViewportChanged).bind(this) });
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof CustomScrollView && (fresh = next, true)))) return;
        this.slivers = fresh.slivers;
        this._cacheExtent = fresh.cacheExtent;
        this._width = fresh.width;
        this._height = fresh.height;
        this._viewportGuess = fresh.viewportGuess;
    }

    layOut(offset: number, viewport: number) {
        let laid: [SliverConstraints, SliverGeometry][] = [];
        let start = 0;
        for (const sliver of $eq.collections.sequenceWalk(this.slivers)) {
            let gap = Math.max(0, Math.fround(start - offset));
            let constraints = new SliverConstraints(Math.max(0, Math.fround(offset - start)), Math.max(0, Math.fround(viewport - gap)), Math.max(0, Math.fround(Math.fround(viewport + this.cacheExtent) - gap)), viewport, this.cacheExtent);
            let geometry = sliver.layout(constraints);
            $eq.collections.listAdd(laid, [constraints, geometry]);
            start = Math.fround(start + geometry.scrollExtent);
        }
        return laid;
    }

    viewport() {
        return this._viewport > 0 ? this._viewport : this.viewportGuess;
    }

    onScrolled(offset: number) {
        this._offset = offset;
        let laid = this.layOut(offset, this.viewport());
        if (this.sameRanges(laid)) return;
        this.setState(() => {});
    }

    sameRanges(laid: any[]) {
        if (laid.length !== $eq.collections.count(this._built)) return false;
        for (let i = 0; i < laid.length; i = i + 1 | 0) if (laid[i][1].firstBuilt !== $eq.collections.item(this._built, i).firstBuilt || laid[i][1].lastBuilt !== $eq.collections.item(this._built, i).lastBuilt) return false;
        return true;
    }

    onViewportChanged(viewport: number) {
        if (Math.abs(Math.fround(viewport - this._viewport)) < 0.5) return;
        this.setState(() => this._viewport = viewport);
    }
}

