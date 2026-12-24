import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import Anthropic from "@anthropic-ai/sdk";

const REPO_ROOT = resolve(import.meta.dirname, "..", "..");
const README_PATH = resolve(REPO_ROOT, "README.md");
const CHANGELOG_PATH = resolve(REPO_ROOT, "CHANGELOG.md");
const MODEL = process.env.README_BOT_MODEL ?? "claude-sonnet-4-6";

const apiKey = process.env.ANTHROPIC_API_KEY;
if (!apiKey) {
  console.log("ANTHROPIC_API_KEY not set; skipping README text draft (screenshots-only).");
  process.exit(0);
}

function newestSection(changelog) {
  const start = changelog.indexOf("## [");
  if (start === -1) return "";
  const next = changelog.indexOf("## [", start + 4);
  return (next === -1 ? changelog.slice(start) : changelog.slice(start, next)).trim();
}

const readme = readFileSync(README_PATH, "utf8");
const changelog = readFileSync(CHANGELOG_PATH, "utf8").trim();
if (!changelog) {
  console.log("No changelog found; leaving README unchanged.");
  process.exit(0);
}
const newest = newestSection(changelog);

const system = [
  "You maintain README.md for Tripoley, a portfolio-grade full-stack multiplayer card game.",
  "You are given the current README, the FULL changelog, and the newest release's entries.",
  "Return the COMPLETE updated README markdown and nothing else: no surrounding code fences, no preamble, no commentary.",
  "Change ONLY these areas, and keep them accurate to the WHOLE changelog, not just the newest release. Backfill anything shipped in ANY past release that the README is currently missing (for example new pages, game phases, bots, or purchases):",
  "- the 'What this project demonstrates' feature list,",
  "- the 'Game rules' phase summary,",
  "- the 'Roadmap' checkboxes (check items that have shipped; never invent new ones).",
  "Preserve everything else byte-for-byte: the title, badges, the live-demo link, the Screenshots section and its image paths, the Architecture section INCLUDING the docs/architecture.png image reference and its source note, the tech stack, the testing section, and the running instructions.",
  "House style, strict: never use em dashes. Use commas, colons, parentheses, or separate sentences. Keep hyphens minimal.",
  "Never add code comments and never alter code blocks. Only describe features that appear in the changelog.",
  "If nothing needs to change, return the current README exactly as given.",
].join("\n");

const user = [
  "## Current README.md",
  "",
  readme,
  "",
  "## Full changelog (reconcile the feature list, rules summary, and roadmap against ALL of this)",
  "",
  changelog,
  "",
  "## Newest release (what this release added)",
  "",
  newest,
].join("\n");

const client = new Anthropic({ apiKey });
const response = await client.messages.create({
  model: MODEL,
  max_tokens: 8000,
  system,
  messages: [{ role: "user", content: user }],
});

let draft = response.content
  .filter((block) => block.type === "text")
  .map((block) => block.text)
  .join("")
  .trim();

draft = draft.replace(/^```(?:markdown)?\n/, "").replace(/\n```$/, "").trim();

if (draft.length < readme.length * 0.5) {
  console.error("Draft looks truncated; leaving README unchanged.");
  process.exit(1);
}

if (draft.includes("—")) {
  console.error("Draft contains an em dash (house style forbids it); leaving README unchanged.");
  process.exit(1);
}

writeFileSync(README_PATH, `${draft}\n`, "utf8");
console.log(`README draft written using ${MODEL}.`);
