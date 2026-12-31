import { DevelopmentNotices } from "../runtime-exports";
import { HeroCommit } from "./HeroCommit";
import { HeroFlight } from "./HeroFlight";
import { HeroSide } from "./HeroSide";
import { count as $eq$collections$count, remove as $eq$collections$remove } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { throwIfNull as $eq$guard$throwIfNull } from "../../utils/guards";
import { toArray as $eq$linq$toArray } from "../../utils/linq";
import { order as $eq$collections$order } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { held as $eq$held, asReference as $eq$reference } from "../../utils/marks";
import * as $eq$query from "../../utils/query";

export class HeroFlights {
    constructor(pathFailed: ((exception: Error) => void) | null = null) {
        this.pathFailed = pathFailed;
        this._live = [];
    }

    pathFailed!: ((exception: Error) => void) | null;
    _live!: HeroFlight[];

    get live(): HeroFlight[] {
        return this._live;
    }

    commit(departures: HeroSide[], arrivals: HeroSide[], reduced: boolean, nowMs: number) {
        $eq$guard$throwIfNull($eq$reference(departures), 'departures');
        $eq$guard$throwIfNull($eq$reference(arrivals), 'arrivals');
        let ended = $eq$linq$toArray($eq$query.where(this._live, (flight) => $eq$query.any(departures, (side) => (side.position === flight.to.position))));
        for (const flight of $eq$collections$listWalk(ended)) $eq$collections$remove(this._live, flight, 'item');
        let started: HeroFlight[] = [];
        for (const to of $eq$query.orderBy(arrivals, (side) => $eq$collections$count(side.within), $eq$collections$order('value', 'comparable'))) {
            let left = HeroFlights.shown(departures, to.node.tag);
            let arrived = HeroFlights.shown(arrivals, to.node.tag);
            if (to.box.isEmpty || left.length === 0) continue;
            if (left.length > 1 || arrived.length > 1) {
                if ((arrived[0] === to)) HeroFlights.tell(to.node.tag, left.length > 1, arrived.length > 1);
                continue;
            }
            if ($eq$query.any(to.within, $eq$delegates$bound(this, this.isDestination))) continue;
            let from = left[0];
            let turned = (ended.find((flight) => (flight.to.position === from.position) && !flight.fades) ?? null);
            let start = turned == null ? from.box : turned.boxAt(from.box, nowMs);
            let next = new HeroFlight(from, to, start, reduced, nowMs, this.pathFailed);
            if (next.isDone(nowMs)) continue;
            $eq$collections$listAdd(this._live, next);
            $eq$collections$listAdd(started, next);
        }
        return new HeroCommit($eq$held(started, 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.HeroFlight]'), $eq$held(ended, 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.HeroFlight]'));
    }

    advance(reduced: boolean, nowMs: number) {
        if (reduced) for (const flight of $eq$collections$listWalk(this._live)) flight.reduce(nowMs);
        let landed = $eq$linq$toArray($eq$query.where(this._live, (flight) => flight.isDone(nowMs)));
        for (const flight of $eq$collections$listWalk(landed)) $eq$collections$remove(this._live, flight, 'item');
        return landed;
    }

    static shown(sides: HeroSide[], tag: string) {
        return $eq$linq$toArray($eq$query.where(sides, (side) => side.node.tag === tag && !side.box.isEmpty));
    }

    isDestination(position: any) {
        return $eq$query.any(this._live, (flight) => (flight.to.position === position));
    }

    static tell(tag: string, twiceLeaving: boolean, twiceArriving: boolean) {
        let where = twiceLeaving && twiceArriving ? 'the screen that left and on the one that arrived' : twiceLeaving ? 'the screen that left' : 'the screen that arrived';
        DevelopmentNotices.say(`The Hero tag "${tag}" is on more than one Hero of ${where}, so none of them flew. ` + 'A tag names one Hero on a screen.');
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.HeroFlights';
    }
}

