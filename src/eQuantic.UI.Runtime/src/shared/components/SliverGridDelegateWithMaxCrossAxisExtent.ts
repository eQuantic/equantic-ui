import { $eq, Space } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGridTiles } from "./SliverGridTiles";
import { SliverGridDelegate } from "./SliverGridDelegate";

export class SliverGridDelegateWithMaxCrossAxisExtent extends SliverGridDelegate {
    constructor(maxCrossAxisExtent: number, mainAxisSpacing: Space = new Space(), crossAxisSpacing: Space = new Space(), childAspectRatio: number = 1, mainAxisExtent: number | null = null) {
        super();
        this._tiles = null!;
        this.maxCrossAxisExtent = 0;
        if (!(maxCrossAxisExtent > 0)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The widest a tile may be is above zero.', { paramName: 'maxCrossAxisExtent' });
        this.maxCrossAxisExtent = maxCrossAxisExtent;
        this._tiles = new SliverGridTiles(mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent);
    }

    _tiles!: SliverGridTiles;
    maxCrossAxisExtent!: number;

    get mainAxisSpacing(): Space {
        return this._tiles.mainAxisSpacing;
    }

    get crossAxisSpacing(): Space {
        return this._tiles.crossAxisSpacing;
    }

    get childAspectRatio(): number {
        return this._tiles.childAspectRatio;
    }

    get mainAxisExtent(): number | null {
        return this._tiles.mainAxisExtent;
    }

    getLayout(constraints: SliverConstraints, context: SliverContext) {
        let spacing = context.theme.spacing.resolve(this.crossAxisSpacing);
        let count = Math.max(1, $eq.num.saturate(Math.ceil(Math.fround(Math.fround(constraints.crossAxisExtent + spacing) / Math.fround(this.maxCrossAxisExtent + spacing)))));
        return this._tiles.layOut(count, constraints.crossAxisExtent, context);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridDelegateWithMaxCrossAxisExtent';
    }
}

