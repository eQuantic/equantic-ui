import { SortPlacement$tiltPerSpeed } from "./SortPlacement$tiltPerSpeed";

export function SortPlacement$tilt(across: number, milliseconds: number, most: number) {
    if (milliseconds <= 0) return null;
    if (most <= 0) return 0;
    let angle = Math.fround(-Math.fround(across / milliseconds) * SortPlacement$tiltPerSpeed);
    if (angle > most) return most;
    if (angle < -most) return -most;
    return angle === 0 ? 0 : angle;
}

