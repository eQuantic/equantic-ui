import { CornerRadii, FrameMessage, FramePost, WebContent } from "../runtime-exports";
import { WebFrame } from "../web-frame-node";

export function UI$webFrame(content: WebContent, title: string, sandbox: number = 1, cornerRadius: CornerRadii = CornerRadii.$zero(), onMessage: ((frameMessage: FrameMessage) => void) | null = null, post: FramePost | null = null, key: string | null = null) {
    return new WebFrame(content, title, { sandbox: sandbox, cornerRadius: cornerRadius, onMessage: onMessage, post: post, key: key });
}

