import { describe, expect, it, vi } from "vitest";
import { unavailableAdService } from "./unavailableAdService";

describe("unavailableAdService", () => {
  it("reports a display as unavailable and returns a callable cleanup", () => {
    const onStatus = vi.fn();

    const cleanup = unavailableAdService.mountDisplay("lobby", document.createElement("div"), onStatus);

    expect(onStatus).toHaveBeenCalledWith("unavailable");
    expect(() => cleanup()).not.toThrow();
  });

  it("offers no rewarded ad", async () => {
    await expect(unavailableAdService.prepareRewarded("refill")).resolves.toBeNull();
  });
});
