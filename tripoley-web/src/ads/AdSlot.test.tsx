import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { StrictMode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdProvider } from "./AdProvider";
import { AdSlot } from "./AdSlot";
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

describe("AdSlot", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("shows the house ad when the ad is unavailable", () => {
    const { service } = serviceReporting("unavailable");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        <AdSlot placement="landing" />
      </AdProvider>,
    );

    expect(screen.getByText("michigan rummy, hearts and poker in one neon night")).toBeInTheDocument();
  });

  it("shows no house ad when the ad filled", () => {
    const { service } = serviceReporting("filled");

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        <AdSlot placement="landing" />
      </AdProvider>,
    );

    expect(screen.queryByText("tripoley")).not.toBeInTheDocument();
  });

  it("shows neither while the ad is still loading", () => {
    const { service } = serviceReporting(null);

    render(
      <AdProvider ads={{ service, policy: allowAll }}>
        <AdSlot placement="landing" />
      </AdProvider>,
    );

    expect(screen.queryByText("tripoley")).not.toBeInTheDocument();
  });

  it("falls back to the house ad without mounting an ad when the policy denies it", () => {
    const { service, mountDisplay } = serviceReporting("filled");

    render(
      <AdProvider ads={{ service, policy: { tryAcquire: () => false } }}>
        <AdSlot placement="landing" />
      </AdProvider>,
    );

    expect(mountDisplay).not.toHaveBeenCalled();
    expect(screen.getByText("tripoley")).toBeInTheDocument();
  });

  it("cleans up the mounted ad on unmount", () => {
    const { service, cleanup } = serviceReporting(null);

    const { unmount } = render(
      <AdProvider ads={{ service, policy: allowAll }}>
        <AdSlot placement="landing" />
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
          <AdSlot placement="landing" />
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
        <AdSlot placement="lobby" roomCode="ABCD" />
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
        <AdSlot placement="lobby" roomCode="ABCD" />
      </AdProvider>,
    );
    await user.click(screen.getByRole("button", { name: "copy code ABCD" }));

    expect(screen.getByRole("button", { name: "copy code ABCD" })).toBeInTheDocument();
  });
});
