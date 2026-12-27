import { $CollapseModeValue, VisualNode } from "../runtime-exports";
import { box as $eq$box } from "../../utils/box";
import { create as $eq$exceptions$create } from "../../utils/exceptions";

export class FlexibleSpaceBar {
    constructor(background: VisualNode | null = null, collapseMode: $CollapseModeValue = 'parallax', expandedTitleScale: number = 1.5) {
        this.background = null;
        this.collapseMode = 'parallax';
        this.expandedTitleScale = 0;
        if (!(expandedTitleScale >= 1) || (Math.abs(expandedTitleScale) === Infinity)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The expanded title is drawn at one times its size or more, and shrinks to one as the bar collapses.', { paramName: 'expandedTitleScale', actualValue: $eq$box(expandedTitleScale, 'System.Single') });
        this.background = background;
        this.collapseMode = collapseMode;
        this.expandedTitleScale = expandedTitleScale;
    }

    background!: VisualNode | null;
    collapseMode!: $CollapseModeValue;
    expandedTitleScale!: number;

    toString(): string {
        return 'eQuantic.UI.Components.FlexibleSpaceBar';
    }
}

