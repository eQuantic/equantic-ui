import { VisualNode } from "../runtime-exports";
import { ScaleReading } from "./ScaleReading";
import { SdkStrings } from "./SdkStrings";
import { ZoomActions } from "./ZoomActions";
import { Scalable } from "../scalable-node";

export function UI$scalable(child: VisualNode, onUpdate: ((scaleReading: ScaleReading) => void) | null = null, onStart: ((scaleReading: ScaleReading) => void) | null = null, onEnd: ((scaleReading: ScaleReading) => void) | null = null, label: string = '', actions: ZoomActions | null = null, key: string | null = null) {
    return Object.assign(new Scalable(child, onUpdate, onStart, onEnd, label, actions ?? SdkStrings.zooming), { key: key });
}

