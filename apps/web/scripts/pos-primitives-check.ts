import { readFileSync } from "node:fs";
import { createRequire } from "node:module";
import { createElement, type ReactElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { transpileModule, ModuleKind, JsxEmit, ScriptTarget } from "typescript";

type CompiledModule = NodeModule & { _compile: (content: string, filename: string) => void };
const require = createRequire(import.meta.url);
require.extensions[".tsx"] = (module, filename) => {
  const output = transpileModule(readFileSync(filename, "utf8"), { compilerOptions: { jsx: JsxEmit.ReactJSX, module: ModuleKind.CommonJS, target: ScriptTarget.ES2022 } }).outputText;
  (module as CompiledModule)._compile(output, filename);
};
const icons = require("../components/pos-icons.tsx") as typeof import("../components/pos-icons");
const pos = require("../components/pos-primitives.tsx") as typeof import("../components/pos-primitives");
const ok = (value: unknown, message: string) => { if (!value) throw new Error(message); };
const render = (element: ReactElement) => renderToStaticMarkup(element);
const has = (markup: string, text: string, name: string) => ok(markup.includes(text), `${name} is missing ${text}`);
const inert = (markup: string, name: string) => {
  ok(/\sinert(?:="")?/.test(markup) && markup.includes('aria-disabled="true"'), `${name} unavailable controls are not inert`);
};

for (const name of ["SellIcon", "ScheduleIcon", "ClientsIcon", "StaffIcon", "CatalogIcon", "ReportsIcon", "ThemeIcon", "BarcodeIcon", "ParkedSaleIcon", "RegisterIcon", "MenuIcon", "CloseIcon", "ChevronDownIcon", "ProfileIcon", "LogoutIcon", "BellIcon", "AddIcon", "RemoveIcon"] as const) {
  const markup = render(createElement(icons[name]));
  has(markup, 'viewBox="0 0 24 24"', name); has(markup, 'stroke="currentColor"', name);
  has(markup, 'aria-hidden="true"', name); has(markup, 'focusable="false"', name);
  ok(/<(path|rect|circle|polyline)\b/.test(markup), `${name} has no SVG geometry`);
}

const action = createElement("button", { "aria-label": "Disabled action", onClick: () => { throw new Error("inert action activated"); } }, "Act");
const rail = render(createElement(pos.PosRailDestination, { label: "Sell", icon: createElement(icons.SellIcon), href: "/dashboard", current: true }));
has(rail, 'href="/dashboard"', "PosRailDestination"); has(rail, 'aria-current="page"', "PosRailDestination");
const railUnavailable = render(createElement(pos.PosRailDestination, { label: "Catalog", icon: createElement(icons.CatalogIcon), availability: "coming-soon", mobile: true }));
has(railUnavailable, 'disabled=""', "PosRailDestination unavailable"); has(railUnavailable, "Coming soon", "PosRailDestination unavailable");
has(render(createElement(pos.PosBadge, { tone: "success", children: "Ready" })), "Ready", "PosBadge");
const stepper = render(createElement(pos.QuantityStepper, { value: 1, decrementLabel: "Decrease", incrementLabel: "Increase", onDecrement() {}, onIncrement() {}, decrementDisabled: true }));
has(stepper, 'aria-label="Decrease"', "QuantityStepper"); has(stepper, 'aria-label="Increase"', "QuantityStepper"); has(stepper, 'disabled=""', "QuantityStepper");
has(stepper, "width:28px;height:28px", "QuantityStepper desktop controls");
has(stepper, "width:44px;height:44px", "QuantityStepper touch controls");
const catalog = render(createElement(pos.CatalogItem, { variant: "row", title: "Catalog item", price: "$1", action, selected: true, unavailable: true }));
inert(catalog, "CatalogItem"); has(catalog, "Unavailable", "CatalogItem"); ok(!catalog.includes("aria-pressed"), "CatalogItem static surface uses aria-pressed");
const ticket = render(createElement(pos.TicketLine, { title: "Ticket line", amount: "$1", quantityControl: action, actions: action, unavailable: true }));
inert(ticket, "TicketLine"); has(ticket, "Unavailable", "TicketLine");
const provider = render(createElement(pos.ProviderChip, { label: "Provider", selected: true, onChange() {} }));
has(provider, 'aria-pressed="true"', "ProviderChip"); has(provider, 'min-height:44px', "ProviderChip target");
const tips = render(createElement(pos.TipSelector, { label: "Tip", value: "ten", onChange() {}, options: [{ value: "ten", label: "10%" }] }));
has(tips, 'aria-label="Tip"', "TipSelector"); has(tips, 'aria-pressed="true"', "TipSelector");
const entity = render(createElement(pos.EntityCard, { title: "Client", metadata: "Metadata", actions: action, selected: true, unavailable: true }));
inert(entity, "EntityCard"); has(entity, 'role="group"', "EntityCard"); has(entity, "Unavailable", "EntityCard"); ok(!entity.includes("aria-pressed"), "EntityCard static surface uses aria-pressed");
const payment = render(createElement(pos.PaymentMethodTile, { value: "cash", label: "Cash", selected: true, onChange() {} }));
has(payment, 'aria-pressed="true"', "PaymentMethodTile"); has(payment, 'min-height:96px', "PaymentMethodTile target");
const parked = render(createElement(pos.ParkedTicketCard, { identifier: "Parked 1", ageOrStatus: "Now", amount: "$1", metadata: "Metadata", actions: action, unavailable: true }));
inert(parked, "ParkedTicketCard"); has(parked, 'role="group"', "ParkedTicketCard"); has(parked, "Unavailable", "ParkedTicketCard"); ok(!parked.includes("aria-pressed"), "ParkedTicketCard static surface uses aria-pressed");
