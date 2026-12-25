import { AdaptiveNode, AppThemeExtensions, Box, BoxStyle, BuildContext, Column, Flexible, Icon, IconGlyph, KeyChord, ListTheme, Row, Shortcut, SizeValue, StatelessComponent, Theme, VisualNode } from "../runtime-exports";
import { AppBar } from "./AppBar";
import { Divider } from "./Divider";
import { EmptyState } from "./EmptyState";
import { IconButton } from "./IconButton";
import { SdkStrings } from "./SdkStrings";

export class ListDetail extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.ListDetail';
    declare list: () => VisualNode;
    declare detail: (() => VisualNode) | null;
    declare onBack: (() => void) | null;
    declare title: (() => VisualNode | null) | null;
    declare listTitle: (() => VisualNode | null) | null;
    declare listWidth: number;
    declare placeholder: any;
    declare twoPaneFrom: number;
    declare style: any;

    constructor(list?: any, detail: any = null, onBack: any = null, listTitle: any = null, title: any = null, style: any = null, placeholder: any = null, listWidth: any = 360, twoPaneFrom: any = 840, props?: any) {
        super();
        if (list !== undefined) this.list = list;
        if (detail !== undefined) this.detail = detail;
        if (onBack !== undefined) this.onBack = onBack;
        if (listTitle !== undefined) this.listTitle = listTitle;
        if (title !== undefined) this.title = title;
        if (style !== undefined) this.style = style;
        if (placeholder !== undefined) this.placeholder = placeholder;
        if (listWidth !== undefined) this.listWidth = listWidth;
        if (twoPaneFrom !== undefined) this.twoPaneFrom = twoPaneFrom;
        if (this.listWidth === undefined) this.listWidth = 0;
        if (this.twoPaneFrom === undefined) this.twoPaneFrom = 0;
        this.list = list;
        this.detail = detail;
        this.onBack = onBack;
        this.listTitle = listTitle;
        this.title = title;
        this.style = style;
        this.placeholder = placeholder;
        this.listWidth = listWidth;
        this.twoPaneFrom = twoPaneFrom;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        const pane = (title: (() => VisualNode | null) | null, body: VisualNode, leading?: IconButton | null): VisualNode => {
            let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
            let heading = title == null ? null : title();
            if (!(heading == null)) column.add(new AppBar(heading, leading));
            column.add(new Flexible(body));
            return column;
        };
        const back = () => {
            return this.onBack == null ? null : new IconButton(new Icon(IconGlyph.fromIcons('chevronLeft')), SdkStrings.back, 'standard', 'medium', this.onBack);
        };
        const withBack = (detail: VisualNode): VisualNode => {
            let goBack: any; 
            return (goBack = this.onBack) != null ? new Shortcut(detail, KeyChord.escape, goBack) : detail;
        };
        let chosen: any; 
        let compact = (chosen = this.detail) != null ? withBack(pane(this.title, chosen(), back())) : pane(this.listTitle, this.list());
        let wide = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
        wide.add(new Box(new BoxStyle({ width: this.listWidth, height: SizeValue.fill }), pane(this.listTitle, this.list())));
        wide.add(new Divider('none', 'vertical'));
        let open: any; 
        wide.add(new Flexible(pane(this.title, (open = this.detail) != null ? open() : this.placeholder ?? ListDetail.nothing())));
        let adaptive: VisualNode = new AdaptiveNode(compact, null, wide, { expandedFrom: this.twoPaneFrom });
        return this.style == null ? adaptive : new Theme(AppThemeExtensions.with(context.theme, null, null, null, null, null, null, null, null, null, null, null, null, null, ListTheme.merge(context.theme.list, this.style)), adaptive);
    }

    static nothing() {
        return new EmptyState(new Icon(IconGlyph.fromIcons('info')), VisualNode.fromString(SdkStrings.nothingSelected));
    }
}

