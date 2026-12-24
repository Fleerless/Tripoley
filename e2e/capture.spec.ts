import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, type Page, test } from "@playwright/test";
import { SCREENS } from "./screens";

const OUT = resolve(dirname(fileURLToPath(import.meta.url)), "..", "docs", "screenshots");
const GUEST_NAME = "Ace";
const BOTS = 3;

async function shoot(page: Page, name: string) {
  await page.screenshot({ path: resolve(OUT, `${name}.jpg`), type: "jpeg", quality: 82 });
}

test("capture portfolio screenshots", async ({ page }) => {
  await page.goto("/");

  const enterAsGuest = page.getByRole("button", { name: /continue as guest/i });
  await enterAsGuest.waitFor();
  await shoot(page, SCREENS.welcome.name);

  await enterAsGuest.click();
  await page.getByRole("textbox").first().fill(GUEST_NAME);
  await page.getByRole("button", { name: /play as guest/i }).click();

  await page.getByRole("button", { name: /create room/i }).click();
  const members = page.locator("ul.member-list li.member");
  await expect(members).toHaveCount(1);

  const addBot = page.getByRole("button", { name: /add bot/i });
  for (let i = 0; i < BOTS; i++) {
    await addBot.click();
    await expect(members).toHaveCount(i + 2);
  }

  await page.getByRole("button", { name: /^ready$/i }).click();
  await expect(page.getByRole("button", { name: /start game/i })).toBeEnabled();
  await shoot(page, SCREENS.lobby.name);

  await page.getByRole("button", { name: /start game/i }).click();

  const ante = page.getByRole("button", { name: /^ante\s+\d+/i });
  const pokerPrompt = page.getByText(/pick five cards for poker/i);
  await expect(ante.or(pokerPrompt).first()).toBeVisible();
  if (await ante.isVisible()) {
    await ante.click();
  }

  await expect(pokerPrompt).toBeVisible();
  await expect(page.locator(".hearts-reveal")).toHaveCount(0);
  await shoot(page, SCREENS.table.name);
});
