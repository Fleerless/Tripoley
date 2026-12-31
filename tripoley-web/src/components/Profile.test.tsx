import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ProfileResponse } from "../api/contracts";

const api = vi.hoisted(() => ({ fetchProfile: vi.fn(), updateProfile: vi.fn() }));
vi.mock("../api/profile", () => api);

const session = vi.hoisted(() => ({ deleteAccount: vi.fn() }));
vi.mock("../api/session", async (importOriginal) => ({
  ...(await importOriginal<typeof import("../api/session")>()),
  deleteAccount: session.deleteAccount,
}));

import { Profile } from "./Profile";

const profile: ProfileResponse = {
  username: "jeff",
  email: "jeff@example.com",
  avatarKey: null,
  chipBalance: 250,
  gamesPlayed: 7,
  pokerHandsPlayed: 4,
  pokerHandsWon: 1,
  michiganRoundsWon: 2,
  achievements: [
    { type: "PokerPot25", unlocked: true, reward: 100 },
    { type: "PokerPot50", unlocked: false, reward: 150 },
  ],
  availableAvatars: ["neon-cat", "boombox"],
};

function renderProfile(onSessionChanged = vi.fn()) {
  render(<Profile onBack={vi.fn()} onSessionChanged={onSessionChanged} />);
  return onSessionChanged;
}

describe("Profile", () => {
  beforeEach(() => {
    api.fetchProfile.mockReset().mockResolvedValue(profile);
    api.updateProfile.mockReset().mockResolvedValue(undefined);
    session.deleteAccount.mockReset().mockResolvedValue(undefined);
  });

  it("shows the bank, stats and which achievements are unlocked", async () => {
    renderProfile();

    expect(await screen.findByText("250 chips")).toBeInTheDocument();
    expect(screen.getByText("7")).toBeInTheDocument();
    expect(screen.getByText("25%")).toBeInTheDocument();
    expect(screen.getByText(/achievements \(1\/2\)/i)).toBeInTheDocument();
    expect(screen.getByText("+100 chips")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /buy chips/i })).toBeEnabled();
    expect(screen.getByText(/jeff@example\.com/)).toBeInTheDocument();
  });

  it("opens the refill dialog and reloads the bank when it closes", async () => {
    renderProfile();
    await userEvent.click(await screen.findByRole("button", { name: /buy chips/i }));
    expect(screen.getByRole("dialog", { name: /refill chips/i })).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(api.fetchProfile).toHaveBeenCalledTimes(2);
  });

  it("shows a dash instead of a win rate before any poker hand", async () => {
    api.fetchProfile.mockResolvedValue({ ...profile, pokerHandsPlayed: 0, pokerHandsWon: 0 });
    renderProfile();

    await screen.findByText("250 chips");

    expect(screen.getByText("poker win rate").nextSibling).toHaveTextContent("-");
  });

  it("saves a changed username and avatar, then refreshes the session", async () => {
    const onSessionChanged = renderProfile();
    const save = await screen.findByRole("button", { name: /save changes/i });
    expect(save).toBeDisabled();

    const input = screen.getByLabelText(/username/i);
    await userEvent.clear(input);
    await userEvent.type(input, "Jeff_H");
    await userEvent.click(screen.getByRole("button", { name: /change avatar/i }));
    await userEvent.click(screen.getByRole("radio", { name: /boombox/i }));
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    await userEvent.click(save);

    expect(api.updateProfile).toHaveBeenCalledWith({ username: "Jeff_H", avatarKey: "boombox" });
    expect(api.fetchProfile).toHaveBeenCalledTimes(2);
    expect(onSessionChanged).toHaveBeenCalled();
  });

  it("closes the avatar dialog on Escape without changing the avatar", async () => {
    renderProfile();
    await userEvent.click(await screen.findByRole("button", { name: /change avatar/i }));
    expect(screen.getByRole("dialog")).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /save changes/i })).toBeDisabled();
  });

  it("shows the server error when the username is taken", async () => {
    api.updateProfile.mockRejectedValue(new Error("That username is taken."));
    const onSessionChanged = renderProfile();

    const input = await screen.findByLabelText(/username/i);
    await userEvent.type(input, "x");
    await userEvent.click(screen.getByRole("button", { name: /save changes/i }));

    expect(await screen.findByText("That username is taken.")).toBeInTheDocument();
    expect(onSessionChanged).not.toHaveBeenCalled();
  });

  it("shows a load error", async () => {
    api.fetchProfile.mockRejectedValue(new Error("Request failed (500)."));
    renderProfile();

    expect(await screen.findByText("Request failed (500).")).toBeInTheDocument();
  });

  it("deletes the account after confirmation and refreshes the session", async () => {
    const onSessionChanged = renderProfile();

    await userEvent.click(await screen.findByRole("button", { name: /delete my account/i }));
    await userEvent.click(screen.getByRole("button", { name: /delete forever/i }));

    expect(session.deleteAccount).toHaveBeenCalledOnce();
    await waitFor(() => expect(onSessionChanged).toHaveBeenCalled());
  });

  it("requires confirmation before deleting and can be cancelled", async () => {
    renderProfile();

    await userEvent.click(await screen.findByRole("button", { name: /delete my account/i }));
    await userEvent.click(screen.getByRole("button", { name: /cancel/i }));

    expect(session.deleteAccount).not.toHaveBeenCalled();
    expect(screen.getByRole("button", { name: /delete my account/i })).toBeInTheDocument();
  });

  it("surfaces a delete error and keeps the session", async () => {
    session.deleteAccount.mockRejectedValue(new Error("Leave your room before deleting your account."));
    const onSessionChanged = renderProfile();

    await userEvent.click(await screen.findByRole("button", { name: /delete my account/i }));
    await userEvent.click(screen.getByRole("button", { name: /delete forever/i }));

    expect(await screen.findByText(/leave your room/i)).toBeInTheDocument();
    expect(onSessionChanged).not.toHaveBeenCalled();
  });
});
