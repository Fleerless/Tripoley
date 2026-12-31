import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, type Page, test } from "@playwright/test";
import { SCREENS } from "./screens";

const OUT = resolve(dirname(fileURLToPath(import.meta.url)), "..", "docs", "screenshots");
const API = process.env.API_URL ?? "http://localhost:5106";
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

  const createRoom = page.getByRole("button", { name: /create room/i });
  await createRoom.waitFor();
  await shoot(page, SCREENS.createGame.name);

  await createRoom.click();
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

test("capture the how-to-play page", async ({ page }) => {
  await page.goto("/how-to-play.html", { waitUntil: "domcontentloaded" });
  await page.getByRole("heading", { name: /how to play tripoley/i }).first().waitFor();
  await shoot(page, SCREENS.howToPlay.name);
});

test("capture the privacy policy page", async ({ page }) => {
  await page.goto("/privacy-policy.html", { waitUntil: "domcontentloaded" });
  await page.getByRole("heading", { name: /privacy policy/i }).first().waitFor();
  await shoot(page, SCREENS.privacyPolicy.name);
});

test("capture the profile page", async ({ page, request }) => {
  const res = await request.post(`${API}/auth/dev-login`);
  expect(res.ok()).toBeTruthy();
  const { token } = await res.json();
  expect(token).toBeTruthy();

  await page.goto("/");
  await page.evaluate((t) => localStorage.setItem("tripoley.session.token", t), token);
  await page.reload();

  await page.getByRole("button", { name: /^profile$/i }).click();
  await expect(page.getByText(/games played/i)).toBeVisible();
  await shoot(page, SCREENS.profile.name);
});
