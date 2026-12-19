import { StatefulComponent, UiComponent } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { SheetSubscription } from "./SheetSubscription";

export abstract class SheetView extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.SheetView';
    _subscription: SheetSubscription;
    declare controller: SheetController;
    declare rebuild: () => void;

    constructor(controller?: any, joined: any = null, left: any = null, props?: any) {
        super();
        if (controller !== undefined) this.controller = controller;
        this.controller = controller;
        this.rebuild = () => this.setState(() => {});
        this._subscription = new SheetSubscription(this.rebuild, joined, left);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof SheetView && (fresh = next, true))) || !this.adopts(fresh)) return;
        this._subscription.follow(fresh.controller);
        this.controller = fresh.controller;
    }

    abstract adopts(fresh: SheetView): boolean;

    onMount() {
        return this._subscription.listen(this.controller);
    }

    onUnmount() {
        return this._subscription.listen(null);
    }
}

