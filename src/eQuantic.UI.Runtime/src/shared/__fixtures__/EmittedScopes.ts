import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is, typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { EmittedScopedBase } from "./EmittedScopedBase";
import { EmittedLease } from "./EmittedLease";
import { EmittedPointer } from "./EmittedPointer";

export class EmittedScopes extends EmittedScopedBase {
    constructor() {
        const $$_first: number = (() => { let first!: EmittedPointer; return EmittedScopes.find(0, { get v() { return first; }, set v($v) { first = $v; } }) ? first.members.length : 0; })();
        let held!: EmittedPointer;
        super(EmittedScopes.find(1, { get v() { return held; }, set v($v) { held = $v; } }) ? held.members.length : 0);
        this._first = $$_first;
    }

    _first!: number;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (EmittedScopes.$slots === null) {
            if (EmittedScopes.$failure !== null) throw EmittedScopes.$failure;
            let $slots: any = EmittedScopes.$slots = {};
            try {
                $slots.pointers = null;
                $slots.lists = null;
                $slots.pointers = $eq$collections$dictionary<number, EmittedPointer>();
                $slots.lists = $eq$collections$dictionary<number, any>();
            } catch ($error) {
                EmittedScopes.$slots = null;
                throw EmittedScopes.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Web.Tests.Fixtures.EmittedScopes', $error);
            }
        }
        return EmittedScopes.$slots;
    }

    static get pointers(): any {
        return EmittedScopes.$init().pointers;
    }

    static set pointers(value: any) {
        EmittedScopes.$init().pointers = value;
    }

    static get lists(): any {
        return EmittedScopes.$init().lists;
    }

    static set lists(value: any) {
        EmittedScopes.$init().lists = value;
    }

    static find(id: number, found: { v: EmittedPointer }) {
        let pointer!: EmittedPointer; 
        found.v = (($0) => ($0.has(id) ? ((pointer = $0.get(id)), true) : ((pointer = null!), false)))(EmittedScopes.pointers) ? pointer : new EmittedPointer();
        return EmittedScopes.pointers.has(id);
    }

    static lease(id: number, held: { v: EmittedPointer }) {
        EmittedScopes.find(id, (held.v = held.v! as EmittedPointer, held));
        let total = 0;
        for (const member of $eq$collections$listWalk(held.v.members)) total = total + member.length | 0;
        return total > 0 ? new EmittedLease() : new EmittedLease();
    }

    while() {
        let total = 0;
        let id = 0;
        for (let next: EmittedPointer = undefined!; (($0, $1) => ($0.has($1) ? ((next = $0.get($1)), true) : ((next = null!), false)))(EmittedScopes.pointers, (($old) => (id = $old + 1 | 0, $old))(id));) for (const member of $eq$collections$listWalk(next.members)) total = total + member.length | 0;
        return total;
    }

    do() {
        let id = 0;
        for (let next: EmittedPointer = undefined!, $again = true; $again; $again = (($0) => ($0.has(id) ? ((next = $0.get(id)), true) : ((next = null!), false)))(EmittedScopes.pointers) && next.members.length > 0) {
            id = id + 1 | 0;
        }
        return id;
    }

    for() {
        let total = 0;
        for (let next: EmittedPointer = undefined!, id = 0; (($0) => ($0.has(id) ? ((next = $0.get(id)), true) : ((next = null!), false)))(EmittedScopes.pointers); id = id + 1 | 0) for (const member of $eq$collections$listWalk(next.members)) total = total + member.length | 0;
        return total;
    }

    using(id: number) {
        let total = 0;
        {
            let held!: EmittedPointer;
            const $disposable = EmittedScopes.lease(id, { get v() { return held; }, set v($v) { held = $v; } });
            try {
                for (const member of $eq$collections$listWalk(held.members)) total = total + member.length | 0;
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        return total;
    }

    filter(thrown: Error) {
        let total = 0;
        try {
            throw thrown;
        } catch ($e: any) {
            let e = $e;
            let held!: EmittedPointer;
            if ($eq$exceptions$filter(() => (($0, $1) => ($0.has($1) ? ((held = $0.get($1)), true) : ((held = null!), false)))(EmittedScopes.pointers, e.message.length))) {
                for (const member of $eq$collections$listWalk(held.members)) total = total + member.length | 0;
            } else {
                throw $e;
            }
        }
        return total;
    }

    section(kind: number) {
        let total = 0;
        {
            let held!: EmittedPointer;
            switch (kind) {
                case 1:
                    (($0) => ($0.has(kind) ? ((held = $0.get(kind)), true) : ((held = null!), false)))(EmittedScopes.pointers);
                    for (const member of $eq$collections$listWalk((held!).members)) total = total + member.length | 0;
                    break;
            }
        }
        return total;
    }

    guarded(kind: number) {
        let total = 0;
        {
            let held: EmittedPointer = undefined!;
            const $s = kind;
            if (($s > 1 && ((($0) => ($0.has(kind) ? ((held = $0.get(kind)), true) : ((held = null!), false)))(EmittedScopes.pointers)))) {
                for (const member of $eq$collections$listWalk(held.members)) total = total + member.length | 0;
            }
        }
        return total;
    }

    arm(kind: number) {
        return (() => {let held!: EmittedPointer;  const $s = kind; if (($s > 0) && ((($0) => ($0.has(kind) ? ((held = $0.get(kind)), true) : ((held = null!), false)))(EmittedScopes.pointers))) return held.members.length + this._first | 0; return 0; })();
    }

    arms(kind: number) {
        return (() => {let found: any;  const $s = kind; if (($s > 5) && ((($0) => ($0.has(kind) ? ((found = $0.get(kind)), true) : ((found = null!), false)))(EmittedScopes.pointers))) return found.members.length; if (($s > 0) && ((($0) => ($0.has(kind) ? ((found = $0.get(kind)), true) : ((found = null!), false)))(EmittedScopes.lists))) return found.length; return 0; })();
    }

    filters(thrown: Error) {
        try {
            throw thrown;
        } catch ($e: any) {
            let e = $e;
            let found: any;
            if ($eq$exceptions$is($e, 'System.ArgumentException') && $eq$exceptions$filter(() => (($0, $1) => ($0.has($1) ? ((found = $0.get($1)), true) : ((found = null!), false)))(EmittedScopes.pointers, e.message.length))) {
                return found.members.length;
            } else if ($eq$exceptions$filter(() => (($0, $1) => ($0.has($1) ? ((found = $0.get($1)), true) : ((found = null!), false)))(EmittedScopes.lists, e.message.length))) {
                return found.length;
            } else {
                throw $e;
            }
        }
    }

    guards(value: any) {
        {
            let id: any, found: any;
            const $s = value;
            if ((Number.isInteger($s) && (id = $s, (($0) => ($0.has(id) ? ((found = $0.get(id)), true) : ((found = null!), false)))(EmittedScopes.pointers)))) {
                return found.members.length;
            } else if ((typeof $s === 'string' && (found = $s, true))) {
                return found.length;
            }
        }
        return 0;
    }

    toJSON() {
        return $eq$json(this, ['count']);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedScopes';
    }
}

