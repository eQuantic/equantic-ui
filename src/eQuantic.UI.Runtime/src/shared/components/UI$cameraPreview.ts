import { CornerRadii } from "../runtime-exports";
import { CameraPreview } from "../camera-preview-node";

export function UI$cameraPreview(session: any, width: number, height: number, cornerRadius: CornerRadii = CornerRadii.$zero(), label: string = '', key: string | null = null) {
    return new CameraPreview(session, width, height, { cornerRadius: cornerRadius, label: label, key: key });
}

