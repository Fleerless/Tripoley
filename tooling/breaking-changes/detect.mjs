import { readFileSync } from "node:fs";
import { pathToFileURL } from "node:url";

export function parse(text) {
  const enums = new Map();
  const interfaces = new Map();
  const maps = new Map();
  const lines = text.split(/\r?\n/);
  let i = 0;
  while (i < lines.length) {
    const line = lines[i];

    const enumMatch = line.match(/^export type (\w+) = (.+);$/);
    if (enumMatch) {
      const members = [...enumMatch[2].matchAll(/"([^"]*)"/g)].map((m) => m[1]);
      enums.set(enumMatch[1], members);
      i += 1;
      continue;
    }

    const interfaceMatch = line.match(/^export interface (\w+) \{$/);
    if (interfaceMatch) {
      const fields = new Map();
      i += 1;
      while (i < lines.length && !lines[i].startsWith("}")) {
        const field = lines[i].match(/^\s+(\w+): (.+);$/);
        if (field) fields.set(field[1], field[2]);
        i += 1;
      }
      interfaces.set(interfaceMatch[1], fields);
      i += 1;
      continue;
    }

    const mapMatch = line.match(/^export const (\w+) = \{$/);
    if (mapMatch) {
      const entries = new Map();
      i += 1;
      while (i < lines.length && !lines[i].startsWith("}")) {
        const entry = lines[i].match(/^\s+(\w+): "([^"]*)",$/);
        if (entry) entries.set(entry[1], entry[2]);
        i += 1;
      }
      maps.set(mapMatch[1], entries);
      i += 1;
      continue;
    }

    i += 1;
  }
  return { enums, interfaces, maps };
}

function splitType(type) {
  const nullable = / \| null$/.test(type);
  return { core: type.replace(/ \| null$/, ""), nullable };
}

function sameFields(a, b) {
  if (a.size !== b.size) return false;
  for (const [field, type] of a) if (b.get(field) !== type) return false;
  return true;
}

function sameMembers(a, b) {
  if (a.length !== b.length) return false;
  const present = new Set(b);
  return a.every((member) => present.has(member));
}

function matchRenames(before, after, sameShape) {
  const renamedFrom = new Map();
  const renamedTo = new Set();
  for (const [oldName, shape] of before) {
    if (after.has(oldName)) continue;
    for (const [newName, candidate] of after) {
      if (before.has(newName) || renamedTo.has(newName)) continue;
      if (sameShape(shape, candidate)) {
        renamedFrom.set(oldName, newName);
        renamedTo.add(newName);
        break;
      }
    }
  }
  return { renamedFrom, renamedTo };
}

export function diff(before, after) {
  const breaking = [];
  const additive = [];

  const enumRenames = matchRenames(before.enums, after.enums, sameMembers);
  const interfaceRenames = matchRenames(before.interfaces, after.interfaces, sameFields);

  for (const [name, members] of before.enums) {
    if (!after.enums.has(name)) {
      if (enumRenames.renamedFrom.has(name))
        additive.push(`Enum \`${name}\` was renamed to \`${enumRenames.renamedFrom.get(name)}\` (same members).`);
      else breaking.push(`Enum \`${name}\` was removed.`);
      continue;
    }
    const next = after.enums.get(name);
    for (const member of members)
      if (!next.includes(member)) breaking.push(`Enum \`${name}\` lost member \`${member}\`.`);
  }
  for (const [name, members] of after.enums) {
    if (!before.enums.has(name)) {
      if (!enumRenames.renamedTo.has(name)) additive.push(`Enum \`${name}\` was added.`);
      continue;
    }
    const prev = before.enums.get(name);
    for (const member of members)
      if (!prev.includes(member)) additive.push(`Enum \`${name}\` gained member \`${member}\`.`);
  }

  for (const [name, fields] of before.interfaces) {
    if (!after.interfaces.has(name)) {
      if (interfaceRenames.renamedFrom.has(name))
        additive.push(`Interface \`${name}\` was renamed to \`${interfaceRenames.renamedFrom.get(name)}\` (same shape).`);
      else breaking.push(`Interface \`${name}\` was removed.`);
      continue;
    }
    const next = after.interfaces.get(name);
    for (const [field, type] of fields) {
      if (!next.has(field)) {
        breaking.push(`Field \`${name}.${field}\` was removed.`);
        continue;
      }
      const prevType = splitType(type);
      const nextType = splitType(next.get(field));
      if (prevType.core !== nextType.core)
        breaking.push(`Field \`${name}.${field}\` changed type from \`${type}\` to \`${next.get(field)}\`.`);
      else if (!prevType.nullable && nextType.nullable)
        breaking.push(`Field \`${name}.${field}\` became nullable.`);
    }
  }
  for (const [name, fields] of after.interfaces) {
    if (!before.interfaces.has(name)) {
      if (!interfaceRenames.renamedTo.has(name)) additive.push(`Interface \`${name}\` was added.`);
      continue;
    }
    const prev = before.interfaces.get(name);
    for (const [field, type] of fields) {
      if (!prev.has(field)) {
        additive.push(`Field \`${name}.${field}: ${type}\` was added.`);
        continue;
      }
      const prevType = splitType(prev.get(field));
      const nextType = splitType(type);
      if (prevType.core === nextType.core && prevType.nullable && !nextType.nullable)
        additive.push(`Field \`${name}.${field}\` is no longer nullable.`);
    }
  }

  for (const [mapName, entries] of before.maps) {
    const next = after.maps.get(mapName) ?? new Map();
    for (const [key, value] of entries) {
      if (!next.has(key)) breaking.push(`\`${mapName}.${key}\` was removed.`);
      else if (next.get(key) !== value)
        breaking.push(`\`${mapName}.${key}\` changed from \`${value}\` to \`${next.get(key)}\`.`);
    }
  }
  for (const [mapName, entries] of after.maps) {
    const prev = before.maps.get(mapName) ?? new Map();
    for (const [key] of entries) if (!prev.has(key)) additive.push(`\`${mapName}.${key}\` was added.`);
  }

  return { breaking, additive };
}

function report(breaking, additive) {
  const lines = [];
  if (breaking.length) {
    lines.push("## Breaking contract change detected");
    lines.push("");
    lines.push(
      `This PR changes \`contracts.ts\` in ${breaking.length} non-backward-compatible way(s). ` +
        "An older client already loaded in a browser may stop working against the new server " +
        "(see `docs/breaking-changes.md`). Mark the change `feat!:` or add a `BREAKING CHANGE:` " +
        "trailer so it surfaces in the release notes.",
    );
    lines.push("");
    for (const item of breaking) lines.push(`- ${item}`);
  } else {
    lines.push("## No breaking contract changes");
    lines.push("");
    lines.push("Every `contracts.ts` change in this PR is additive, or the contract is unchanged.");
  }
  if (additive.length) {
    lines.push("");
    lines.push("<details><summary>Additive changes</summary>");
    lines.push("");
    for (const item of additive) lines.push(`- ${item}`);
    lines.push("");
    lines.push("</details>");
  }
  return lines.join("\n") + "\n";
}

function main() {
  const [beforePath, afterPath] = process.argv.slice(2);
  if (!afterPath) {
    console.error("usage: node detect.mjs <base-contracts.ts> <head-contracts.ts>");
    process.exit(1);
  }

  let beforeText = "";
  try {
    beforeText = readFileSync(beforePath, "utf8");
  } catch {
    beforeText = "";
  }
  const afterText = readFileSync(afterPath, "utf8");

  const { breaking, additive } = diff(parse(beforeText), parse(afterText));
  process.stdout.write(report(breaking, additive));
  process.exit(breaking.length ? 2 : 0);
}

if (import.meta.url === pathToFileURL(process.argv[1]).href) main();
