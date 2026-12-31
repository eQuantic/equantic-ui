import { CornerRadii, FrameMessage, FramePost, SizeValue, WebContent } from "../runtime-exports";
import { WebFrame } from "../web-frame-node";

export function UI$webFrame(content: WebContent, title: string, sandbox: number = 1, cornerRadius: CornerRadii = CornerRadii.$zero(), onMessage: ((frameMessage: FrameMessage) => void) | null = null, post: FramePost | null = null, width: SizeValue | null = null, height: SizeValue | null = null, key: string | null = null) {
    return new WebFrame(content, title, sandbox, cornerRadius, onMessage, post, width, height, { key: key });
}

