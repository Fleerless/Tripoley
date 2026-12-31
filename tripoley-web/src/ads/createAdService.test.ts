import { describe, expect, it } from "vitest";
import { createAdService } from "./createAdService";
import { unavailableAdService } from "./unavailableAdService";

describe("createAdService", () => {
  it("returns the unavailable adapter when ads are not configured", () => {
    expect(createAdService(null)).toBe(unavailableAdService);
  });

  it("does not touch the network or the document until an ad is requested", () => {
    createAdService({ client: "ca-pub-1", slots: {}, testMode: false });

    expect(document.head.querySelector("script")).toBeNull();
  });
});
