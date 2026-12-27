import { escapeData as $eq$uri$escapeData } from "../../utils/uri-escaping";
import { EmittedRoutes$checkout } from "./EmittedRoutes$checkout";

export function EmittedRoutes$pay(order: string) {
    return `${EmittedRoutes$checkout}?order=${$eq$uri$escapeData(order)}`;
}

