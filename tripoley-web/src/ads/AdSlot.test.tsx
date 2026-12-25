import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { StrictMode, type ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdProvider } from "./AdProvider";
import { AdSlot } from "./AdSlot";
import { AD_SLOT_HEIGHT } from "./useRoomForAd";
import type { AdService } from "./adService";
import type { FrequencyPolicy } from "./adPolicy";
import type { DisplayStatus } from "./types";

function serviceReporting(status: DisplayStatus | null, cleanup = vi.fn()) {
  const mountDisplay = vi.fn((_placement, _element, onStatus: (s: DisplayStatus) => void) => {
    if (status !== null) onStatus(status);
    return cleanup;
  });
  const service: AdService = { mountDisplay, prepareRewarded: () => Promise.resolve(null) };
  return { service, mountDisplay, cleanup };
}

const allowAll: FrequencyPolicy = { tryAcquire: () => true };

function onScreen(children: ReactNode) {
  return (
    <div className="app">
      <div className="screen">
        <div>content above</div>
        {children}
      </div>
    </div>
  );
}

function stubContentBottom(bottom: number) {
  vi.spyOn(HTMLElement.prototype, "getBoundingClientRect").mockReturnValue({ bottom } as DOMRect);
}

const originalMatchMedia = window.matchMedia;

describe("AdSlot", () => {
  afterEach(() => {
    window.matchMedia = originalMatchMedia;
    vi.restoreAllMocks();
  });

  it("shows the house ad when the ad is unavailable", () => {
    const { service } = serviceReporting("unavailable");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="landing" />)}
      </AdProvider>,
    );

    expect(screen.getByText("michigan rummy, hearts and poker in one neon night")).toBeInTheDocument();
  });

  it("shows no house ad when the ad filled", () => {
    const { service } = serviceReporting("filled");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="landing" />)}
      </AdProvider>,
    );

    expect(screen.queryByText("tripoley")).not.toBeInTheDocument();
  });

  it("shows neither while the ad is still loading", () => {
    const { service } = serviceReporting(null);

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="landing" />)}
      </AdProvider>,
    );

    expect(screen.queryByText("tripoley")).not.toBeInTheDocument();
  });

  it("falls back to the house ad without mounting an ad when the policy denies it", () => {
    const { service, mountDisplay } = serviceReporting("filled");

    render(
      <AdProvider ads={{ service, policy: { tryAcquire: () => false } }}>
        {onScreen(<AdSlot placement="landing" />)}
      </AdProvider>,
    );

    expect(mountDisplay).not.toHaveBeenCalled();
    expect(screen.getByText("tripoley")).toBeInTheDocument();
  });

  it("cleans up the mounted ad on unmount", () => {
    const { service, cleanup } = serviceReporting(null);

    const { unmount } = render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="landing" />)}
      </AdProvider>,
    );
    unmount();

    expect(cleanup).toHaveBeenCalledTimes(1);
  });

  it("asks the policy once even when StrictMode mounts the effect twice", () => {
    const { service, mountDisplay, cleanup } = serviceReporting(null);
    const tryAcquire = vi.fn(() => true);

    render(
      <StrictMode>
        <AdProvider ads={{ service, policy: { tryAcquire } }}>
          {onScreen(<AdSlot placement="landing" />)}
        </AdProvider>
      </StrictMode>,
    );

    expect(tryAcquire).toHaveBeenCalledTimes(1);
    expect(mountDisplay).toHaveBeenCalledTimes(2);
    expect(cleanup).toHaveBeenCalledTimes(1);
  });

  it("offers to copy the room code in the lobby house ad", async () => {
    const user = userEvent.setup();
    const writeText = vi.spyOn(navigator.clipboard, "writeText").mockResolvedValue();
    const { service } = serviceReporting("unavailable");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="lobby" roomCode="ABCD" />)}
      </AdProvider>,
    );
    await user.click(screen.getByRole("button", { name: "copy code ABCD" }));

    expect(writeText).toHaveBeenCalledWith("ABCD");
    expect(screen.getByRole("button", { name: "copied" })).toBeInTheDocument();
  });

  it("keeps the copy button usable when the clipboard rejects", async () => {
    const user = userEvent.setup();
    vi.spyOn(navigator.clipboard, "writeText").mockRejectedValue(new Error("denied"));
    const { service } = serviceReporting("unavailable");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        {onScreen(<AdSlot placement="lobby" roomCode="ABCD" />)}
      </AdProvider>,
    );
    await user.click(screen.getByRole("button", { name: "copy code ABCD" }));

    expect(screen.getByRole("button", { name: "copy code ABCD" })).toBeInTheDocument();
  });

  it("renders nothing when the slot would not fit below the content in the window", () => {
    stubContentBottom(window.innerHeight - AD_SLOT_HEIGHT + 1);
    const { service, mountDisplay } = serviceReporting("filled");

    const { container } = render(
      <AdProvider ads={{ service, policy: allowAll }}>{onScreen(<AdSlot placement="landing" />)}</AdProvider>,
    );

    expect(container.querySelector(".ad-slot")).toHaveAttribute("hidden");
    expect(mountDisplay).not.toHaveBeenCalled();
    expect(screen.queryByText("tripoley")).not.toBeInTheDocument();
  });

  it("renders when the slot fits exactly below the content", () => {
    stubContentBottom(window.innerHeight - AD_SLOT_HEIGHT);
    const { service } = serviceReporting("unavailable");

    const { container } = render(
      <AdProvider ads={{ service, policy: allowAll }}>{onScreen(<AdSlot placement="landing" />)}</AdProvider>,
    );

    expect(container.querySelector(".ad-slot")).not.toHaveAttribute("hidden");
    expect(screen.getByText("tripoley")).toBeInTheDocument();
  });

  it("reserves a fixed height so a taller ad cannot grow the page", () => {
    const { service } = serviceReporting("filled");

    const { container } = render(
      <AdProvider ads={{ service, policy: allowAll }}>{onScreen(<AdSlot placement="landing" />)}</AdProvider>,
    );

    expect(container.querySelector<HTMLElement>(".ad-slot")?.style.height).toBe(`${AD_SLOT_HEIGHT}px`);
  });

  it("shows the slot on a mobile screen even when it does not fit, since phones scroll", () => {
    stubContentBottom(window.innerHeight * 2);
    window.matchMedia = vi.fn().mockImplementation((query: string) => ({
      matches: true,
      media: query,
      addEventListener: () => {},
      removeEventListener: () => {},
    })) as unknown as typeof window.matchMedia;
    const { service } = serviceReporting("unavailable");

    const { container } = render(
      <AdProvider ads={{ service, policy: allowAll }}>{onScreen(<AdSlot placement="landing" />)}</AdProvider>,
    );

    expect(container.querySelector(".ad-slot")).not.toHaveAttribute("hidden");
  });
});
