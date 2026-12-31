import { Rect } from "../runtime-exports";
import { ArcFlight$at } from "./ArcFlight$at";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { throwIfNull as $eq$guard$throwIfNull } from "../../utils/guards";
import { held as $eq$held } from "../../utils/marks";

export class FlightPath {
    constructor(at: (arg1: Rect, arg2: Rect, arg3: number) => Rect) {
        this._at = null!;
        $eq$guard$throwIfNull($eq$held(at, 'System.Func`4[eQuantic.UI.Primitives.Rect,eQuantic.UI.Primitives.Rect,System.Double,eQuantic.UI.Primitives.Rect]'), 'at');
        this._at = at;
    }

    _at!: (arg1: Rect, arg2: Rect, arg3: number) => Rect;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (FlightPath.$slots === null) {
            if (FlightPath.$failure !== null) throw FlightPath.$failure;
            let $slots: any = FlightPath.$slots = {};
            try {
                $slots.straight = null;
                $slots.arc = null;
                $slots.straight = new FlightPath((begin, end, t: number) => Rect.lerp(begin, end, Math.fround(t)));
                $slots.arc = new FlightPath(ArcFlight$at);
            } catch ($error) {
                FlightPath.$slots = null;
                throw FlightPath.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Primitives.FlightPath', $error);
            }
        }
        return FlightPath.$slots;
    }

    static get straight(): FlightPath {
        return FlightPath.$init().straight;
    }

    static set straight(value: FlightPath) {
        FlightPath.$init().straight = value;
    }

    static get arc(): FlightPath {
        return FlightPath.$init().arc;
    }

    static set arc(value: FlightPath) {
        FlightPath.$init().arc = value;
    }

    at(begin: Rect, end: Rect, t: number) {
        return this._at(begin, end, t);
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.FlightPath';
    }
}

