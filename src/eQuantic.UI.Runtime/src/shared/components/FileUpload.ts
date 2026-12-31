import { $TypeRoleValue, $UploadStateValue, Border, Box, BoxStyle, BuildContext, ColorToken, Column, ContentStyle, CornerRadii, DropTarget, EdgeInsets, Flexible, InputTheme, LiveRegion, PickedFile, Row, SizeValue, Space, StatefulComponent, Text, UiComponent, UploadedFile, UploadPolicy, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { ProgressBar } from "./ProgressBar";
import { SdkStrings } from "./SdkStrings";
import { cancellationNone as $eq$cancellation$none } from "../../utils/cancellation";
import { contains as $eq$collections$contains, count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { provideService as $eq$services$provide } from "../../utils/services";
import { Upload } from "../upload";
import { WebFilePicker as $WebFilePicker } from "../devices/file-picker";
import { WebUploads as $WebUploads } from "../devices/uploads";

export class FileUpload extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.FileUpload';
    _config: FileUpload;
    _uploads: Upload[] = [];
    _subscriptions: any[] = [];
    _reported: Upload[] = [];
    _over: boolean = false;
    _announcement: string = '';
    _live: boolean = false;
    declare policy: UploadPolicy;
    declare onCompleted: (uploadedFile: UploadedFile) => void;
    declare multiple: boolean;
    declare title: any;
    declare hint: any;
    declare style: any;

    constructor(policy?: any, onCompleted?: any, multiple: any = true, title: any = null, hint: any = null, style: any = null, props?: any) {
        super();
        if (this.multiple === undefined) this.multiple = false;
        this.policy = policy;
        this.onCompleted = onCompleted;
        this.multiple = multiple;
        this.title = title;
        this.hint = hint;
        this.style = style;
        this._config = this;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let config = this._config;
        let picker = context.getService($eq$services$provide('IFilePicker', () => new $WebFilePicker(), 'singleton'));
        let uploads = context.getService($eq$services$provide('IUploads', () => new $WebUploads(), 'singleton'));
        let slot = InputTheme.merge(theme.input, config.style);
        let enabled = this._live && (picker != null && picker.isAvailable === true) && (uploads != null && uploads.isAvailable === true);
        let invitation = new Column(8, 'start', 'center');
        invitation.add(FileUpload.part(config.title ?? new Text(config.multiple ? SdkStrings.uploadDropHere : SdkStrings.uploadDropOneHere), 'label', theme.textPrimary));
        invitation.add(FileUpload.part(config.hint ?? new Text(FileUpload.accepted(config.policy)), 'caption', theme.textSecondary));
        invitation.add(new Button(VisualNode.fromString(config.multiple ? SdkStrings.uploadChooseFiles : SdkStrings.uploadChooseFile), 'secondary', 'small', () => this.choose(picker, uploads), null, null, !enabled));
        let area = new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.all(Space.fromFloat(24)), background: this._over && enabled ? theme.colors('primary').subtle : slot?.fill ?? theme.surfaceSubtle, border: new Border(this._over && enabled ? 2 : slot?.borderWidth ?? 1, this._over && enabled ? theme.colors('primary').base : slot?.borderColor ?? theme.borderStrong), cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('large')), opacity: enabled ? null : Math.fround(0.6) }), invitation);
        let column = new Column(12, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new DropTarget(area, (files) => this.send(uploads, files), { onDragOverChanged: (over: boolean) => this.setState(() => this._over = over), enabled: enabled }));
        for (const upload of $eq$collections$listWalk(this._uploads)) column.add(this.rowOf(upload, theme));
        column.add(new LiveRegion(new Text(this._announcement, 'caption', theme.textSecondary, 3)));
        return column;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if ((next instanceof FileUpload && (fresh = next, true))) this._config = fresh;
    }

    onMount() {
        return this.setState(() => this._live = true);
    }

    onUnmount() {
        for (const subscription of $eq$collections$listWalk(this._subscriptions)) subscription.dispose();
        $eq$collections$listClear(this._subscriptions);
        for (const upload of $eq$collections$listWalk(this._uploads)) upload.pause();
    }

    static part(content: VisualNode, role: $TypeRoleValue, color: ColorToken) {
        return new Box(new BoxStyle({ foreground: color, content: new ContentStyle({ role: role, maxLines: 2, align: 'center' }) }), content);
    }

    rowOf(upload: Upload, theme: any) {
        let state: $UploadStateValue = upload.state;
        let failed = state === 'failed';
        let heading = new Row(8, 'start', 'center', false, null, null, { width: SizeValue.fill });
        heading.add(new Flexible(new Text(upload.file.name, 'label', theme.textPrimary, 1)));
        heading.add(new Text(FileUpload.statusOf(upload), 'caption', failed ? theme.colors('destructive').base : theme.textSecondary, 1));
        let row = new Column(8, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        row.add(heading);
        row.add(new ProgressBar(FileUpload.fraction(upload), failed ? 'destructive' : state === 'completed' ? 'success' : 'primary', null, { label: SdkStrings.uploadProgress(upload.file.name) }));
        let reason: any; 
        if (failed && (($0) => (($0 != null && $0.length > 0) && (reason = $0, true)))(FileUpload.reasonOf(upload))) row.add(new Text(reason, 'caption', theme.colors('destructive').base, 3));
        let actions = new Row(8);
        if (state === 'waiting' || state === 'sending') actions.add(new Button(VisualNode.fromString(SdkStrings.uploadPause), 'ghost', 'small', $eq$delegates$bound(upload, upload.pause)));
        if (state === 'paused') actions.add(new Button(VisualNode.fromString(SdkStrings.uploadResume), 'ghost', 'small', $eq$delegates$bound(upload, upload.resume)));
        if (state === 'waiting' || state === 'sending' || state === 'paused') actions.add(new Button(VisualNode.fromString(SdkStrings.uploadCancel), 'ghost', 'small', $eq$delegates$bound(upload, upload.cancel)));
        row.add(actions);
        return new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.all(Space.fromFloat(12)), background: theme.surface, border: new Border(1, theme.border), cornerRadius: new CornerRadii(theme.shape('medium')) }), row);
    }

    async choose(picker: any, uploads: any) {
        if (picker == null) return;
        let filters = this._config.policy.filters;
        if (this._config.multiple) {
            this.send(uploads, await picker.pickFilesAsync(filters, $eq$cancellation$none));
            return;
        }
        let file = await picker.pickFileAsync(filters, $eq$cancellation$none);
        if (!(file == null)) this.send(uploads, [file]);
    }

    send(uploads: any, files: PickedFile[]) {
        if (uploads == null || $eq$collections$count(files) === 0) return;
        let config = this._config;
        let count = config.multiple ? $eq$collections$count(files) : 1;
        this.setState(() => {
            for (let i = 0; i < count; i = i + 1 | 0) {
                let upload = uploads.start($eq$collections$item(files, i), config.policy);
                $eq$collections$listAdd(this._uploads, upload);
                $eq$collections$listAdd(this._subscriptions, upload.subscribe($eq$delegates$bound(this, this.changed)));
                if (upload.state === 'failed') this._announcement = FileUpload.announcement(upload);
            }
        });
    }

    changed(upload: Upload) {
        let arrived = upload.state === 'completed' && !$eq$collections$contains(this._reported, upload, 'item');
        this.setState(() => {
            if (arrived) {
                $eq$collections$listAdd(this._reported, upload);
                this._announcement = FileUpload.announcement(upload);
            } else if (upload.state === 'failed') {
                this._announcement = FileUpload.announcement(upload);
            }
        });
        let result: any; 
        if (arrived && (result = upload.result) != null) this._config.onCompleted(result);
    }

    static announcement(upload: Upload) {
        return upload.state === 'completed' ? SdkStrings.uploadAnnounceCompleted(upload.file.name) : SdkStrings.uploadAnnounceFailed(upload.file.name, FileUpload.reasonOf(upload));
    }

    static reasonOf(upload: Upload) {
        let refusal: any; 
        return (refusal = upload.refusal) != null ? SdkStrings.uploadRefused(upload.policy, refusal) : upload.error ?? '';
    }

    static statusOf(upload: Upload) {
        return (() => { const $s = upload.state; if ($s === 'waiting') return SdkStrings.uploadWaiting; if ($s === 'sending') return SdkStrings.uploadSending(SdkStrings.uploadSize(upload.sent), SdkStrings.uploadSize(upload.size)); if ($s === 'paused') return SdkStrings.uploadPaused; if ($s === 'completed') return SdkStrings.uploadCompleted; if ($s === 'cancelled') return SdkStrings.uploadCancelled; return ''; })();
    }

    static fraction(upload: Upload) {
        return upload.size === 0n ? 1 : Math.fround((Number(upload.sent) / Number(upload.size)));
    }

    static accepted(policy: UploadPolicy) {
        let formats = SdkStrings.uploadFormats(policy);
        let size = SdkStrings.uploadSize(policy.maxSize);
        return formats.length === 0 ? SdkStrings.uploadAcceptsAny(size) : SdkStrings.uploadAccepts(formats, size);
    }
}

