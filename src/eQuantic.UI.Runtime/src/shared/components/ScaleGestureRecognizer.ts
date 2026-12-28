import { $eq, Point, PointerEvent, Size } from "../runtime-exports";
import { PanZoomReading } from "./PanZoomReading";
import { ScaleFinger } from "./ScaleFinger";
import { ScaleReading } from "./ScaleReading";
import { GestureRecognizer } from "./GestureRecognizer";

export class ScaleGestureRecognizer extends GestureRecognizer {
    static $interfaces = ['eQuantic.UI.Primitives.IGestureArenaMember'];

    constructor() {
        const $$_fingers: ScaleFinger[] = [];
        super();
        this._fingers = $$_fingers;
        this._pad = null;
        this._padWon = false;
        this._going = false;
        this._reading = ScaleReading.$zero();
        this.onStart = null;
        this.onUpdate = null;
        this.onEnd = null;
    }

    _fingers!: ScaleFinger[];
    _pad!: PanZoomReading | null;
    _padWon!: boolean;
    _going!: boolean;
    _reading!: ScaleReading;
    onStart!: ((scaleReading: ScaleReading) => void) | null;
    onUpdate!: ((scaleReading: ScaleReading) => void) | null;
    onEnd!: ((scaleReading: ScaleReading) => void) | null;
    static pinchSlop: number = 0.05000000074505806;
    static turnSlop: number = 0.05000000074505806;
    static zoomStep: number = 1.25;

    isPointerAllowed(down: PointerEvent) {
        return down.kind !== 'mouse' && this._pad == null;
    }

    isPanZoomAllowed(_start: PointerEvent) {
        return this._fingers.length === 0;
    }

    static stepOf(key: string) {
        return (key === '+' || key === '=') ? 1 : key === '-' ? -1 : null;
    }

    zoom(direction: number, box: Size) {
        if (this._going || direction === 0) return;
        let middle = new Point(Math.fround(box.width / 2), Math.fround(box.height / 2));
        this.begin(middle);
        this.advance(middle, middle, direction > 0 ? ScaleGestureRecognizer.zoomStep : Math.fround(1 / ScaleGestureRecognizer.zoomStep), 0);
        this.end();
    }

    addAllowedPointer(down: PointerEvent) {
        if (down.phase === 'panZoomStart') {
            this._pad = down.panZoom;
            this._padWon = false;
            return;
        }
        if (!this._going) this.rest();
        let $n0: ScaleFinger; 
        $eq.collections.listAdd(this._fingers, ($n0 = new ScaleFinger(down.pointer, down.position), $n0.counts = this._going, $n0));
        if (this._going) this.resolvePointer(down.pointer, 'accepted');
    }

    acceptGesture(_pointer: number) {
        if (!(this._pad == null)) this._padWon = true;
    }

    rejectGesture(pointer: number) {
        if (!(this._pad == null)) this._pad = null; else this.leave(pointer);
    }

    handleEvent(ev: PointerEvent) {
        switch (ev.phase) {
            case 'move':
                this.move(ev);
                break;
            case 'up':
            case 'cancel':
                if (!this._going) this.resolvePointer(ev.pointer, 'rejected');
                this.leave(ev.pointer);
                break;
            case 'panZoomUpdate':
                this.movePad(ev);
                break;
            case 'panZoomEnd':
                if (!this._going) this.resolve('rejected');
                this._pad = null;
                this.end();
                break;
        }
    }

    move(ev: PointerEvent) {
        let finger = this.find(ev.pointer);
        if (finger == null) return;
        finger.counts = finger.counts || this._fingers.length > 1 && ScaleGestureRecognizer.distance(finger.from, ev.position) > 12;
        if (finger.counts && !this._going) {
            this.resolve('accepted');
            if (this._fingers.length > 1) this.begin(this.middle());
        }
        if (!finger.counts || !this._going) {
            finger.at = ev.position;
            return;
        }
        let from = this.middle();
        let [spread, angle] = [this.spread(from), this.angle()];
        finger.at = ev.position;
        let to = this.middle();
        let parted = this.spread(to);
        let scale = spread > 0 && parted > 0 ? Math.fround(parted / spread) : 1;
        this.advance(from, to, scale, ScaleGestureRecognizer.turn(Math.fround(this.angle() - angle)));
    }

