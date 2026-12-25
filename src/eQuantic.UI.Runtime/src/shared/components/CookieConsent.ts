import { $eq, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, Link, NoticeTheme, Row, SizeValue, Spacer, StatefulComponent, UiComponent, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { SdkStrings } from "./SdkStrings";
import { WebConsent as $WebConsent } from "../devices/consent";

export class CookieConsent extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CookieConsent';
    _config: CookieConsent;
    declare policyHref: any;
    declare title: any;
    declare content: any;
    declare accept: any;
    declare reject: any;
    declare policy: any;
    declare style: any;

    constructor(policyHref: any = null, title: any = null, content: any = null, accept: any = null, reject: any = null, policy: any = null, style: any = null, props?: any) {
        super();
        if (policyHref !== undefined) this.policyHref = policyHref;
        if (title !== undefined) this.title = title;
        if (content !== undefined) this.content = content;
        if (accept !== undefined) this.accept = accept;
        if (reject !== undefined) this.reject = reject;
        if (policy !== undefined) this.policy = policy;
        if (style !== undefined) this.style = style;
        this.policyHref = policyHref;
        this.title = title;
        this.content = content;
        this.accept = accept;
        this.reject = reject;
        this.policy = policy;
        this.style = style;
        this._config = this;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let consent = context.getService($eq.services.provide('IConsent', () => new $WebConsent(), 'singleton'));
        if (consent == null || consent.state !== 'unknown') return Spacer.fixed(0);
        let theme = context.theme;
        let config = this._config;
        let slot = NoticeTheme.merge(theme.notice, config.style);
        let actions = new Row(8, 'start', 'center', false, null, null, { cross: 'center', wrap: true, runGap: 8 });
        actions.add(new Button(config.accept ?? VisualNode.fromString(SdkStrings.acceptCookies), 'primary', 'small', () => this.answer($eq.delegates.bound(consent, consent.grant))));
        actions.add(new Button(config.reject ?? VisualNode.fromString(SdkStrings.rejectCookies), 'secondary', 'small', () => this.answer($eq.delegates.bound(consent, consent.deny))));
        let href: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (href = $0, true)))(config.policyHref)) {
            actions.add(new Link(href, new Box(new BoxStyle({ foreground: theme.colors('primary').base, content: new ContentStyle({ role: 'labelSmall', maxLines: 1 }) }), config.policy ?? VisualNode.fromString(SdkStrings.privacyPolicy))));
        }
        let column = new Column(8, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new Box(new BoxStyle({ foreground: theme.textPrimary, content: new ContentStyle({ role: 'label', maxLines: 2 }) }), config.title ?? VisualNode.fromString(SdkStrings.cookieConsentTitle)));
        column.add(new Box(new BoxStyle({ foreground: theme.textSecondary, content: new ContentStyle({ role: 'bodyM', maxLines: 6 }) }), config.content ?? VisualNode.fromString(SdkStrings.cookieConsentBody)));
        column.add(actions);
        return new Box(new BoxStyle({ width: SizeValue.fill, padding: slot?.consentPadding ?? EdgeInsets.all(16), background: theme.surface, borderWidth: slot?.consentBorderWidth ?? 1, borderColor: theme.border, cornerRadius: new CornerRadii(theme.shape(slot?.consentShape ?? 'large')), elevation: slot?.consentElevation ?? 2 }), column);
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if ((next instanceof CookieConsent && (fresh = next, true))) this._config = fresh;
    }

    answer(reply: () => void) {
        return this.setState(reply);
    }
}

