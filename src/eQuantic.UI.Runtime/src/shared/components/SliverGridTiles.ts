import { $eq, Space } from "../runtime-exports";
import { SliverContext } from "./SliverContext";
import { SliverGridLayout } from "./SliverGridLayout";

export class SliverGridTiles {
    constructor(mainAxisSpacing: Space, crossAxisSpacing: Space, childAspectRatio: number, mainAxisExtent: number | null) {
        this.mainAxisSpacing = new Space();
        this.crossAxisSpacing = new Space();
        this.childAspectRatio = 0;
        this.mainAxisExtent = null;
        if (!(mainAxisSpacing.value >= 0) || !Number.isFinite(mainAxisSpacing.value)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The spacing between two rows is a finite number of points, zero or more.', { paramName: 'mainAxisSpacing' });
        if (!(crossAxisSpacing.value >= 0) || !Number.isFinite(crossAxisSpacing.value)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The spacing between two columns is a finite number of points, zero or more.', { paramName: 'crossAxisSpacing' });
        if (!(childAspectRatio > 0) || !Number.isFinite(childAspectRatio)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A tile\'s aspect ratio, its cross-axis extent over its main-axis extent, is a finite number above zero.', { paramName: 'childAspectRatio' });
        let extent: any; 
        if ((extent = mainAxisExtent) != null && (!(extent >= 0) || !Number.isFinite(extent))) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A tile\'s main-axis extent is a finite number of points, zero or more, or null to follow the aspect ratio.', { paramName: 'mainAxisExtent' });
        this.mainAxisSpacing = mainAxisSpacing;
        this.crossAxisSpacing = crossAxisSpacing;
        this.childAspectRatio = childAspectRatio;
        this.mainAxisExtent = mainAxisExtent;
    }

    mainAxisSpacing!: Space;
    crossAxisSpacing!: Space;
    childAspectRatio!: number;
    mainAxisExtent!: number | null;

    layOut(crossAxisCount: number, crossAxisExtent: number, context: SliverContext) {
        let betweenRows = context.theme.spacing.resolve(this.mainAxisSpacing);
        let betweenColumns = context.theme.spacing.resolve(this.crossAxisSpacing);
        let usable = Math.max(0, Math.fround(crossAxisExtent - Math.fround(betweenColumns * Math.fround(crossAxisCount - 1 | 0))));
        let childCrossAxisExtent = Math.fround(usable / Math.fround(crossAxisCount));
        let childMainAxisExtent = this.mainAxisExtent ?? Math.fround(childCrossAxisExtent / this.childAspectRatio);
        return new SliverGridLayout(crossAxisCount, Math.fround(childMainAxisExtent + betweenRows), Math.fround(childCrossAxisExtent + betweenColumns), childMainAxisExtent, childCrossAxisExtent);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridTiles';
    }
}

