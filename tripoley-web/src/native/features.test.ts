import { afterEach, describe, expect, it } from "vitest";
import { activePlatform, features } from "./features";

afterEach(() => {
  localStorage.clear();
});

describe("platform features", () => {
  it("defaults to web with everything on when there is no native runtime or override", () => {
    expect(activePlatform()).toBe("web");
    expect(features()).toEqual({ socialAuth: true, buyChips: true, ads: true });
  });

  it("honors a stored native override and turns off the web-only features", () => {
    localStorage.setItem("tripoley.platform", "native");
    expect(activePlatform()).toBe("native");
    expect(features()).toEqual({ socialAuth: false, buyChips: false, ads: false });
  });
});
