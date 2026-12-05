import { $MaskCaseConversionValue } from "../runtime-exports";

export class MaskCharDescriptor {
    constructor(maskPosition: number = 0, charType: number = 0) {
        this.maskPosition = maskPosition;
        this.charType = charType;
        this.caseConversion = 'none';
        this.isAssigned = false;
    }

    maskPosition!: number;
    charType!: number;
    caseConversion!: $MaskCaseConversionValue;
    isAssigned!: boolean;

    get isEditPosition(): boolean {
        return this.charType === 2 || this.charType === 1;
    }

    get isLiteralPosition(): boolean {
        return this.charType === 8 || this.charType === 4;
    }

    toString(): string {
        return 'eQuantic.UI.Masking.MaskCharDescriptor';
    }
}

