import { $eq, Space } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGridTiles } from "./SliverGridTiles";
import { SliverGridDelegate } from "./SliverGridDelegate";

export class SliverGridDelegateWithFixedCrossAxisCount extends SliverGridDelegate {
    constructor(crossAxisCount: number, mainAxisSpacing: Space = new Space(), crossAxisSpacing: Space = new Space(), childAspectRatio: number = 1, mainAxisExtent: number | null = null) {
        super();
        this._tiles = null!;
        this.crossAxisCount = 0;
        if (crossAxisCount < 1) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A grid holds one column or more.', { paramName: 'crossAxisCount' });
        this.crossAxisCount = crossAxisCount;
        this._tiles = new SliverGridTiles(mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent);
    }

    _tiles!: SliverGridTiles;
    crossAxisCount!: number;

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
        return this._tiles.layOut(this.crossAxisCount, constraints.crossAxisExtent, context);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridDelegateWithFixedCrossAxisCount';
    }
}

