import { Column, SizeValue, Space, Spacer, VisualNode } from "../runtime-exports";

export class SliverWindow {
    constructor(before: number) {
        this._column = new Column(undefined, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        this.pad(before);
    }

    _column!: Column;

    static empty(extent: number) {
        return new SliverWindow(extent).close(0);
    }

    add(child: VisualNode) {
        return this._column.add(child);
    }

    close(after: number) {
        this.pad(after);
        return this._column;
    }

    pad(extent: number) {
        if (extent > 0) this._column.add(Spacer.fixed(Space.fromFloat(extent)));
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverWindow';
    }
}

