import { $eq, Point, Rect, Size } from "../runtime-exports";

export class ZonePlacement {
    static furthest(extent: number, size: number, step: number) {
        let room = Math.max(0, Math.fround(extent - size));
        return step > 0 ? Math.fround(Math.floor(Math.fround(room / step)) * step) : Math.floor(room);
    }

    static snap(at: number, extent: number, size: number, step: number) {
        let snapped = step > 0 ? Math.fround($eq.math.roundSingle(Math.fround(at / step)) * step) : $eq.math.roundSingle(at);
        return Math.max(0, Math.min(snapped, ZonePlacement.furthest(extent, size, step)));
    }

    static place(x: number, y: number, item: Size, zone: Size, step: Size) {
        return new Point(ZonePlacement.snap(x, zone.width, item.width, step.width), ZonePlacement.snap(y, zone.height, item.height, step.height));
    }

    static keyStep(at: number, direction: number, extent: number, size: number, step: number) {
        if (step <= 0) return null;
        let next = Math.fround(Math.fround($eq.math.roundSingle(Math.fround(at / step)) * step) + Math.fround(Math.fround(direction) * step));
        if (next < Math.fround(-step / 2) || next > Math.fround(ZonePlacement.furthest(extent, size, step) + Math.fround(step / 2))) return null;
        return Math.max(0, Math.min(next, ZonePlacement.furthest(extent, size, step)));
    }

    static neighbour(zones: Rect[], from: number, across: number, down: number) {
        if (from < 0 || from >= $eq.collections.count(zones)) return -1;
        let leaving = $eq.collections.item(zones, from);
        let fromX = Math.fround(leaving.x + Math.fround(leaving.width / 2));
        let fromY = Math.fround(leaving.y + Math.fround(leaving.height / 2));
        let best = -1;
        let bestScore = 0;
        for (let i = 0; i < $eq.collections.count(zones); i = i + 1 | 0) {
            if (i === from) continue;
            let zone = $eq.collections.item(zones, i);
            let x = Math.fround(zone.x + Math.fround(zone.width / 2));
            let y = Math.fround(zone.y + Math.fround(zone.height / 2));
            let along = across !== 0 ? Math.fround(Math.fround(x - fromX) * Math.fround(across)) : Math.fround(Math.fround(y - fromY) * Math.fround(down));
            if (along <= 0.5) continue;
            let aside = across !== 0 ? Math.abs(Math.fround(y - fromY)) : Math.abs(Math.fround(x - fromX));
            let score = Math.fround(along + Math.fround(aside * 2));
            if (best < 0 || score < bestScore) {
                best = i;
                bestScore = score;
            }
        }
        return best;
    }
}

