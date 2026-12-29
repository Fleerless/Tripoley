import { test } from "node:test";
import assert from "node:assert/strict";
import { parse, diff } from "./detect.mjs";

function classify(before, after) {
  return diff(parse(before), parse(after));
}

const iface = (name, body) => `export interface ${name} {\n${body}\n}\n`;

test("an interface renamed with an identical shape is additive, not breaking", () => {
  const before = iface("GoogleRequest", "  idToken: string;");
  const after = iface("OAuthRequest", "  idToken: string;");

  const { breaking, additive } = classify(before, after);

  assert.deepEqual(breaking, []);
  assert.ok(additive.some((line) => line.includes("`GoogleRequest` was renamed to `OAuthRequest`")));
  assert.ok(!additive.some((line) => line.includes("`OAuthRequest` was added")));
});

test("an interface removed with no matching shape is breaking", () => {
  const before = iface("Gone", "  a: string;");
  const after = "";

  const { breaking } = classify(before, after);

  assert.deepEqual(breaking, ["Interface `Gone` was removed."]);
});

test("a removed interface and a differently-shaped added interface are not treated as a rename", () => {
  const before = iface("Foo", "  a: string;");
  const after = iface("Bar", "  x: number;");

  const { breaking, additive } = classify(before, after);

  assert.deepEqual(breaking, ["Interface `Foo` was removed."]);
  assert.ok(additive.includes("Interface `Bar` was added."));
});

test("removing a field is still breaking", () => {
  const before = iface("Foo", "  a: string;\n  b: string;");
  const after = iface("Foo", "  a: string;");

  const { breaking } = classify(before, after);

  assert.deepEqual(breaking, ["Field `Foo.b` was removed."]);
});

test("changing a field type is still breaking", () => {
  const before = iface("Foo", "  a: string;");
  const after = iface("Foo", "  a: number;");

  const { breaking } = classify(before, after);

  assert.deepEqual(breaking, ["Field `Foo.a` changed type from `string` to `number`."]);
});

test("an enum renamed with identical members is additive, not breaking", () => {
  const before = `export type Suit = "A" | "B";\n`;
  const after = `export type Rank = "A" | "B";\n`;

  const { breaking, additive } = classify(before, after);

  assert.deepEqual(breaking, []);
  assert.ok(additive.some((line) => line.includes("`Suit` was renamed to `Rank`")));
});

test("removing an enum member is still breaking", () => {
  const before = `export type Suit = "A" | "B";\n`;
  const after = `export type Suit = "A";\n`;

  const { breaking } = classify(before, after);

  assert.deepEqual(breaking, ["Enum `Suit` lost member `B`."]);
});
