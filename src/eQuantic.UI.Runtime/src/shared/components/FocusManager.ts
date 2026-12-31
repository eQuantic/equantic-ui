import { $TraversalDirectionValue, $TraversalEdgeBehaviorValue, Point, Rect } from "../runtime-exports";
import { DirectionalStep } from "./DirectionalStep";
import { FocusAttachment } from "./FocusAttachment";
import { FocusEvent } from "./FocusEvent";
import { FocusMove } from "./FocusMove";
import { FocusNode } from "./FocusNode";
import { FocusRequest } from "./FocusRequest";
import { FocusScopeNode } from "./FocusScopeNode";
import { LayerFocus } from "./LayerFocus";
import { ModalLayer } from "./ModalLayer";
import { TraversalStop } from "./TraversalStop";
import { contains as $eq$collections$contains, count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { mapSet as $eq$mapSet } from "../../utils/overflow";

export class FocusManager {
    constructor(leavesViewAtRoot: boolean, boundsOf: (value: any) => Rect) {
        this._leavesViewAtRoot = false;
        this._none = [];
        this._stops = [];
        this._modal = null;
        this._modalPosition = null;
        this._layers = [];
        this._closed = [];
        this._entering = null;
        this._giving = null;
        this._watched = null;
        this._nodes = [];
        this._spare = [];
        this._frame = 0;
        this._primary = null;
        this._chain = null!;
        this._lost = null;
        this._lostChain = null!;
        this._lostPlace = -1;
        this._lostField = false;
        this._replaced = null;
        this._primaryNode = null;
        this._suspended = false;
        this._told = null!;
        this._toldOwner = null;
        this._request = null;
        this._boundsOf = null!;
        this._boxes = $eq$collections$dictionary<number, Rect>();
        this._noSteps = [];
        this._steps = null!;
        this._stepsEnd = null;
        this.requestAsked = null;
        this._leavesViewAtRoot = leavesViewAtRoot;
        this._boundsOf = boundsOf;
        this._chain = this._none;
        this._told = this._none;
        this._lostChain = this._none;
        this._steps = this._noSteps;
    }

    _leavesViewAtRoot!: boolean;
    _none!: FocusAttachment[];
    _stops!: TraversalStop[];
    _modal!: FocusScopeNode | null;
    _modalPosition!: any;
    _layers!: LayerFocus[];
    _closed!: FocusScopeNode[];
    _entering!: LayerFocus | null;
    _giving!: LayerFocus | null;
    _watched!: LayerFocus | null;
    _nodes!: FocusNode[];
    _spare!: FocusNode[];
    _frame!: number;
    _primary!: any;
    _chain!: FocusAttachment[];
    _lost!: any;
    _lostChain!: FocusAttachment[];
    _lostPlace!: number;
    _lostField!: boolean;
    _replaced!: FocusMove | null;
    _primaryNode!: FocusNode | null;
    _suspended!: boolean;
    _told!: FocusAttachment[];
    _toldOwner!: FocusNode | null;
    _request!: FocusRequest | null;
    _boundsOf!: (value: any) => Rect;
    _boxes!: any;
    _noSteps!: DirectionalStep[];
    _steps!: DirectionalStep[];
    _stepsEnd!: any;
    requestAsked!: (() => void) | null;

    get primaryFocus(): FocusNode | null {
        return this._toldOwner;
    }

    get primaryPosition(): any {
        return this._primary;
    }

    get keepsAnOpener(): boolean {
        return this._layers.length > 0 || this._giving != null || this._watched != null;
    }

    get openers(): any[] {
        let openers: any[] = [];
        for (const layer of $eq$collections$listWalk(this._layers)) if (layer.opener != null) $eq$collections$listAdd(openers, layer.opener);
        if (this._giving != null && this._giving.opener != null) $eq$collections$listAdd(openers, this._giving.opener);
        if (this._watched != null && this._watched.opener != null) $eq$collections$listAdd(openers, this._watched.opener);
        return openers;
    }

    suspend() {
        if (this._suspended) return;
        this._suspended = true;
        this.tell(this._none, null);
    }

    resume() {
        if (!this._suspended) return;
        this._suspended = false;
        this.tell(this._chain, this._primaryNode);
    }

    attach(stops: TraversalStop[], layers: ModalLayer[] | null = null) {
        this.keepWhatLeaves(stops);
        this._stops = stops;
        this._modal = null;
        this._modalPosition = null;
        if (layers != null) {
            for (const layer of $eq$collections$sequenceWalk(layers)) {
                if (!layer.onScreen) continue;
                this._modal = layer.scope;
                this._modalPosition = layer.position;
            }
        }
        let modal = this._modal;
        this._frame = this._frame + 1 | 0;
        let shown = this._spare;
        $eq$collections$listClear(shown);
        let wanting: FocusNode[] | null = null;
        for (const stop of $eq$collections$sequenceWalk(stops)) {
            let parent: FocusNode | null = null;
            let scope: FocusScopeNode | null = null;
            for (const attachment of $eq$collections$sequenceWalk(stop.chain)) {
                let node = attachment.node;
                if (!this.shownThisFrame(node)) {
                    let first = !(node.manager === this);
                    this.show(node, parent, scope, shown);
                    node.onFocusChange = attachment.onFocusChange;
                    if (first && attachment.autofocus) {
                        wanting ?? (wanting = []);
                        $eq$collections$listAdd(wanting, node);
                    }
                }
                parent = node;
                let own: any; 
                if ((node instanceof FocusScopeNode && (own = node, true))) scope = own;
            }
        }
        if (modal != null && !this.shownThisFrame(modal)) this.show(modal, null, null, shown);
        for (const node of $eq$collections$listWalk(this._nodes)) {
            if (this.shownThisFrame(node) || !(node.manager === this)) continue;
            node.manager = null;
            node.parent = null;
            node.enclosingScope = null;
            $eq$collections$listClear(node.children);
        }
        this._spare = this._nodes;
        this._nodes = shown;
        for (const node of $eq$collections$listWalk(shown)) { let scope: any; let child: any; if ((node instanceof FocusScopeNode && (scope = node, true)) && (child = scope.focusedChild) != null && !(child.enclosingScope === scope)) scope.focusedChild = null; }
        if (this._primary != null && this.indexOfStop(this._primary) < 0 && !this.isModalPosition(this._primary)) {
            this._replaced = this.inPlaceOfTheField();
            let moved: any; 
            this._primary = (moved = this._replaced) != null ? moved.to : null;
            this.forgetSteps();
        }
        this.settle(this.chainOf(this._primary));
        this.compareLayers(layers);
        if (layers != null) {
            for (const layer of $eq$collections$sequenceWalk(layers)) { let kept: any; if ((kept = this.layerOf(layer.scope)) != null) kept.onScreen = layer.onScreen; }
        }
        let pending: FocusRequest | null = null;
        for (const node of $eq$collections$listWalk(shown)) {
            if (node.pendingAsk <= 0) continue;
            if (pending == null || node.pendingAsk > pending.ticket) pending = new FocusRequest('focus', node, node.pendingAsk);
            node.pendingAsk = 0;
        }
        if (pending != null && (this._request == null || pending.ticket > this._request.ticket)) this._request = pending;
        if (wanting == null) return;
        for (const node of $eq$collections$listWalk(wanting)) this.keepForItsLayer(node);
        if (this._request != null) return;
        for (const node of $eq$collections$listWalk(wanting)) {
            if (this.textIsTakenIn(node.enclosingScope) || this.landing(node) < 0) continue;
            this._request = new FocusRequest('focus', node, 0);
            return;
        }
    }

    focused(position: any) {
        let moved: any; 
        if (position == null && (moved = this._replaced) != null) position = moved.to;
        this._primary = position;
        if (!(position === this._stepsEnd)) this.forgetSteps();
        let chain = this.chainOf(position);
        this.recordOpeners(position, chain);
        if (this.indexOfStop(position) >= 0) this._lost = null;
        if (this._watched != null && !(position === this._watched.opener) && (position != null || this.indexOfStop(this._watched.opener) >= 0)) this._watched = null;
        this.settle(chain);
    }

    traverse(forward: boolean) {
        return this.traverseFrom(this._primary, forward);
    }

    walks(position: any) {
        let at = this.indexOfStop(position);
        return at >= 0 && this.inModal(at) && this.traversable(at);
    }

    traverseFrom(from: any, forward: boolean) {
        let at = this.indexOfStop(from);
        let scope: FocusScopeNode | null = at >= 0 ? FocusManager.innermostScope($eq$collections$item(this._stops, at).chain) : null;
        let entering = at < 0;
        if (this._modal != null && (at < 0 || !this.under(at, this._modal))) {
            scope = this._modal;
            entering = true;
        }
        if (entering) {
            let enter = forward ? this.nextTraversable(scope, -1) : this.previousTraversable(scope, $eq$collections$count(this._stops));
            if (enter >= 0) return new FocusMove($eq$collections$item(this._stops, enter).position, false, true);
            return new FocusMove(scope != null && (scope === this._modal) ? this._modalPosition : null, false, true);
        }
        let next = forward ? this.nextTraversable(scope, at) : this.previousTraversable(scope, at);
        if (next >= 0) return new FocusMove($eq$collections$item(this._stops, next).position, false, true);
        return this.pastEdge(scope, forward ? this.lastUnder(scope) : this.firstUnder(scope), forward, from, at);
    }

    takeRequest() {
        let entering = this._entering;
        let giving = this._giving;
        let replaced = this._replaced;
        this._entering = null;
        this._giving = null;
        this._replaced = null;
        let owed = giving;
        for (const layer of $eq$collections$listWalk(this._layers)) {
            if (layer.placed) continue;
            layer.placed = true;
            if (owed == null || layer.opener != null) continue;
            layer.takeOver(owed);
            owed = null;
        }
        let asked = this.takeAsk();
        let move = asked;
        if (entering != null && (entering.scope === this._modal) && !this.focusIsInside(this._modal)) {
            let start: any; 
            if ((start = asked) != null && start.to != null) entering.start = start.to;
            move = this.enterLayer();
        } else if (asked == null && giving != null) move = this.givenBack(giving);
        if (this.isInAClosedLayer(this._lostChain)) this._lostPlace = -1;
        $eq$collections$listClear(this._closed);
        return move ?? replaced;
    }

    enterLayer() {
        if (this._modal == null || this.focusIsInside(this._modal)) return null;
        let layer = this.layerOf(this._modal);
        let at = this.indexOfStop((layer?.start ?? null));
        if (at >= 0 && (!this.inModal(at) || !this.requestable(at))) at = -1;
        let asked: any; 
        if (at < 0 && (asked = (layer?.autofocus ?? null)) != null) at = this.landing(asked);
        if (at < 0) at = this.landing(this._modal);
        if (at >= 0) return new FocusMove($eq$collections$item(this._stops, at).position, false, true, true);
        return this._primary == null && this._modalPosition == null ? null : new FocusMove(this._modalPosition, false, true, true);
    }

    layerOf(scope: FocusScopeNode) {
        for (const layer of $eq$collections$listWalk(this._layers)) if ((layer.scope === scope)) return layer;
        return null;
    }

    compareLayers(layers: ModalLayer[] | null) {
        if (this._watched != null && this.indexOfStop(this._watched.opener) < 0) {
            this._giving = this._watched;
            this._watched = null;
        }
        if (this.sameLayers(layers)) return;
        let open: LayerFocus[] = [];
        if (layers != null) {
            for (const layer of $eq$collections$sequenceWalk(layers)) {
                let known = this.layerOf(layer.scope);
                if (known == null) {
                    known = new LayerFocus(layer.scope);
                    layer.scope.focusedChild = null;
                    if ((layer.scope === this._modal)) this._entering = known;
                }
                $eq$collections$listAdd(open, known);
            }
        }
        for (const layer of $eq$collections$listWalk(this._layers)) {
            for (let closed: any; (closed = this.leftBy(layer.beneath, open)) != null;) layer.takeOver(closed);
        }
        let giving: LayerFocus | null = null;
        for (const layer of $eq$collections$listWalk(this._layers)) {
            if ($eq$collections$contains(open, layer, 'item')) continue;
            $eq$collections$listAdd(this._closed, layer.scope);
            if (giving == null || !this.takesItBack(giving) && this.takesItBack(layer)) giving = layer;
        }
        if (giving != null) {
            this._giving = giving;
            this._watched = null;
        }
        this._layers = open;
    }

    leftBy(scope: FocusScopeNode | null, open: LayerFocus[]) {
        let layer = scope == null ? null : this.layerOf(scope);
        return layer == null || $eq$collections$contains(open, layer, 'item') ? null : layer;
    }

    keepForItsLayer(node: FocusNode) {
        let scope = node.enclosingScope;
        while (scope != null && this.layerOf(scope) == null) scope = scope.enclosingScope;
        if (scope == null || (scope === this._modal)) return;
        let layer = this.layerOf(scope);
        if (layer != null && !layer.entered) layer.autofocus ?? (layer.autofocus = node);
    }

    sameLayers(layers: ModalLayer[] | null) {
        let count = layers == null ? 0 : $eq$collections$count(layers);
        if (count !== this._layers.length) return false;
        for (let i = 0; i < count; i = i + 1 | 0) if (!($eq$collections$item(layers!, i).scope === this._layers[i].scope)) return false;
        return true;
    }

    takesItBack(layer: LayerFocus) {
        let at = this.indexOfStop(layer.opener);
        return at >= 0 && this.inModal(at) && this.requestable(at);
    }

    recordOpeners(position: any, chain: FocusAttachment[]) {
        for (const layer of $eq$collections$listWalk(this._layers)) if ((layer.scope === this._modal) && FocusManager.contains(chain, layer.scope)) layer.enter();
        let lost = position != null && (position === this._lost) && this.indexOfStop(position) < 0;
        let from = lost ? this._lostChain : chain;
        let beneath: FocusScopeNode | null = null;
        for (const layer of $eq$collections$listWalk(this._layers)) if (layer.recorded && FocusManager.contains(from, layer.scope)) beneath = layer.scope;
        let opener = this.isInAClosedLayer(from) ? null : position;
        for (const layer of $eq$collections$listWalk(this._layers)) {
            if (layer.recorded) continue;
            layer.recorded = true;
            if (opener == null || FocusManager.contains(from, layer.scope)) continue;
            layer.opener = opener;
            layer.beneath = beneath;
            layer.place = lost ? this._lostPlace : this.placeOf(opener, from, beneath);
        }
    }

    keepWhatLeaves(stops: TraversalStop[]) {
        if (this._primary == null || this.indexOfStop(this._primary) < 0) return;
        for (const stop of $eq$collections$sequenceWalk(stops)) if ((stop.position === this._primary)) return;
        let beneath: FocusScopeNode | null = null;
        for (const layer of $eq$collections$listWalk(this._layers)) if (FocusManager.contains(this._chain, layer.scope)) beneath = layer.scope;
        this._lost = this._primary;
        this._lostChain = this._chain;
        this._lostPlace = this.placeOf(this._primary, this._chain, beneath);
        this._lostField = $eq$collections$item(this._stops, this.indexOfStop(this._primary)).takesText && this.onlyStopOf(this._primaryNode) >= 0;
    }

    onlyStopOf(node: FocusNode | null) {
        let only = -1;
        if (node == null) return only;
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) {
            if (!(FocusManager.ownerOf($eq$collections$item(this._stops, i).chain) === node)) continue;
            if (only >= 0) return -1;
            only = i;
        }
        return only;
    }

    inPlaceOfTheField() {
        let at = this._lostField ? this.onlyStopOf(this._primaryNode) : -1;
        if (at < 0 || !$eq$collections$item(this._stops, at).takesText || !this.inModal(at) || !this.requestable(at)) return null;
        return new FocusMove($eq$collections$item(this._stops, at).position, false, false, false, null, this._primary);
    }

    placeOf(position: any, chain: FocusAttachment[], beneath: FocusScopeNode | null) {
        let at = this.indexOfStop(position);
        if (at < 0) return -1;
        let place = 0;
        for (let i = 0; i < at; i = i + 1 | 0) if (this.under(i, beneath) && this.traversable(i) && !this.inALayerOutside(i, chain)) place = place + 1 | 0;
        return place;
    }

    inALayerOutside(stop: number, chain: FocusAttachment[]) {
        for (const layer of $eq$collections$listWalk(this._layers)) if (FocusManager.contains($eq$collections$item(this._stops, stop).chain, layer.scope) && !FocusManager.contains(chain, layer.scope)) return true;
        return false;
    }

    isInAClosedLayer(chain: FocusAttachment[]) {
        for (const scope of $eq$collections$listWalk(this._closed)) if (FocusManager.contains(chain, scope)) return true;
        return false;
    }

    givenBack(layer: LayerFocus): FocusMove | null {
        if (this._primary != null && !this.isInAClosedLayer(this._chain)) return null;
        if (layer.opener == null) return this.enterLayer();
        if (this.takesItBack(layer)) {
            this._watched = layer;
            return new FocusMove(layer.opener, false, true, false, layer.opener);
        }
        if (layer.place < 0 || !(layer.beneath === this._modal)) {
            let hidden: any; 
            return (hidden = this.hiddenLayerOf(layer.beneath)) != null ? this.givenBack(hidden) : this.enterLayer();
        }
        let last = -1;
        let place = 0;
        for (let i = 0; i < $eq$collections$count(this._stops) && place <= layer.place; i = i + 1 | 0) {
            if (!this.inModal(i) || !this.traversable(i) || this.isInAClosedLayer($eq$collections$item(this._stops, i).chain)) continue;
            last = i;
            place = place + 1 | 0;
        }
        return last < 0 ? this.enterLayer() : new FocusMove($eq$collections$item(this._stops, last).position, false, true, false, layer.opener);
    }

    hiddenLayerOf(scope: FocusScopeNode | null) {
        let layer = scope == null ? null : this.layerOf(scope);
        return layer == null || layer.onScreen ? null : layer;
    }

    takeAsk() {
        let request = this._request;
        this._request = null;
        if (request == null) return null;
        if (request.kind !== 'direction') return this.moveOf(request);
        let directed = this.directedBy(request);
        let made = this.settled(directed[0]);
        this._steps = directed[1];
        let landing: any; 
        this._stepsEnd = (landing = made) != null ? landing.to : this._primary;
        return made;
    }

    moveOf(request: FocusRequest) {
        if (request.kind === 'unfocus') return this.holds(request.node) ? new FocusMove(null, false, false) : null;
        if (request.kind === 'focus') {
            if (request.ticket === 0 && this.textIsTakenIn(request.node.enclosingScope)) return null;
            let at = this.landing(request.node);
            if (at < 0) return null;
            let position = $eq$collections$item(this._stops, at).position;
            return (position === this._primary) ? null : new FocusMove(position, false, false);
        }
        if (request.kind === 'direction') return this.settled(this.directedBy(request)[0]);
        let move = this.traverseFrom(request.chained ? request.from : this._primary, request.kind === 'next');
        if (move.leavesView) return null;
        return this.settled(move);
    }

    settled(move: FocusMove) {
        if (move.to == null) return this._primary == null ? null : move;
        return (move.to === this._primary) ? null : move;
    }

    requests(node: FocusNode) {
        return this._request != null && this._request.kind === 'focus' && (this._request.node === node);
    }

    holds(node: FocusNode) {
        return FocusManager.contains(this._chain, node);
    }

    ask(request: FocusRequest) {
        this._request = request;
        this.requestAsked?.();
    }

    askToMove(node: FocusNode, forward: boolean) {
        let chained = this._request != null;
        let from = chained ? this.lands(this._request!) : this._primary;
        let move = this.traverseFrom(from, forward);
        if (move.leavesView) return false;
        this.ask(new FocusRequest(forward ? 'next' : 'previous', node, FocusNode.nextAsk(), chained, from));
        return move.to != null && !(move.to === from);
    }

    lands(request: FocusRequest) {
        let move: any; 
        return (move = this.moveOf(request)) != null ? move.to : this._primary;
    }

    askInDirection(node: FocusNode, direction: $TraversalDirectionValue) {
        let chained = this._request != null;
        let from = chained ? this.lands(this._request!) : this._primary;
        let steps = chained ? this.stepsAfter(this._request!) : this.currentSteps();
        let move = this.directed(from, direction, steps)[0];
        this.ask(new FocusRequest('direction', node, FocusNode.nextAsk(), chained, from, direction, steps));
        return move.to != null && !(move.to === from);
    }

    forgetSteps() {
        this._steps = this._noSteps;
        this._stepsEnd = null;
    }

    currentSteps() {
        return this._primary != null && (this._primary === this._stepsEnd) ? this._steps : this._noSteps;
    }

    stepsAfter(request: FocusRequest) {
        if (request.kind === 'direction') return this.directedBy(request)[1];
        return this.moveOf(request) == null ? this.currentSteps() : this._noSteps;
    }

    directedBy(request: FocusRequest): [FocusMove, DirectionalStep[]] {
        return request.chained ? this.directed(request.from, request.direction, request.steps ?? this._noSteps) : this.directed(this._primary, request.direction, this.currentSteps());
    }

    directed(from: any, direction: $TraversalDirectionValue, steps: DirectionalStep[]): [FocusMove, DirectionalStep[]] {
        this._boxes.clear();
        let at = this.indexOfStop(from);
        let scope: FocusScopeNode | null = at >= 0 ? FocusManager.innermostScope($eq$collections$item(this._stops, at).chain) : null;
        if (this._modal != null && (at < 0 || !this.under(at, this._modal))) {
            scope = this._modal;
            at = -1;
        }
        if (at < 0) {
            let first = this.firstInDirection(scope, direction);
            return [first >= 0 ? this.walked(first) : new FocusMove(from, false, true), this._noSteps];
        }
        if ($eq$collections$count(steps) > 0 && $eq$collections$item(steps, 0).direction !== direction) {
            if (FocusManager.vertical($eq$collections$item(steps, 0).direction) === FocusManager.vertical(direction)) {
                let back = this.indexOfStop($eq$collections$item(steps, $eq$collections$count(steps) - 1 | 0).position);
                if (back >= 0 && back !== at && this.candidate(back, scope) && FocusManager.towards(this.box(back).center, this.box(at).center, direction)) return [this.walked(back), FocusManager.without(steps)];
            }
            steps = this._noSteps;
        }
        let found = this.search(at, scope, direction, true);
        if (found >= 0) return [this.walked(found), FocusManager.with(steps, $eq$collections$item(this._stops, at).position, direction)];
        return this.pastDirectionalEdge(scope, at, direction, from, steps);
    }

    pastDirectionalEdge(scope: FocusScopeNode | null, at: number, direction: $TraversalDirectionValue, from: any, steps: DirectionalStep[]): [FocusMove, DirectionalStep[]] {
        if (scope == null) return [new FocusMove(from, false, true), steps];
        let behavior: $TraversalEdgeBehaviorValue = scope.directionalTraversalEdgeBehavior;
        if ((scope === this._modal) && behavior === 'parentScope') behavior = 'closedLoop';
        if (behavior === 'stop') return [new FocusMove(from, false, true), steps];
        if (behavior === 'closedLoop') {
            let wrapped = this.search(at, scope, direction, false);
            return wrapped >= 0 ? [this.walked(wrapped), this._noSteps] : [new FocusMove(from, false, true), steps];
        }
        let outer = FocusManager.scopeOutside($eq$collections$item(this._stops, at).chain, scope);
        let found = this.search(at, outer, direction, true);
        if (found >= 0) return [this.walked(found), this._noSteps];
        return this.pastDirectionalEdge(outer, at, direction, from, steps);
    }

    search(at: number, scope: FocusScopeNode | null, direction: $TraversalDirectionValue, forward: boolean) {
        let target = this.box(at);
        let centre = target.center;
        let vertical = FocusManager.vertical(direction);
        let eligible: number[] = [];
        for (const stop of $eq$collections$listWalk(this.candidates(scope))) if (stop !== at && !FocusManager.sameBox(this.box(stop), target) && FocusManager.past(this.box(stop), target, direction, forward)) $eq$collections$listAdd(eligible, stop);
        if (eligible.length === 0) return -1;
        FocusManager.sort(eligible, (a: number, b: number) => vertical ? FocusManager.compare(this.box(a).center.y, this.box(b).center.y) : FocusManager.compare(this.box(a).center.x, this.box(b).center.x));
        if (direction === 'up' || direction === 'left') FocusManager.reverse(eligible);
        let inBand: number[] = [];
        for (let i = 0; i < eligible.length; i = i + 1 | 0) if (FocusManager.inBand(this.box(eligible[i]), target, vertical)) $eq$collections$listAdd(inBand, eligible[i]);
        if (inBand.length > 0) {
            FocusManager.sort(inBand, (a: number, b: number) => FocusManager.nearer(this.box(a).center, this.box(b).center, centre, vertical));
            return forward ? inBand[0] : inBand[inBand.length - 1 | 0];
        }
        FocusManager.sort(eligible, (a: number, b: number) => FocusManager.nearerEdge(this.box(a), this.box(b), centre, vertical));
        return forward ? eligible[0] : eligible[eligible.length - 1 | 0];
    }

    firstInDirection(scope: FocusScopeNode | null, direction: $TraversalDirectionValue) {
        let stops = this.candidates(scope);
        if (stops.length === 0) return -1;
        FocusManager.sort(stops, (a: number, b: number) => FocusManager.compare(FocusManager.entry(this.box(a), direction), FocusManager.entry(this.box(b), direction)));
        return stops[0];
    }

    static entry(box: Rect, direction: $TraversalDirectionValue) {
        if (direction === 'down') return box.top;
        if (direction === 'up') return -box.bottom;
        if (direction === 'right') return box.left;
        return -box.right;
    }

    candidates(scope: FocusScopeNode | null) {
        let stops: number[] = [];
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.candidate(i, scope)) $eq$collections$listAdd(stops, i);
        return stops;
    }

    candidate(stop: number, scope: FocusScopeNode | null) {
        return this.under(stop, scope) && this.inModal(stop) && this.traversable(stop) && !this.box(stop).isEmpty;
    }

    box(stop: number) {
        let known!: Rect; 
        if ((($0) => ($0.has(stop) ? ((known = $0.get(stop)), true) : ((known = new Rect()), false)))(this._boxes)) return known;
        let box = this._boundsOf($eq$collections$item(this._stops, stop).position);
        $eq$mapSet(this._boxes, stop, box);
        return box;
    }

    walked(stop: number) {
        return new FocusMove($eq$collections$item(this._stops, stop).position, false, true);
    }

    static vertical(direction: $TraversalDirectionValue) {
        return direction === 'up' || direction === 'down';
    }

    static towards(centre: Point, from: Point, direction: $TraversalDirectionValue) {
        if (direction === 'up') return centre.y < from.y;
        if (direction === 'down') return centre.y > from.y;
        if (direction === 'left') return centre.x < from.x;
        return centre.x > from.x;
    }

    static past(box: Rect, target: Rect, direction: $TraversalDirectionValue, forward: boolean) {
        let centre = box.center;
        if (direction === 'up') return forward ? centre.y <= target.top : centre.y >= target.top;
        if (direction === 'down') return forward ? centre.y >= target.bottom : centre.y <= target.bottom;
        if (direction === 'left') return forward ? centre.x <= target.left : centre.x >= target.left;
        return forward ? centre.x >= target.right : centre.x <= target.right;
    }

    static inBand(box: Rect, target: Rect, vertical: boolean) {
        return vertical ? Math.max(box.left, target.left) < Math.min(box.right, target.right) && box.top < box.bottom : Math.max(box.top, target.top) < Math.min(box.bottom, target.bottom) && box.left < box.right;
    }

    static nearer(a: Point, b: Point, centre: Point, vertical: boolean) {
        let dy = FocusManager.compare(Math.abs(Math.fround(a.y - centre.y)), Math.abs(Math.fround(b.y - centre.y)));
        let dx = FocusManager.compare(Math.abs(Math.fround(a.x - centre.x)), Math.abs(Math.fround(b.x - centre.x)));
        if (vertical) return dy !== 0 ? dy : dx;
        return dx !== 0 ? dx : dy;
    }

    static nearerEdge(a: Rect, b: Rect, centre: Point, vertical: boolean) {
        if (vertical) {
            let across = FocusManager.compare(FocusManager.edgeGap(a.left, a.right, centre.x), FocusManager.edgeGap(b.left, b.right, centre.x));
            return across !== 0 ? across : FocusManager.compare(Math.abs(Math.fround(a.center.y - centre.y)), Math.abs(Math.fround(b.center.y - centre.y)));
        }
        let acrossRows = FocusManager.compare(FocusManager.edgeGap(a.top, a.bottom, centre.y), FocusManager.edgeGap(b.top, b.bottom, centre.y));
        return acrossRows !== 0 ? acrossRows : FocusManager.compare(Math.abs(Math.fround(a.center.x - centre.x)), Math.abs(Math.fround(b.center.x - centre.x)));
    }

    static edgeGap(start: number, end: number, at: number) {
        let edge = Math.abs(Math.fround(start - at)) < Math.abs(Math.fround(end - at)) ? start : end;
        return Math.abs(Math.fround(edge - at));
    }

    static compare(a: number, b: number) {
        return a < b ? -1 : a > b ? 1 : 0;
    }

    static sameBox(a: Rect, b: Rect) {
        return a.x === b.x && a.y === b.y && a.width === b.width && a.height === b.height;
    }

    static sort(stops: number[], compare: (arg1: number, arg2: number) => number) {
        for (let i = 1; i < stops.length; i = i + 1 | 0) {
            let moving = stops[i];
            let j = i - 1 | 0;
            while (j >= 0 && compare(stops[j], moving) > 0) {
                $eq$collections$listSet(stops, j + 1 | 0, stops[j]);
                j = j - 1 | 0;
            }
            $eq$collections$listSet(stops, j + 1 | 0, moving);
        }
    }

    static reverse(stops: number[]) {
        let last = stops.length - 1 | 0;
        for (let i = 0; i < (last - i | 0); i = i + 1 | 0) {
            let kept = stops[i];
            $eq$collections$listSet(stops, i, stops[last - i | 0]);
            $eq$collections$listSet(stops, last - i | 0, kept);
        }
    }

    static with(steps: DirectionalStep[], position: any, direction: $TraversalDirectionValue) {
        let grown: DirectionalStep[] = [];
        for (let i = 0; i < $eq$collections$count(steps); i = i + 1 | 0) $eq$collections$listAdd(grown, $eq$collections$item(steps, i));
        $eq$collections$listAdd(grown, new DirectionalStep(position, direction));
        return grown;
    }

    static without(steps: DirectionalStep[]) {
        let kept: DirectionalStep[] = [];
        for (let i = 0; (i + 1 | 0) < $eq$collections$count(steps); i = i + 1 | 0) $eq$collections$listAdd(kept, $eq$collections$item(steps, i));
        return kept;
    }

    shownThisFrame(node: FocusNode) {
        return node.frame === this._frame && (node.manager === this);
    }

    show(node: FocusNode, parent: FocusNode | null, scope: FocusScopeNode | null, shown: FocusNode[]) {
        node.frame = this._frame;
        node.manager = this;
        node.parent = parent;
        node.enclosingScope = scope;
        $eq$collections$listClear(node.children);
        (parent == null ? null : $eq$collections$listAdd(parent.children, node));
        $eq$collections$listAdd(shown, node);
    }

    focusIsInside(scope: FocusScopeNode | null) {
        return this._primary != null && (scope == null || FocusManager.contains(this._chain, scope));
    }

    textIsTakenIn(scope: FocusScopeNode | null) {
        let at = this.indexOfStop(this._primary);
        return at >= 0 && $eq$collections$item(this._stops, at).takesText && this.focusIsInside(scope);
    }

    settle(next: FocusAttachment[]) {
        let owner = FocusManager.ownerOf(next);
        if (owner == null && $eq$collections$count(next) > 0 && this._modalPosition != null && (this._primary === this._modalPosition)) owner = this._modal;
        let moved = !FocusManager.sameNodes(this._chain, next) || !(owner === this._primaryNode);
        this._chain = next;
        this._primaryNode = owner;
        if (moved) for (let i = 0; (i + 1 | 0) < $eq$collections$count(next); i = i + 1 | 0) { let scope: any; if ((($0) => ($0 instanceof FocusScopeNode && (scope = $0, true)))($eq$collections$item(next, i).node)) scope.focusedChild = $eq$collections$item(next, i + 1 | 0).node; }
        if (!this._suspended) this.tell(next, owner);
    }

    tell(next: FocusAttachment[], owner: FocusNode | null) {
        let previous = this._told;
        let changed = !FocusManager.sameNodes(previous, next) || !(owner === this._toldOwner);
        this._told = next;
        this._toldOwner = owner;
        if (!changed) return;
        let events: FocusEvent[] = [];
        let seen: FocusNode[] = [];
        let depth = Math.max($eq$collections$count(previous), $eq$collections$count(next));
        for (let d = 0; d < depth; d = d + 1 | 0) {
            if (d < $eq$collections$count(previous)) FocusManager.observe($eq$collections$item(previous, d).node, next, owner, seen, events);
            if (d < $eq$collections$count(next)) FocusManager.observe($eq$collections$item(next, d).node, next, owner, seen, events);
        }
        for (const heard of $eq$collections$listWalk(events)) {
            heard.node.raiseChanged();
            if (heard.focusChanged) heard.node.onFocusChange?.(heard.hasFocus);
        }
    }

    static observe(node: FocusNode, next: FocusAttachment[], owner: FocusNode | null, seen: FocusNode[], events: FocusEvent[]) {
        if ($eq$collections$contains(seen, node, 'item')) return;
        $eq$collections$listAdd(seen, node);
        let hasFocus = FocusManager.contains(next, node);
        let hasPrimary = (node === owner);
        let focusChanged = node.hasFocus !== hasFocus;
        let changed = focusChanged || node.hasPrimaryFocus !== hasPrimary;
        node.hasFocus = hasFocus;
        node.hasPrimaryFocus = hasPrimary;
        if (changed) $eq$collections$listAdd(events, new FocusEvent(node, hasFocus, focusChanged));
    }

    landing(node: FocusNode): number {
        if (!(node.manager === this) || !node.canRequestFocus) return -1;
        let scope: any; 
        if ((node instanceof FocusScopeNode && (scope = node, true))) {
            let child: any; 
            if ((child = scope.focusedChild) != null && !(child === scope)) {
                let inChild = this.landing(child);
                if (inChild >= 0) return inChild;
            }
            for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.inModal(i) && this.under(i, scope) && this.traversable(i)) return i;
            return -1;
        }
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.inModal(i) && (FocusManager.ownerOf($eq$collections$item(this._stops, i).chain) === node)) return i;
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.inModal(i) && FocusManager.contains($eq$collections$item(this._stops, i).chain, node) && this.requestable(i)) return i;
        return -1;
    }

    pastEdge(scope: FocusScopeNode | null, edge: number, forward: boolean, from: any, at: number): FocusMove {
        if (scope == null) {
            if (this._leavesViewAtRoot) return new FocusMove(null, true, true);
            return this.wrapped(null, forward, from);
        }
        let behavior: $TraversalEdgeBehaviorValue = scope.traversalEdgeBehavior;
        if ((scope === this._modal)) behavior = 'closedLoop';
        if (behavior === 'stop') return new FocusMove(from, false, true);
        if (behavior === 'closedLoop') return this.wrapped(scope, forward, from);
        let outer = FocusManager.scopeOutside($eq$collections$item(this._stops, at).chain, scope);
        let next = forward ? this.nextTraversable(outer, edge) : this.previousTraversable(outer, edge);
        if (next >= 0) return new FocusMove($eq$collections$item(this._stops, next).position, false, true);
        return this.pastEdge(outer, forward ? this.lastUnder(outer) : this.firstUnder(outer), forward, from, at);
    }

    wrapped(scope: FocusScopeNode | null, forward: boolean, from: any) {
        let at = forward ? this.nextTraversable(scope, -1) : this.previousTraversable(scope, $eq$collections$count(this._stops));
        return at >= 0 ? new FocusMove($eq$collections$item(this._stops, at).position, false, true) : new FocusMove(from, false, true);
    }

    chainOf(position: any) {
        if (position == null) return this._none;
        let at = this.indexOfStop(position);
        if (at >= 0) return $eq$collections$item(this._stops, at).chain;
        if (this._modal != null && this.isModalPosition(position)) {
            let chain: FocusAttachment[] = [];
            $eq$collections$listAdd(chain, new FocusAttachment(this._modal, null, false));
            return chain;
        }
        return this._none;
    }

    isModalPosition(position: any) {
        return position != null && this._modalPosition != null && (position === this._modalPosition);
    }

    indexOfStop(position: any) {
        if (position == null) return -1;
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (($eq$collections$item(this._stops, i).position === position)) return i;
        return -1;
    }

    under(stop: number, scope: FocusScopeNode | null) {
        return scope == null || FocusManager.contains($eq$collections$item(this._stops, stop).chain, scope);
    }

    inModal(stop: number) {
        return this._modal == null || FocusManager.contains($eq$collections$item(this._stops, stop).chain, this._modal);
    }

    traversable(stop: number) {
        if ($eq$collections$item(this._stops, stop).skipTraversal) return false;
        let owner = FocusManager.ownerOf($eq$collections$item(this._stops, stop).chain);
        return owner == null || owner.canRequestFocus && !owner.skipTraversal;
    }

    requestable(stop: number) {
        let owner = FocusManager.ownerOf($eq$collections$item(this._stops, stop).chain);
        return owner == null || owner.canRequestFocus;
    }

    nextTraversable(scope: FocusScopeNode | null, after: number) {
        for (let i = after + 1 | 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.under(i, scope) && this.traversable(i)) return i;
        return -1;
    }

    previousTraversable(scope: FocusScopeNode | null, before: number) {
        for (let i = before - 1 | 0; i >= 0; i = i - 1 | 0) if (this.under(i, scope) && this.traversable(i)) return i;
        return -1;
    }

    lastUnder(scope: FocusScopeNode | null) {
        for (let i = $eq$collections$count(this._stops) - 1 | 0; i >= 0; i = i - 1 | 0) if (this.under(i, scope)) return i;
        return -1;
    }

    firstUnder(scope: FocusScopeNode | null) {
        for (let i = 0; i < $eq$collections$count(this._stops); i = i + 1 | 0) if (this.under(i, scope)) return i;
        return -1;
    }

    static sameNodes(a: FocusAttachment[], b: FocusAttachment[]) {
        if ((a === b)) return true;
        if ($eq$collections$count(a) !== $eq$collections$count(b)) return false;
        for (let i = 0; i < $eq$collections$count(a); i = i + 1 | 0) if (!($eq$collections$item(a, i).node === $eq$collections$item(b, i).node)) return false;
        return true;
    }

    static contains(chain: FocusAttachment[], node: FocusNode | null) {
        for (let i = 0; i < $eq$collections$count(chain); i = i + 1 | 0) if (($eq$collections$item(chain, i).node === node)) return true;
        return false;
    }

    static ownerOf(chain: FocusAttachment[]) {
        for (let i = $eq$collections$count(chain) - 1 | 0; i >= 0; i = i - 1 | 0) if (!($eq$collections$item(chain, i).node instanceof FocusScopeNode)) return $eq$collections$item(chain, i).node;
        return null;
    }

    static innermostScope(chain: FocusAttachment[]) {
        for (let i = $eq$collections$count(chain) - 1 | 0; i >= 0; i = i - 1 | 0) { let scope: any; if ((($0) => ($0 instanceof FocusScopeNode && (scope = $0, true)))($eq$collections$item(chain, i).node)) return scope; }
        return null;
    }

    static scopeOutside(chain: FocusAttachment[], scope: FocusScopeNode) {
        let at = $eq$collections$count(chain) - 1 | 0;
        while (at >= 0 && !($eq$collections$item(chain, at).node === scope)) at = at - 1 | 0;
        for (let i = at - 1 | 0; i >= 0; i = i - 1 | 0) { let outer: any; if ((($0) => ($0 instanceof FocusScopeNode && (outer = $0, true)))($eq$collections$item(chain, i).node)) return outer; }
        return null;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusManager';
    }
}

