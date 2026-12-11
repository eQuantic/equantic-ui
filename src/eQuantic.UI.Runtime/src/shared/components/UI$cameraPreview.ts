import { CameraPreview, CornerRadii } from "../runtime-exports";

export function UI$cameraPreview(session: any, width: number, height: number, cornerRadius?: CornerRadii, label: string = '') {
    return new CameraPreview(session, width, height, { cornerRadius: cornerRadius, label: label });
}

