import { Exception as $eq$exceptions$Exception } from "../../utils/exceptions";
import { FieldError } from "./FieldError";

export class ServerValidationException extends $eq$exceptions$Exception {
    static $types = ['eQuantic.UI.Primitives.ServerValidationException', 'System.Exception'];

    constructor(message: string, errors: FieldError[]) {
        super(message);
        this.errors = null!;
        this.errors = errors;
    }

    errors!: FieldError[];
}

