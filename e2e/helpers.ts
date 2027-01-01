import { expect, type Page } from "@playwright/test";

export async function signInAsGuest(page: Page, name: string): Promise<void> {
  const enterAsGuest = page.getByRole("button", { name: /continue as guest/i });
  await enterAsGuest.waitFor();
  await enterAsGuest.click();
  await page.getByRole("textbox").first().fill(name);
  await page.getByRole("button", { name: /play as guest/i }).click();
}

async function tryClick(page: Page, click: () => Promise<void>): Promise<boolean> {
  try {
    await click();
    return true;
  } catch {
    return false;
  }
}

export async function handComplete(page: Page): Promise<boolean> {
  return page.locator(".michigan-recap").isVisible();
}

export async function performOneMove(page: Page): Promise<string | null> {
  const ante = page.getByRole("button", { name: /^ante\s+\d+/i });
  if (await ante.isVisible()) {
    return (await tryClick(page, () => ante.click())) ? "ante" : null;
  }

  const continueBtn = page
    .locator(".poker-showdown:not(.michigan-recap)")
    .getByRole("button", { name: /^continue$/i });
  if (await continueBtn.isVisible()) {
    return (await tryClick(page, () => continueBtn.click())) ? "poker-continue" : null;
  }

  const betting = page.locator(".poker-betting");
  if (await betting.isVisible()) {
    for (const [label, name] of [
      ["check", /^check$/i],
      ["call", /^call\b/i],
      ["fold", /^fold$/i],
    ] as const) {
      const button = betting.getByRole("button", { name });
      if (await button.isVisible()) {
        return (await tryClick(page, () => button.click())) ? `poker-${label}` : null;
      }
    }
    return null;
  }

  const selection = page.locator(".poker-selection");
  const confirm = selection.getByRole("button", { name: /^confirm$/i });
  if (await selection.isVisible() && (await confirm.count()) > 0) {
    return (await tryClick(page, () => selectFiveCards(page, selection, confirm)))
      ? "poker-select"
      : null;
  }

  const playable = page.locator(".seat-cards:not(.backs) .card-playable").first();
  if (await playable.isVisible()) {
    return (await tryClick(page, () => clickCard(playable))) ? "play-card" : null;
  }

  return null;
}

const CARD_HIT = { position: { x: 8, y: 35 }, timeout: 10_000 } as const;

function clickCard(card: ReturnType<Page["locator"]>): Promise<void> {
  return card.click(CARD_HIT);
}

async function selectFiveCards(
  page: Page,
  selection: ReturnType<Page["locator"]>,
  confirm: ReturnType<Page["locator"]>,
): Promise<void> {
  const cards = page.locator(".seat-cards:not(.backs) .card");
  const title = selection.locator(".poker-title");
  for (let i = 0; i < 5; i++) {
    await clickCard(cards.nth(i));
    await expect(title).toContainText(`(${i + 1}/5)`);
  }
  await confirm.click();
}
