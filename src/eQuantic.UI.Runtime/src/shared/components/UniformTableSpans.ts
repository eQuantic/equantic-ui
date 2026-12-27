import { TableSpans } from "../runtime-exports";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { twinJson as $eq$json } from "../../utils/twin-json";

export class UniformTableSpans extends TableSpans {
    constructor(count: number, extent: number) {
        super();
        if (this.$count$UniformTableSpans === undefined) this.$count$UniformTableSpans = 0;
        this.extent = 0;
        this.$count$UniformTableSpans = Math.max(0, count);
        this.extent = Math.max(0, extent);
    }

    declare $count$UniformTableSpans: number;
    extent!: number;

    get count(): number {
        return this.$count$UniformTableSpans;
    }

    set count(value: number) {
        this.$count$UniformTableSpans = value;
    }

    get total(): number {
        return this.count * this.extent;
    }

    extentOf(_index: number) {
        return this.extent;
    }

    offsetOf(index: number) {
        return $eq$num$clamp(index, 0, this.count, 'int32') * this.extent;
    }

    indexAt(offset: number) {
        if (this.count === 0 || this.extent <= 0) return 0;
        return $eq$num$saturate($eq$num$clamp(Math.floor(offset / this.extent), 0, this.count - 1 | 0, 'double'));
    }

    toJSON() {
        return $eq$json(this);
    }
}

