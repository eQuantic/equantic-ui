import { BuildContext, Column, StatefulComponent, VisualNode } from "@equantic/runtime";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { Button } from "../components/Button";
import { NestedChild } from "./NestedChild";

export class NestedHost extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Web.Tests.Fixtures.NestedHost';
    _generation: number = 0;

    build(_context: BuildContext) {
        let column = new Column(8);
        column.add(new Button(VisualNode.fromString('Bump'), 'primary', 'medium', () => this.setState(() => this._generation = this._generation + 1 | 0)));
        column.add(new NestedChild(`g${$eq$text$plain(this._generation, 'int32')}`));
        return column;
    }
}

