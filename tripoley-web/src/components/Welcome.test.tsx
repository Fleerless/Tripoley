import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const googleMock = {
  configured: false,
  credentialCb: null as ((idToken: string) => void) | null,
};

vi.mock("../api/google", () => ({
  googleConfigured: () => googleMock.configured,
  googleDisplayName: () => "Ada Google",
  renderGoogleButton: (_el: HTMLElement, cb: (idToken: string) => void) => {
    googleMock.credentialCb = cb;
    return Promise.resolve();
  },
}));
vi.mock("../api/session", () => ({
  signInAsGuest: vi.fn().mockResolvedValue(undefined),
  googleSignIn: vi.fn(),
  googleCompleteUsername: vi.fn().mockResolvedValue(undefined),
}));

import { googleSignIn, googleCompleteUsername, signInAsGuest } from "../api/session";
import { Welcome } from "./Welcome";

beforeEach(() => {
  googleMock.configured = false;
  googleMock.credentialCb = null;
});
afterEach(() => vi.clearAllMocks());

describe("Welcome", () => {
  it("offers guest play and notes when Google is not configured", () => {
    render(<Welcome onSignedIn={vi.fn()} />);

    expect(screen.getByRole("button", { name: /continue as guest/i })).toBeInTheDocument();
    expect(screen.getByText(/not configured/i)).toBeInTheDocument();
  });

  it("links to the public how-to-play page without requiring sign-in", () => {
    render(<Welcome onSignedIn={vi.fn()} />);

    expect(screen.getByRole("link", { name: /how to play/i })).toHaveAttribute(
      "href",
      "/how-to-play.html",
    );
  });

  it("signs in as a guest with the entered name", async () => {
    const onSignedIn = vi.fn();
    render(<Welcome onSignedIn={onSignedIn} />);

    await userEvent.click(screen.getByRole("button", { name: /continue as guest/i }));
    await userEvent.type(screen.getByRole("textbox", { name: /your name/i }), "Greg");
    await userEvent.click(screen.getByRole("button", { name: /play as guest/i }));

    expect(signInAsGuest).toHaveBeenCalledWith("Greg");
    expect(onSignedIn).toHaveBeenCalledOnce();
  });

  it("requires a name before playing as a guest", async () => {
    render(<Welcome onSignedIn={vi.fn()} />);

    await userEvent.click(screen.getByRole("button", { name: /continue as guest/i }));
    await userEvent.click(screen.getByRole("button", { name: /play as guest/i }));

    expect(signInAsGuest).not.toHaveBeenCalled();
    expect(screen.getByText(/enter a name first/i)).toBeInTheDocument();
  });

  it("signs straight in when Google returns an existing account", async () => {
    googleMock.configured = true;
    vi.mocked(googleSignIn).mockResolvedValue({ needsUsername: false, token: "t" });
    const onSignedIn = vi.fn();
    render(<Welcome onSignedIn={onSignedIn} />);

    await waitFor(() => expect(googleMock.credentialCb).not.toBeNull());
    googleMock.credentialCb!("id-token");

    await waitFor(() => expect(onSignedIn).toHaveBeenCalledOnce());
    expect(googleCompleteUsername).not.toHaveBeenCalled();
  });

  it("prompts for a username (prefilled) when Google needs one, then completes", async () => {
    googleMock.configured = true;
    vi.mocked(googleSignIn).mockResolvedValue({ needsUsername: true, token: null });
    const onSignedIn = vi.fn();
    render(<Welcome onSignedIn={onSignedIn} />);

    await waitFor(() => expect(googleMock.credentialCb).not.toBeNull());
    googleMock.credentialCb!("id-token");

    const field = await screen.findByRole("textbox", { name: /username/i });
    expect(field).toHaveValue("Ada Google");

    await userEvent.click(screen.getByRole("button", { name: /continue/i }));

    expect(googleCompleteUsername).toHaveBeenCalledWith("id-token", "Ada Google");
    await waitFor(() => expect(onSignedIn).toHaveBeenCalledOnce());
  });
});
