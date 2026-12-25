import { ArcFlight$onAxis } from "./ArcFlight$onAxis";

export function ArcFlight$along(fromX: number, fromY: number, toX: number, toY: number, t: number): [number, number] {
    let dx = toX - fromX;
    let dy = toY - fromY;
    let across = Math.abs(dx);
    let down = Math.abs(dy);
    if (across <= ArcFlight$onAxis || down <= ArcFlight$onAxis) return [fromX + dx * t, fromY + dy * t];
    let distance = Math.sqrt(dx * dx + dy * dy);
    let rightward = dx > 0 ? 1 : -1;
    let downward = dy > 0 ? 1 : -1;
    let steep = across < down;
    let radius = distance * distance / (steep ? across : down) / 2;
    let sweep = 2 * Math.asin(distance / (2 * radius));
    let centerX = null;
    let centerY = null;
    let start = null;
    let finish = null;
    if (steep) {
        centerX = toX - radius * rightward;
        centerY = toY;
        finish = dx > 0 ? 0 : 3.141592653589793;
        start = finish - sweep * rightward * downward;
    } else {
        centerX = fromX;
        centerY = fromY + radius * downward;
        start = -3.141592653589793 / 2 * downward;
        finish = start + sweep * rightward * downward;
    }
    let angle = start + (finish - start) * t;
    return [centerX + Math.cos(angle) * radius, centerY + Math.sin(angle) * radius];
}

