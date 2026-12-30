import { $AnimationRepeatValue, MotionSpec } from "../runtime-exports";
import { CurveSimulation } from "./CurveSimulation";
import { Simulation } from "./Simulation";

export class ValueAnimation {
    constructor(target: number, from: number | null, motion: MotionSpec, repeat: $AnimationRepeatValue, reduced: boolean, nowMs: number) {
        this._run = null;
        this._startMs = 0;
        this._endOwed = false;
        this.target = 0;
        this.motion = MotionSpec.$zero();
        this.repeat = 'none';
        this.from = null;
        this.target = target;
        this.motion = motion;
        this.repeat = repeat;
        this.from = from;
        let start: any; 
        if ((start = from) != null) this.start(start, nowMs, reduced);
    }

    _run!: Simulation | null;
    _startMs!: number;
    _endOwed!: boolean;
    target!: number;
    motion!: MotionSpec;
    repeat!: $AnimationRepeatValue;
    from!: number | null;

    retarget(target: number, from: number | null, motion: MotionSpec, repeat: $AnimationRepeatValue, reduced: boolean, nowMs: number) {
        this.motion = motion;
        this.from = from;
        if (target === this.target && repeat === this.repeat) {
            if (reduced) this._run = null;
            return;
        }
        let position = this.valueAt(nowMs);
        this.target = target;
        this.repeat = repeat;
        this.start(repeat === 'none' ? position : from ?? position, nowMs, reduced);
    }

    valueAt(nowMs: number) {
        let run: any; 
        if (!((run = this._run) != null)) return this.target;
        let time = this.seconds(nowMs);
        return run.isDone(time) ? this.target : run.x(time);
    }

    velocityAt(nowMs: number) {
        let run: any; 
        if (!((run = this._run) != null)) return 0;
        let time = this.seconds(nowMs);
        return run.isDone(time) ? 0 : run.dx(time);
    }

    isMoving(nowMs: number) {
        let run: any; 
        return (run = this._run) != null && !run.isDone(this.seconds(nowMs));
    }

    takeEnd(nowMs: number) {
        if (!this._endOwed || this.isMoving(nowMs)) return false;
        this._endOwed = false;
        this._run = null;
        return true;
    }

    start(position: number, nowMs: number, reduced: boolean) {
        this._startMs = nowMs;
        if (reduced) {
            this._run = null;
            this._endOwed = this.repeat === 'none';
            return;
        }
        if (position === this.target || this.repeat !== 'none' && this.motion.durationMs <= 0) {
            this._run = null;
            this._endOwed = false;
            return;
        }
        this._run = new CurveSimulation(position, this.target, this.motion.durationMs, this.motion.curve, this.repeat);
        this._endOwed = this.repeat === 'none';
    }

    seconds(nowMs: number) {
        return Math.max(0, nowMs - this._startMs) / 1000;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.ValueAnimation';
    }
}

