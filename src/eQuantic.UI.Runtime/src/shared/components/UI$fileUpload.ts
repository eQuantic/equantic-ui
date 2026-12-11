import { FileUpload, InputTheme, UploadedFile, UploadPolicy, VisualNode } from "../runtime-exports";

export function UI$fileUpload(policy: UploadPolicy, onCompleted: (uploadedFile: UploadedFile) => void, multiple: boolean = true, title: VisualNode | null = null, hint: VisualNode | null = null, style: InputTheme | null = null) {
    return new FileUpload(policy, onCompleted, multiple, title, hint, style);
}

