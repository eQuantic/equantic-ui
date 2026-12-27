import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { SliverGridLayout } from "./SliverGridLayout";

export class SliverGridTiles {
    constructor(mainAxisSpacing: number, crossAxisSpacing: number, childAspectRatio: number, mainAxisExtent: number | null) {
        this.mainAxisSpacing = 0;
        this.crossAxisSpacing = 0;
        this.childAspectRatio = 0;
        this.mainAxisExtent = null;
        if (!(mainAxisSpacing >= 0) || !Number.isFinite(mainAxisSpacing)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The spacing between two rows is a finite number of points, zero or more.', { paramName: 'mainAxisSpacing' });
        if (!(crossAxisSpacing >= 0) || !Number.isFinite(crossAxisSpacing)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The spacing between two columns is a finite number of points, zero or more.', { paramName: 'crossAxisSpacing' });
        if (!(childAspectRatio > 0) || !Number.isFinite(childAspectRatio)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A tile\'s aspect ratio, its cross-axis extent over its main-axis extent, is a finite number above zero.', { paramName: 'childAspectRatio' });
        let extent: any; 
        if ((extent = mainAxisExtent) != null && (!(extent >= 0) || !Number.isFinite(extent))) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A tile\'s main-axis extent is a finite number of points, zero or more, or null to follow the aspect ratio.', { paramName: 'mainAxisExtent' });
        this.mainAxisSpacing = mainAxisSpacing;
        this.crossAxisSpacing = crossAxisSpacing;
        this.childAspectRatio = childAspectRatio;
        this.mainAxisExtent = mainAxisExtent;
    }

    mainAxisSpacing!: number;
    crossAxisSpacing!: number;
    childAspectRatio!: number;
    mainAxisExtent!: number | null;

    layOut(crossAxisCount: number, crossAxisExtent: number) {
        let usable = Math.max(0, Math.fround(crossAxisExtent - Math.fround(this.crossAxisSpacing * Math.fround(crossAxisCount - 1 | 0))));
        let childCrossAxisExtent = Math.fround(usable / Math.fround(crossAxisCount));
        let childMainAxisExtent = this.mainAxisExtent ?? Math.fround(childCrossAxisExtent / this.childAspectRatio);
        return new SliverGridLayout(crossAxisCount, Math.fround(childMainAxisExtent + this.mainAxisSpacing), Math.fround(childCrossAxisExtent + this.crossAxisSpacing), childMainAxisExtent, childCrossAxisExtent);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridTiles';
    }
}

