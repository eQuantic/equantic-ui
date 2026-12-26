namespace eQuantic.UI.Gtm;

/// <summary>
/// What <c>UseGtm</c> installs. The container id is the only thing an app MUST say; everything
/// else has the default the GTM snippet itself ships with.
/// <para>
/// Each setting is one property, said in code, <c>options.UseGtm("GTM-XXXXXXX", gtm =&gt; gtm.TrackSpaPageViews = false)</c>, or
/// in configuration under <see cref="SectionName"/>, and what the code says stands. What an app that installs two containers
/// says of one of them alone goes under <c>Eq:Gtm:Containers:GTM-XXXXXXX</c>.
/// </para>
/// </summary>
public sealed class GtmOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string SectionName = "Eq:Gtm";

    /// <summary>The dataLayer global's name. Rename only when another script on the page already
    /// owns <c>dataLayer</c> — the GTM container must be configured with the same name.</summary>
    public string DataLayerName { get; set; } = "dataLayer";

    /// <summary>
    /// Push a <c>page_view</c> event on every CLIENT-SIDE navigation (default true). The container
    /// sees the initial load on its own; what it cannot see is the SPA router swapping pages
    /// without a reload — this listens to the router's <c>eq:navigate</c> and fills that gap.
    /// Turn it off when the container uses GA4's enhanced measurement history tracking instead,
    /// or the same navigation counts twice.
    /// </summary>
    public bool TrackSpaPageViews { get; set; } = true;

    /// <summary>
    /// The first half of a GTM environment (<c>gtm_auth</c>), verbatim from the environment's own snippet, for an
    /// app whose container publishes through GTM environments: a staging deployment reads its own from
    /// configuration. Said with <see cref="EnvironmentPreview"/> or not at all. Null, the default, is the live
    /// container, which is almost everyone.
    /// </summary>
    public string? EnvironmentAuth { get; set; }

    /// <summary>The second half of a GTM environment (<c>gtm_preview</c>, <c>env-5</c>): see <see cref="EnvironmentAuth"/>.</summary>
    public string? EnvironmentPreview { get; set; }

    /// <summary>
    /// Load the container only AFTER the visitor consents (GDPR / LGPD). The head declares Google
    /// Consent Mode defaults of <c>denied</c>, and the container script is fetched only when the
    /// shared consent cookie says <c>granted</c> — or the moment the visitor grants it, announced by
    /// <c>IConsent</c> as the document event <c>eq:consent</c>. A visitor who declines or never answers
    /// downloads no tag manager at all, which is what "no cookie until consent" means in practice, and
    /// one who declines after granting turns every signal back to <c>denied</c> on the page (#1294).
    /// On by default, paired with a consent component: an app whose visitors no consent rule covers, and
    /// are asked nothing, says <c>false</c>, and the container loads on every page.
    /// </summary>
    public bool RequireConsent { get; set; } = true;

    /// <summary>The Consent Mode signals a visitor's grant turns on (#1294). <c>analytics_storage</c> alone by
    /// default; the advertising signals are granted only when the app names them, so its consent card
    /// asks for them. Configuration names several with a comma: <c>"AnalyticsStorage, AdStorage"</c>.</summary>
    public GtmConsentSignals ConsentGrants { get; set; } = GtmConsentSignals.AnalyticsStorage;
}
