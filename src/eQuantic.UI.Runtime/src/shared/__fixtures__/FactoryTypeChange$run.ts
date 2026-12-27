import { closing as $eq$closing } from "../../utils/closures";
import { item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { GestureRecognizerFactoryWithHandlers } from "../components/GestureRecognizerFactoryWithHandlers";
import { GestureRouter } from "../components/GestureRouter";
import { ArenaProbe } from "./ArenaProbe";
import { HoldThenDrag } from "./HoldThenDrag";

export function FactoryTypeChange$run() {
    let heard: string[] = [];
    let router = new GestureRouter();
    let first = $eq$collections$item(router.recognizers('place', [$eq$closing(new GestureRecognizerFactoryWithHandlers(() => {
        $eq$collections$listAdd(heard, 'probe.create');
        return new ArenaProbe('probe', heard);
    }, (_) => $eq$collections$listAdd(heard, 'probe.initialize')), 'global::eQuantic.UI.Web.Tests.Fixtures.ArenaProbe')]), 0);
    let second = $eq$collections$item(router.recognizers('place', [$eq$closing(new GestureRecognizerFactoryWithHandlers(() => {
        $eq$collections$listAdd(heard, 'drag.create');
        return new HoldThenDrag();
    }, (drag) => $eq$collections$listAdd(heard, (drag === first) ? 'drag.initialize the probe' : 'drag.initialize its own')), 'global::eQuantic.Console.HoldThenDrag')]), 0);
    $eq$collections$listAdd(heard, (first === second) ? 'kept' : 'made new');
    return heard;
}

