import { BuildContext, Column, StatefulComponent, Text, UiComponent, VisualNode } from "@equantic/runtime";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { Button } from "../components/Button";

export class NestedChild extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Web.Tests.Fixtures.NestedChild';
    _count: number = 0;
    _label: string;

    constructor(label: any = 'child', props?: any) {
        super();
        this._label = label;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let column = new Column(8);
        column.add(new Text(`${this._label}:${$eq$text$plain(this._count, 'int32')}`, 'caption'));
        column.add(new Button(VisualNode.fromString('Add'), 'primary', 'medium', () => this.setState(() => this._count = this._count + 1 | 0)));
        return column;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if ((next instanceof NestedChild && (fresh = next, true))) this._label = fresh._label;
    }
}

