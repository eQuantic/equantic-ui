import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGridTiles } from "./SliverGridTiles";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { SliverGridDelegate } from "./SliverGridDelegate";

export class SliverGridDelegateWithFixedCrossAxisCount extends SliverGridDelegate {
    constructor(crossAxisCount: number, mainAxisSpacing: number = 0, crossAxisSpacing: number = 0, childAspectRatio: number = 1, mainAxisExtent: number | null = null) {
        super();
        this._tiles = null!;
        this.crossAxisCount = 0;
        if (crossAxisCount < 1) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A grid holds one column or more.', { paramName: 'crossAxisCount' });
        this.crossAxisCount = crossAxisCount;
        this._tiles = new SliverGridTiles(mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent);
    }

    _tiles!: SliverGridTiles;
    crossAxisCount!: number;

    get mainAxisSpacing(): number {
        return this._tiles.mainAxisSpacing;
    }

    get crossAxisSpacing(): number {
        return this._tiles.crossAxisSpacing;
    }

    get childAspectRatio(): number {
        return this._tiles.childAspectRatio;
    }

    get mainAxisExtent(): number | null {
        return this._tiles.mainAxisExtent;
    }

    getLayout(constraints: SliverConstraints, _context: SliverContext) {
        return this._tiles.layOut(this.crossAxisCount, constraints.crossAxisExtent);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridDelegateWithFixedCrossAxisCount';
    }
}

