import { BuildContext, SizeValue, StatelessComponent, VisualNode } from "../runtime-exports";
import { CustomScrollView } from "./CustomScrollView";
import { SliverList } from "./SliverList";

export class ListView extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.ListView';
    declare count: number;
    declare itemExtent: number;
    declare itemBuilder: (value: number) => VisualNode;
    declare overscan: number;
    declare width: SizeValue;
    declare height: SizeValue;

    constructor(count?: any, itemExtent?: any, itemBuilder?: any, width: any = SizeValue.$zero(), height: any = SizeValue.$zero(), overscan: any = 3, props?: any) {
        super();
        if (count !== undefined) this.count = count;
        if (itemExtent !== undefined) this.itemExtent = itemExtent;
        if (itemBuilder !== undefined) this.itemBuilder = itemBuilder;
        if (width !== undefined) this.width = width;
        if (height !== undefined) this.height = height;
        if (overscan !== undefined) this.overscan = overscan;
        if (this.count === undefined) this.count = 0;
        if (this.itemExtent === undefined) this.itemExtent = 0;
        if (this.overscan === undefined) this.overscan = 0;
        if (this.width === undefined) this.width = SizeValue.$zero();
        if (this.height === undefined) this.height = SizeValue.$zero();
        this.count = count;
        this.itemExtent = itemExtent;
        this.itemBuilder = itemBuilder;
        this.width = width;
        this.height = height;
        this.overscan = overscan;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        return new CustomScrollView(this.count === 0 || this.itemExtent <= 0 ? [new SliverList(0, this.itemBuilder, 1)] : [new SliverList(this.count, this.itemBuilder, this.itemExtent)], { width: this.width, height: this.height, cacheExtent: Math.fround(Math.fround(this.overscan) * Math.max(0, this.itemExtent)), viewportGuess: Math.fround(Math.max(0, this.itemExtent) * 12) });
    }
}