    movePad(ev: PointerEvent) {
        let before: any; 
        if (!((before = this._pad) != null)) return;
        let now = ev.panZoom;
        this._pad = now;
        if (!this._going) {
            if (!this._padWon) {
                if (!ScaleGestureRecognizer.pastThePadsSlop(now.pan, now.scale, now.rotation)) return;
                this.resolve('accepted');
                if (this._pad == null) return;
            }
            this.begin(ev.position);
        }
        let to = new Point(Math.fround(Math.fround(ev.position.x + now.pan.x) - before.pan.x), Math.fround(Math.fround(ev.position.y + now.pan.y) - before.pan.y));
        this.advance(ev.position, to, before.scale > 0 ? Math.fround(now.scale / before.scale) : 1, Math.fround(now.rotation - before.rotation));
    }

    begin(at: Point) {
        this._going = true;
        this._reading = new ScaleReading(at, Point.zero, 1, 0);
        this.onStart?.(this._reading);
    }

    advance(from: Point, to: Point, scale: number, turn: number) {
        this._reading = this._reading.next(from, to, scale, turn);
        this.onUpdate?.(this._reading);
    }

    end() {
        if (!this._going) return;
        this._going = false;
        this.rest();
        this.onEnd?.(this._reading);
    }

    rest() {
        for (const finger of $eq.collections.listWalk(this._fingers)) {
            finger.from = finger.at;
            finger.counts = false;
        }
    }

    leave(pointer: number) {
        let finger = this.find(pointer);
        if (finger == null) return;
        $eq.collections.remove(this._fingers, finger, 'item');
        if (this._fingers.length < 2) this.end();
    }

    find(pointer: number) {
        for (const finger of $eq.collections.listWalk(this._fingers)) if (finger.pointer === pointer) return finger;
        return null;
    }

    static pastThePadsSlop(pan: Point, scale: number, rotation: number) {
        return scale > Math.fround(1 + ScaleGestureRecognizer.pinchSlop) || scale < Math.fround(1 / Math.fround(1 + ScaleGestureRecognizer.pinchSlop)) || Math.abs(rotation) > ScaleGestureRecognizer.turnSlop || ScaleGestureRecognizer.distance(Point.zero, pan) > 12;
    }

    middle() {
        let [x, y] = [0, 0];
        for (const finger of $eq.collections.listWalk(this._fingers)) {
            x = Math.fround(x + finger.at.x);
            y = Math.fround(y + finger.at.y);
        }
        return new Point(Math.fround(x / Math.fround(this._fingers.length)), Math.fround(y / Math.fround(this._fingers.length)));
    }

    spread(middle: Point) {
        let sum = 0;
        for (const finger of $eq.collections.listWalk(this._fingers)) sum = Math.fround(sum + ScaleGestureRecognizer.distance(finger.at, middle));
        return Math.fround(sum / Math.fround(this._fingers.length));
    }

    angle() {
        return this._fingers.length < 2 ? 0 : Math.fround(Math.atan2(Math.fround(this._fingers[1].at.y - this._fingers[0].at.y), Math.fround(this._fingers[1].at.x - this._fingers[0].at.x)));
    }

    static turn(by: number) {
        return by > 3.1415927410125732 ? Math.fround(by - Math.fround(2 * 3.1415927410125732)) : by <= -3.1415927410125732 ? Math.fround(by + Math.fround(2 * 3.1415927410125732)) : by;
    }

    static distance(one: Point, other: Point) {
        let [across, down] = [Math.fround(one.x - other.x), Math.fround(one.y - other.y)];
        return Math.fround(Math.sqrt(Math.fround(Math.fround(across * across) + Math.fround(down * down))));
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.ScaleGestureRecognizer';
    }
}

