import { VisualNode } from "../runtime-exports";
import { FocusNode } from "./FocusNode";
import { SdkStrings } from "./SdkStrings";
import { unwrap as $eq$nullable$value } from "../../utils/nullable";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { Focus } from "../focus-nodes";

export class NumberEntry {
    constructor(read: (value: string) => bigint | null, write: (value: bigint) => string, expected: () => string, name: (value: bigint) => string, focusNode: FocusNode | null, autofocus: boolean) {
        this._read = null!;
        this._write = null!;
        this._expected = null!;
        this._name = null!;
        this.focusNode = null;
        this.autofocus = false;
        this.typing = null;
        this._read = read;
        this._write = write;
        this._expected = expected;
        this._name = name;
        this.focusNode = focusNode;
        this.autofocus = autofocus;
    }

    _read!: (value: string) => bigint | null;
    _write!: (value: bigint) => string;
    _expected!: () => string;
    _name!: (value: bigint) => string;
    focusNode!: FocusNode | null;
    autofocus!: boolean;
    typing!: string | null;

    shown(number: bigint | null) {
        let value: any; 
        return this.typing ?? ((value = number) != null ? this._write(value) : '');
    }

    takes(text: string, min: bigint | null, max: bigint | null) {
        let number: any; 
        return (number = this._read(text)) != null && this.inRange(number, min, max) ? number : null;
    }

    inRange(number: bigint, min: bigint | null, max: bigint | null) {
        let least: any; let most: any; 
        return (!((least = min) != null) || number >= least) && (!((most = max) != null) || number <= most);
    }

    complaint(min: bigint | null, max: bigint | null) {
        let typed: any; 
        return (typed = this.typing) != null ? this.complaintAbout(typed, min, max) : null;
    }

    complaintAbout(typed: string, min: bigint | null, max: bigint | null) {
        if ($eq$text$trim(typed).length === 0) return null;
        let number: any; 
        if (!((number = this._read(typed)) != null)) return this._expected();
        if (this.inRange(number, min, max)) return null;
        let least: any; let most: any; 
        if ((least = min) != null && (most = max) != null) return SdkStrings.valueBetween(this._name(least), this._name(most));
        let floor: any; 
        return (floor = min) != null ? SdkStrings.valueAtLeast(this._name(floor)) : SdkStrings.valueAtMost(this._name($eq$nullable$value(max!)));
    }

    settles(min: bigint | null, max: bigint | null) {
        let typed: any; 
        return (typed = this.typing) != null && this.complaintAbout(typed, min, max) == null;
    }

    settling(input: VisualNode, min: bigint | null, max: bigint | null, settle: () => void) {
        return new Focus(input, null, false, (focused: boolean) => {
            if (!focused && this.settles(min, max)) settle();
        });
    }

    adopt(current: bigint | null, incoming: bigint | null, fresh: NumberEntry) {
        this.focusNode = fresh.focusNode;
        this.autofocus = fresh.autofocus;
        let buffer: any; 
        if ((buffer = this.typing) != null && incoming !== current && !this.says(buffer, incoming)) this.typing = null;
    }

    says(typed: string, number: bigint | null) {
        let read: any; 
        return $eq$text$trim(typed).length === 0 ? number == null : (read = this._read(typed)) != null && read === number;
    }

    toString(): string {
        return 'eQuantic.UI.Components.NumberEntry';
    }
}

