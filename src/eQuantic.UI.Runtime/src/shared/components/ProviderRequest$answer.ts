import { UiThread$run } from "./UiThread$run";
import { CancellationToken } from "../../utils/cancellation";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is } from "../../utils/exceptions";

export async function ProviderRequest$answer<T>(ask: (value: CancellationToken) => T | null, cancellation: CancellationToken, failed: (exception: Error) => void, answered: (t: T | null) => void) {
    let answer = null;
    try {
        answer = await ask(cancellation);
    } catch ($e: any) {
        let error = $e;
        if ($eq$exceptions$is($e, 'System.OperationCanceledException') && $eq$exceptions$filter(() => cancellation.isCancellationRequested)) {
            return;
        } else {
            UiThread$run(() => failed(error));
        }
    }
    UiThread$run(() => answered(answer));
}

