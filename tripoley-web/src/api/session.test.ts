import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { appleSignIn, appleCompleteUsername } from "./session";

const TOKEN_KEY = "tripoley.session.token";

function okJson(body: unknown): Response {
  return { ok: true, status: 200, json: async () => body } as unknown as Response;
}

let fetchMock: ReturnType<typeof vi.fn>;

beforeEach(() => {
  localStorage.clear();
  fetchMock = vi.fn();
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("appleSignIn", () => {
  it("stores the session token when Apple returns an existing account", async () => {
    fetchMock.mockResolvedValue(okJson({ needsUsername: false, token: "existing-token" }));

    const result = await appleSignIn("apple-id-token");

    expect(result).toEqual({ needsUsername: false, token: "existing-token" });
    expect(localStorage.getItem(TOKEN_KEY)).toBe("existing-token");
    expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining("/auth/apple"),
      expect.objectContaining({ method: "POST" }),
    );
  });

  it("does not store a token when Apple still needs a username", async () => {
    fetchMock.mockResolvedValue(okJson({ needsUsername: true, token: null }));

    const result = await appleSignIn("apple-id-token");

    expect(result.needsUsername).toBe(true);
    expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
  });
});

describe("appleCompleteUsername", () => {
  it("stores the session token minted after choosing a username", async () => {
    fetchMock.mockResolvedValue(okJson({ token: "fresh-token" }));

    await appleCompleteUsername("apple-id-token", "ada_apple");

    expect(localStorage.getItem(TOKEN_KEY)).toBe("fresh-token");
    expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining("/auth/apple/complete"),
      expect.objectContaining({ method: "POST" }),
    );
  });
});
