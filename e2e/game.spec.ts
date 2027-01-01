import { expect, type Page, test } from "@playwright/test";
import { handComplete, performOneMove, signInAsGuest } from "./helpers";

const NAMES = ["Ace", "Blitz", "Vega"];
const DRIVE_BUDGET_MS = 160_000;

test("three guests play a full hand together", async ({ browser }) => {
  test.setTimeout(180_000);

  const pages: Page[] = [];
  for (const name of NAMES) {
    const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
    const page = await context.newPage();
    await page.goto("/");
    await signInAsGuest(page, name);
    pages.push(page);
  }

  const [host, ...guests] = pages;

  await host.getByRole("button", { name: /create room/i }).click();
  const code = (await host.locator(".room-code").first().innerText()).trim();
  expect(code).not.toBe("");

  for (const guest of guests) {
    await guest.getByRole("textbox", { name: /room code/i }).fill(code);
    await guest.getByRole("button", { name: /^join$/i }).click();
  }

  for (const page of pages) {
    await expect(page.locator("ul.member-list li.member")).toHaveCount(NAMES.length);
    await expect(page.locator(".room-code").first()).toHaveText(code);
  }

  for (const page of pages) {
    await page.getByRole("button", { name: /^ready$/i }).click();
  }

  const start = host.getByRole("button", { name: /start game/i });
  await expect(start).toBeEnabled();
  await start.click();

  const reachedPoker = new Set<number>();
  let completed = false;
  const deadline = Date.now() + DRIVE_BUDGET_MS;

  while (!completed && Date.now() < deadline) {
    for (let i = 0; i < pages.length; i++) {
      if (await handComplete(pages[i])) {
        completed = true;
        break;
      }
      if (await pages[i].locator(".poker-betting, .poker-selection").first().isVisible()) {
        reachedPoker.add(i);
      }
      await performOneMove(pages[i]);
    }
    await pages[0].waitForTimeout(150);
  }

  expect(completed, "a full hand should complete within the drive budget").toBe(true);
  expect(reachedPoker.size, "all three clients should reach the poker phase").toBe(NAMES.length);

  for (const page of pages) {
    await expect(page.locator(".status-err, .conn-error")).toHaveCount(0);
  }
});
