import { BuildContext, Column, StatefulComponent, Text, VisualNode } from "@equantic/runtime";
import { Button } from "../components/Button";
import { delay as $eq$task$delay } from "../../utils/cancellation";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { plain as $eq$text$plain } from "../../utils/plain-text";

export class SharedCounter extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Web.Tests.Fixtures.SharedCounter';
    _count: number = 0;

    constructor(props?: any) {
        super();
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let column = new Column(12);
        column.add(new Text(`Count: ${$eq$text$plain(this._count, 'int32')}`, 'title'));
        for (const cell of $eq$collections$sequenceWalk(this.cells())) column.add(cell);
        column.add(new Button(VisualNode.fromString('Increment'), 'primary', null, () => this.setState(() => this._count = this._count + 1 | 0)));
        column.add(new Button(VisualNode.fromString('Later'), 'primary', null, $eq$delegates$bound(this, this.bumpSoon)));
        return column;
    }

    async bumpSoon() {
        await $eq$task$delay(140);
        this.setState(() => this._count = this._count + 1 | 0);
    }

    cells() {
        const $seq$ = [];
        $seq$.push(new Text('a', 'caption'));
        if (this._count > 3) return $seq$;
        $seq$.push(new Text('b', 'caption'));
        return $seq$;
    }
}

