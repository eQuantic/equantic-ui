import { $AnimationRepeatValue, Curve } from "../runtime-exports";
import { CurveEvaluator$ease } from "./CurveEvaluator$ease";
import { CurveEvaluator$slope } from "./CurveEvaluator$slope";
import { Simulation } from "./Simulation";

export class CurveSimulation extends Simulation {
    constructor(from: number, to: number, durationMs: number, curve: Curve, repeat: $AnimationRepeatValue = 'none') {
        super();
        this.from = 0;
        this.to = 0;
        this.durationMs = 0;
        this.curve = { x1: 0, y1: 0, x2: 0, y2: 0 };
        this.repeat = 'none';
        this.from = from;
        this.to = to;
        this.durationMs = durationMs;
        this.curve = curve;
        this.repeat = repeat;
    }

    from!: number;
    to!: number;
    durationMs!: number;
    curve!: Curve;
    repeat!: $AnimationRepeatValue;

    x(time: number) {
        if (this.durationMs <= 0) return this.to;
        if (this.repeat === 'none' && time * 1000 >= this.durationMs) return this.to;
        return this.from + (this.to - this.from) * CurveEvaluator$ease(this.curve, Math.fround(this.progress(time)));
    }

    dx(time: number) {
        if (this.durationMs <= 0) return 0;
        if (this.repeat === 'none' && time * 1000 >= this.durationMs) return 0;
        let perSecond = 1000 / this.durationMs;
        let slope = CurveEvaluator$slope(this.curve, Math.fround(this.progress(time)));
        return (this.to - this.from) * slope * perSecond * this.direction(time);
    }

    isDone(time: number) {
        return this.repeat === 'none' && (this.durationMs <= 0 || time * 1000 >= this.durationMs);
    }

    progress(time: number) {
        let phase = time * 1000 / this.durationMs;
        if (phase <= 0) return 0;
        if (this.repeat === 'none') return Math.min(phase, 1);
        let cycle = Math.floor(phase);
        let within = phase - cycle;
        return this.repeat === 'reverse' && cycle % 2 === 1 ? 1 - within : within;
    }

    direction(time: number) {
        return this.repeat === 'reverse' && Math.floor(time * 1000 / this.durationMs) % 2 === 1 ? -1 : 1;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.CurveSimulation';
    }
}

