import { BuildContext, Pinned, ScrollView, Size, SizeValue, StatefulComponent, UiComponent } from "../runtime-exports";
import { Sliver } from "./Sliver";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverExtents } from "./SliverExtents";
import { SliverGeometry } from "./SliverGeometry";
import { SliverSequence } from "./SliverSequence";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";

export class CustomScrollView extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CustomScrollView';
    _offset: number = 0;
    _viewport: Size = new Size();
    _built: SliverGeometry[] = [];
    _sequence: SliverSequence;
    _sliverContext: any = null;
    _extents: SliverExtents;
    _correction: number = 0;
    _delivered: number = 0;
    _cacheExtent: number = 250;
    _width!: SizeValue;
    _height!: SizeValue;
    _viewportGuess: number = 800;
    _crossAxisGuess: number = 800;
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

    get crossAxisGuess() {
        return this._crossAxisGuess;
    }

    set crossAxisGuess(value) {
        this._crossAxisGuess = value;
    }

    constructor(slivers?: any, props?: any) {
        super();
        this.slivers = slivers;
        this._sequence = new SliverSequence(slivers);
        this._extents = new SliverExtents($eq$delegates$bound(this, this.onMeasured));
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let $n0: SliverContext; 
        let sliverContext = ($n0 = new SliverContext(context.theme), $n0.extents = this._extents, $n0);
        this._sliverContext = sliverContext;
        this._extents.beginBuild();
        let laid = this.layOut(this._offset, sliverContext);
        let built: SliverGeometry[] = [];
        for (const sliver of $eq$collections$listWalk(laid)) $eq$collections$listAdd(built, sliver[1]);
        this._built = built;
        let content = null;
        if ($eq$collections$count(this.slivers) === 1) {
            let lone = $eq$collections$item(this.slivers, 0).build(laid[0][0], sliverContext.at(0, $eq$collections$item(this.slivers, 0)));
            if (lone instanceof Pinned) {
                let holder = SliverSequence.holder();
                holder.add(lone);
                content = holder;
            } else {
                content = lone;
            }
        } else {
            content = this._sequence.build(laid, sliverContext);
        }
        this._extents.endBuild();
        this._delivered = this._correction;
        return new ScrollView(content, 'vertical', { width: this.width, height: this.height, offsetCorrection: this._correction, onScrolled: $eq$delegates$bound(this, this.onScrolled), onViewportChanged: $eq$delegates$bound(this, this.onViewportChanged) });
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof CustomScrollView && (fresh = next, true)))) return;
        this.slivers = fresh.slivers;
        this._sequence = new SliverSequence(fresh.slivers);
        this._cacheExtent = fresh.cacheExtent;
        this._width = fresh.width;
        this._height = fresh.height;
        this._viewportGuess = fresh.viewportGuess;
        this._crossAxisGuess = fresh.crossAxisGuess;
    }

    layOut(offset: number, context: SliverContext) {
        let laid = this.layOutAt(offset, context);
        if (this._viewport.height <= 0) return laid;
        let extent = 0;
        for (const sliver of $eq$collections$listWalk(laid)) extent = Math.fround(extent + sliver[1].scrollExtent);
        let farthest = Math.max(0, Math.fround(extent - this._viewport.height));
        return offset > farthest ? this.layOutAt(farthest, context) : laid;
    }

    layOutAt(offset: number, context: SliverContext) {
        let viewport = this.mainAxisExtent();
        return this._sequence.layOut(new SliverConstraints(offset, 0, viewport, Math.fround(viewport + this.cacheExtent), viewport, this.cacheExtent, this.crossAxisExtent()), context);
    }

    mainAxisExtent() {
        if (this._viewport.height > 0) return this._viewport.height;
        let height: any; 
        return (($0) => (($0 != null && $0.kind === 'fixed') && (height = $0.value, true)))(this.height) ? height : this.viewportGuess;
    }

    crossAxisExtent() {
        if (this._viewport.width > 0) return this._viewport.width;
        let width: any; 
        return (($0) => (($0 != null && $0.kind === 'fixed') && (width = $0.value, true)))(this.width) ? width : this.crossAxisGuess;
    }

    onScrolled(offset: number) {
        if (Math.abs(Math.fround(this._correction - this._delivered)) >= 0.5) return;
        this._offset = offset;
        let laid = this.layOut(offset, this._sliverContext!);
        if (this.sameRanges(laid)) return;
        this.setState(() => {});
    }

    sameRanges(laid: any[]) {
        if (laid.length !== $eq$collections$count(this._built)) return false;
        for (let i = 0; i < laid.length; i = i + 1 | 0) if (!laid[i][1].buildsTheSameAs($eq$collections$item(this._built, i))) return false;
        return true;
    }

    onViewportChanged(viewport: Size) {
        if (Math.abs(Math.fround(viewport.width - this._viewport.width)) < 0.5 && Math.abs(Math.fround(viewport.height - this._viewport.height)) < 0.5) return;
        this.setState(() => this._viewport = viewport);
    }

    onMeasured(place: string, extent: number) {
        let stood = this._extents.stoodAt(place);
        let previous = this._extents.extentAt(place);
        if (stood == null || extent === previous) return;
        this._extents.keep(place, extent);
        if (stood.scrollOffset > 0 && previous <= Math.fround(stood.scrollOffset + stood.overlap)) {
            let grown = Math.fround(extent - previous);
            this._correction = Math.fround(this._correction + grown);
            this._offset = Math.max(0, Math.fround(this._offset + grown));
        }
        let laid = this.layOut(this._offset, this._sliverContext!);
        if (this.sameRanges(laid) && Math.abs(Math.fround(this._correction - this._delivered)) < 0.5) return;
        this.setState(() => {});
    }
}

