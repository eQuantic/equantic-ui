import { $eq } from "@equantic/runtime";
import { EmittedRoutes$checkout } from "./EmittedRoutes$checkout";

export function EmittedRoutes$pay(order: string) {
    return `${EmittedRoutes$checkout}?order=${$eq.uri.escapeData(order)}`;
}

