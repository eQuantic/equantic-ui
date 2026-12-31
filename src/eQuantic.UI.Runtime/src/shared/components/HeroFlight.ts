import { Curve, Rect, VisualNode } from "../runtime-exports";
import { CurveSimulation } from "./CurveSimulation";
import { FlightPath } from "./FlightPath";
import { HeroShuttle } from "./HeroShuttle";
import { HeroSide } from "./HeroSide";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { throwIfNull as $eq$guard$throwIfNull } from "../../utils/guards";

export class HeroFlight {
    constructor(from: HeroSide, to: HeroSide, start: Rect, reduced: boolean, nowMs: number, pathFailed: ((exception: Error) => void) | null = null) {
        this._run = null!;
        this._startMs = 0;
        this._pathFailed = null;
        this._straight = false;
        this._fadeStartMs = null;
        this.from = null!;
        this.to = null!;
        this.start = new Rect();
        $eq$guard$throwIfNull(from, 'from');
        $eq$guard$throwIfNull(to, 'to');
        this.from = from;
        this.to = to;
        this.start = start;
        this._run = new CurveSimulation(0, 1, to.motion.durationMs, to.motion.curve);
        this._startMs = nowMs;
        this._pathFailed = pathFailed;
        if (reduced) this.reduce(nowMs);
    }

    _run!: CurveSimulation;
    _startMs!: number;
    _pathFailed!: ((exception: Error) => void) | null;
    _straight!: boolean;
    _fadeStartMs!: number | null;
    from!: HeroSide;
    to!: HeroSide;
    start!: Rect;

    get fades(): boolean {
        return !(this._fadeStartMs == null);
    }

    get shuttle(): ((value: HeroShuttle) => VisualNode) | null {
        return this.to.node.shuttle ?? this.from.node.shuttle;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (HeroFlight.$slots === null) {
            if (HeroFlight.$failure !== null) throw HeroFlight.$failure;
            let $slots: any = HeroFlight.$slots = {};
            try {
                $slots.fade = null;
                $slots.fade = new CurveSimulation(0, 1, 120, Curve.standard);
            } catch ($error) {
                HeroFlight.$slots = null;
                throw HeroFlight.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Primitives.HeroFlight', $error);
            }
        }
        return HeroFlight.$slots;
    }

    static get fade(): CurveSimulation {
        return HeroFlight.$init().fade;
    }

    static set fade(value: CurveSimulation) {
        HeroFlight.$init().fade = value;
    }

    progressAt(nowMs: number) {
        return this._run.x(HeroFlight.seconds(this._startMs, nowMs));
    }

    boxAt(destination: Rect, nowMs: number) {
        let progress = this.progressAt(nowMs);
        let path: any; 
        if ((path = this.to.node.path) != null && !this._straight) {
            try {
                return path.at(this.start, destination, progress);
            } catch (error: any) {
                this._straight = true;
                this._pathFailed?.(error);
            }
        }
        return FlightPath.straight.at(this.start, destination, progress);
    }

    opacityAt(nowMs: number) {
        let start: any; 
        return this.isDone(nowMs) ? 1 : (start = this._fadeStartMs) != null ? HeroFlight.fade.x(HeroFlight.seconds(start, nowMs)) : 0;
    }

    isDone(nowMs: number) {
        let start: any; 
        return (start = this._fadeStartMs) != null ? HeroFlight.fade.isDone(HeroFlight.seconds(start, nowMs)) : this._run.isDone(HeroFlight.seconds(this._startMs, nowMs));
    }

    reduce(nowMs: number) {
        return this._fadeStartMs ?? (this._fadeStartMs = nowMs);
    }

    static seconds(startMs: number, nowMs: number) {
        return Math.max(0, nowMs - startMs) / 1000;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.HeroFlight';
    }
}

