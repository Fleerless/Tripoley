import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import Anthropic from "@anthropic-ai/sdk";

const REPO_ROOT = resolve(import.meta.dirname, "..", "..");
const README_PATH = resolve(REPO_ROOT, "README.md");
const CHANGELOG_PATH = resolve(REPO_ROOT, "CHANGELOG.md");
const MODEL = process.env.README_BOT_MODEL ?? "claude-sonnet-4-6";

if (!process.env.ANTHROPIC_API_KEY && !process.env.ANTHROPIC_AUTH_TOKEN) {
  console.log(
    "No Anthropic credentials (ANTHROPIC_API_KEY or ANTHROPIC_AUTH_TOKEN); skipping README text draft (screenshots-only).",
  );
  process.exit(0);
}

function latestChangelogSection(changelog) {
  const start = changelog.indexOf("## [");
  if (start === -1) return "";
  const next = changelog.indexOf("## [", start + 4);
  return (next === -1 ? changelog.slice(start) : changelog.slice(start, next)).trim();
}

const readme = readFileSync(README_PATH, "utf8");
const changelogSection = latestChangelogSection(readFileSync(CHANGELOG_PATH, "utf8"));
if (!changelogSection) {
  console.log("No changelog section found; leaving README unchanged.");
  process.exit(0);
}

const system = [
  "You maintain README.md for Tripoley, a portfolio-grade full-stack multiplayer card game.",
  "You are given the current README and the changelog entries for a new release.",
  "Return the COMPLETE updated README markdown and nothing else: no surrounding code fences, no preamble, no commentary.",
  "Change ONLY what the release warrants, and only within these areas:",
  "- the 'What this project demonstrates' feature list,",
  "- the 'Game rules' phase summary,",
  "- the 'Roadmap' checkboxes (check items the release shipped; never invent new ones).",
  "Preserve everything else byte-for-byte: the title, badges, the live-demo link, the Screenshots section and its image paths, architecture, tech stack, testing, and the running instructions.",
  "House style, strict: never use em dashes. Use commas, colons, parentheses, or separate sentences. Keep hyphens minimal.",
  "Never add code comments and never alter code blocks. Do not claim features that are not in the changelog.",
  "If the release warrants no README change, return the current README exactly as given.",
].join("\n");

const user = [
  "## Current README.md",
  "",
  readme,
  "",
  "## Changelog for the new release",
  "",
  changelogSection,
].join("\n");

const client = new Anthropic();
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
