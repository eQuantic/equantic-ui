import { DateTime } from "@equantic/runtime";
import { dateTime as $eq$time$dateTime } from "../../utils/datetime";
import { dec as $eq$num$dec } from "../../utils/decimal";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { arrayResize as $eq$collections$arrayResize } from "../../utils/list";
import { truncatedFromDecimal as $eq$num$truncatedFromDecimal } from "../../utils/number-convert";
import { intTryParse as $eq$num$intTryParse } from "../../utils/number-parse";
import { rectangular as $eq$collections$rectangular } from "../../utils/rectangular-array";
import { EmittedMeter } from "./EmittedMeter";

export class EmittedReferences {
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (EmittedReferences.$slots === null) {
            if (EmittedReferences.$failure !== null) throw EmittedReferences.$failure;
            let $slots: any = EmittedReferences.$slots = {};
            try {
                $slots.kept = EmittedMeter.$zero();
            } catch ($error) {
                EmittedReferences.$slots = null;
                throw EmittedReferences.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Web.Tests.Fixtures.EmittedReferences', $error);
            }
        }
        return EmittedReferences.$slots;
    }

    static get kept(): EmittedMeter {
        return EmittedReferences.$init().kept;
    }

    static set kept(value: EmittedMeter) {
        EmittedReferences.$init().kept = value;
    }

    static fill(meter: { v: EmittedMeter }) {
        return meter.v = new EmittedMeter(3);
    }

    static raise(meter: { v: EmittedMeter }, by: number) {
        (meter.v = meter.v.$clone(), (($0) => ($0.value = $0.value + by | 0))(meter.v));
        return meter.v.value;
    }

    static read(written: { v: EmittedMeter }, read: { v: EmittedMeter }) {
        (written.v = written.v.$clone(), written.v.value = 9);
        return read.v.value;
    }

    static swap<T>(one: { v: T }, other: { v: T }) {
        let held = one.v;
        one.v = other.v!;
        other.v = held!;
    }

    static first<T>(items: T[], found: { v: T }) {
        if (items.length > 0) {
            found.v = items[0]!;
            return true;
        }
        found.v = null!;
        return false;
    }

    static name(at: number, name: { v: string }) {
        name.v = (at > 0 ? 'a' : null)!;
        return at > 0;
    }

    static number(text: string, number: { v: number }) {
        return (($0, $1) => (($r: any) => ($r !== undefined ? (($1.v = $r), true) : (($1.v = 0), false)))($eq$num$intTryParse($0, 'int')))(text, number);
    }

    static lift(tone: { v: string }) {
        return tone.v = 'high';
    }

    static when(when: { v: DateTime }) {
        return when.v = $eq$time$dateTime.of(2020, 1, 2);
    }

    static locals() {
        let number: any = null;
        if (!EmittedReferences.number('5', { get v() { return number; }, set v($v) { number = $v; } })) return 0;
        let money: any = null;
        money = $eq$num$dec("1");
        EmittedReferences.swap({ get v() { return money; }, set v($v) { money = $v; } }, { get v() { return money; }, set v($v) { money = $v; } });
        let tone: string = null!;
        tone = 'low';
        EmittedReferences.lift((tone = tone! as string, { get v() { return tone; }, set v($v) { tone = $v; } }));
        let when: any = null;
        EmittedReferences.when({ get v() { return when; }, set v($v) { when = $v; } });
        let meter: EmittedMeter = EmittedMeter.$zero();
        EmittedReferences.fill((($z: any) => ({ get v() { return $z ?? meter; }, set v($v) { $z = null; meter = $v; } }))(EmittedMeter.$zero()));
        return (((number + $eq$num$truncatedFromDecimal(money, 'int') | 0) + when.year | 0) + meter.value | 0) + (tone === 'high' ? 1 : 0) | 0;
    }

    static parts(meter: EmittedMeter) {
        let { value: value } = (($d, $p0, $p1) => ($d.deconstruct($p0, $p1), { value: $p0.v, next: $p1.v } as { value: any; next: any }))(meter, { v: undefined! as any }, { v: undefined! as any });
        let next = null;
        ({ next: next } = (($d, $p0, $p1) => ($d.deconstruct($p0, $p1), { value: $p0.v, next: $p1.v } as { value: any; next: any }))(meter, { v: undefined! as any }, { v: undefined! as any }));
        let total = value + next | 0;
        for (const $element of [meter, new EmittedMeter(2)]) {
            const { next: each } = (($d, $p0, $p1) => ($d.deconstruct($p0, $p1), { value: $p0.v, next: $p1.v } as { value: any; next: any }))($element, { v: undefined! as any }, { v: undefined! as any });
            total = total + each | 0;
        }
        return total;
    }

    static same() {
        let meter = new EmittedMeter(1);
        (meter = meter.$clone(), meter.both((($r0) => ({ get v() { return meter; }, set v($v) { if (meter === $r0) Object.assign(meter, $v); else { meter = $v; } } }))(meter)));
        EmittedReferences.kept = meter;
        (EmittedReferences.kept = EmittedReferences.kept.$clone(), EmittedReferences.kept.both((($r0, $r1) => ({ get v() { return $r0.kept; }, set v($v) { if ($r0.kept === $r1) Object.assign($r0.kept, $v); else { $r0.kept = $v; } } }))(EmittedReferences, EmittedReferences.kept)));
        return EmittedReferences.read({ get v() { return meter; }, set v($v) { meter = $v; } }, { get v() { return meter; } }) + (meter = meter.$clone(), meter.raise()) | 0;
    }

    static grown(count: number) {
        let items = new Array(1).fill(0);
        (($0) => ($0.v = $eq$collections$arrayResize(Math.imul(count, 2), $0.v, () => 0)))((items = items! as number[], { get v() { return items; }, set v($v) { items = $v; } }));
        let cells = $eq$collections$rectangular([1, 2], () => 0);
        EmittedReferences.step((($r0) => ({ get v() { return $r0[0][$r0[1]]; }, set v($v) { $r0[0][$r0[1]] = $v; } }))(([cells.items, cells.at(0, 1)] as const)));
        return items.length + cells.item(0, 1) | 0;
    }

    static step(number: { v: number }) {
        return (($0) => (($old) => ($0.v = $old + 1 | 0, $old))($0.v))(number);
    }

    static asked(ask: { v: (value: number) => number }, first: { v: number } = { v: 1 }, then: { v: number } = { v: 2 }) {
        return ask.v(first.v) + then.v | 0;
    }

    static ask(seed: number) {
        return EmittedReferences.asked({ v: (number: number) => Math.imul(number, 2) }, { v: 1 }, { v: Math.imul(seed, 31) });
    }

    static told(reading: (text: string, number: { v: number }) => boolean) {
        let number: any; 
        return reading('4', { get v() { return number; }, set v($v) { number = $v; } }) ? number : 0;
    }

    static tell() {
        return EmittedReferences.told(EmittedReferences.number) + EmittedReferences.told((text: string, number: { v: number }) => (($0, $1) => (($r: any) => ($r !== undefined ? (($1.v = $r), true) : (($1.v = 0), false)))($eq$num$intTryParse($0, 'int')))(text, number)) | 0;
    }
}

