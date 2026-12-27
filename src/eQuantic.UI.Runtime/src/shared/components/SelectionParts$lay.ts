export function SelectionParts$lay<TRecord, TParts>(layers: (TRecord | null)[], compact: boolean, rest: (value: TRecord) => TParts | null, dense: (value: TRecord) => TParts | null, merge: (arg1: TParts | null, arg2: TParts | null) => TParts | null, ...conditions: (((value: TRecord) => TParts | null) | null)[]) {
    let laid = null;
    for (const layer of layers) {
        if (layer == null) continue;
        laid = merge(laid, rest(layer));
        if (compact) laid = merge(laid, dense(layer));
    }
    for (const condition of conditions) {
        if (condition == null) continue;
        for (const layer of layers) if (!(layer == null)) laid = merge(laid, condition(layer));
    }
    return laid;
}

