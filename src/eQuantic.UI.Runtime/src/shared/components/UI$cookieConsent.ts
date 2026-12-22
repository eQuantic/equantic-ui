import { NoticeTheme, VisualNode } from "../runtime-exports";
import { CookieConsent } from "./CookieConsent";

export function UI$cookieConsent(policyHref: string | null = null, title: VisualNode | null = null, content: VisualNode | null = null, accept: VisualNode | null = null, reject: VisualNode | null = null, policy: VisualNode | null = null, style: NoticeTheme | null = null, key: string | null = null) {
    return new CookieConsent(policyHref, title, content, accept, reject, policy, style, { key: key });
}

