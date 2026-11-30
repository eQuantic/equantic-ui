import { $eq, Box, BoxStyle, BuildContext, Button, Column, CornerRadii, EdgeInsets, Link, Row, SdkStrings, SizeValue, Spacer, StatefulComponent, Text, UiComponent, VisualNode } from "../runtime-exports";

export class CookieConsent extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CookieConsent';
    _config: CookieConsent;
    declare policyHref: any;
    declare title: any;
    declare body: any;
    declare acceptLabel: any;
    declare rejectLabel: any;
    declare policyLabel: any;

    constructor(policyHref: any = null, props?: any) {
        super();
        if (policyHref !== undefined) this.policyHref = policyHref;
        this.policyHref = policyHref;
        this._config = this;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let consent = context.getService('IConsent');
        if (consent == null || consent.state !== 'unknown') return Spacer.fixed(0);
        let theme = context.theme;
        let config = this._config;
        let actions = new Row(8, 'start', 'center', false, null, null, { cross: 'center', wrap: true, runGap: 8 });
        actions.add(new Button(VisualNode.fromString(config.acceptLabel ?? SdkStrings.acceptCookies), 'primary', 'small', () => this.answer($eq.delegates.bound(consent, consent.grant))));
        actions.add(new Button(VisualNode.fromString(config.rejectLabel ?? SdkStrings.rejectCookies), 'secondary', 'small', () => this.answer($eq.delegates.bound(consent, consent.deny))));
        let href: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (href = $0, true)))(config.policyHref)) {
            actions.add(new Link(href, new Text(config.policyLabel ?? SdkStrings.privacyPolicy, 'labelSmall', theme.colors('primary').base, 1)));
        }
        let column = new Column(8, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new Text(config.title ?? SdkStrings.cookieConsentTitle, 'label', theme.textPrimary, 2));
        column.add(new Text(config.body ?? SdkStrings.cookieConsentBody, 'bodyM', theme.textSecondary, 6));
        column.add(actions);
        return new Box(new BoxStyle({ width: SizeValue.fill, padding: theme.notice?.consentPadding ?? EdgeInsets.all(16), background: theme.surface, borderWidth: theme.notice?.consentBorderWidth ?? 1, borderColor: theme.border, cornerRadius: new CornerRadii(theme.shape(theme.notice?.consentShape ?? 'large')), elevation: theme.notice?.consentElevation ?? 2 }), column);
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if ((next instanceof CookieConsent && (fresh = next, true))) this._config = fresh;
    }

    answer(reply: () => void) {
        return this.setState(reply);
    }
}

