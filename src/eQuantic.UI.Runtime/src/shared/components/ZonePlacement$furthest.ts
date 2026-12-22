export function ZonePlacement$furthest(extent: number, size: number, step: number) {
    let room = Math.max(0, Math.fround(extent - size));
    return step > 0 ? Math.fround(Math.floor(Math.fround(room / step)) * step) : Math.floor(room);
}

