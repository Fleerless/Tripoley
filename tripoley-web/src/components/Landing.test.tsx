import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { OpenRoomView } from "../api/contracts";
import type { Identity } from "../api/session";
import type { Game } from "../useGame";
import { Landing } from "./Landing";

function makeGame(overrides: Partial<Game> = {}): Game {
  return {
    connected: true,
    room: null,
    gameState: null,
    hand: null,
    openRooms: [],
    error: null,
    createRoom: vi.fn(),
    joinRoom: vi.fn(),
    setReady: vi.fn(),
    startGame: vi.fn(),
    playCard: vi.fn(),
    leaveRoom: vi.fn(),
    ...overrides,
  } as Game;
}

const account: Identity = { displayName: "Jeff", isGuest: false };

function renderLanding(game: Game, onSignOut = vi.fn(), onOpenProfile = vi.fn(), identity: Identity = account) {
  render(<Landing game={game} identity={identity} onSignOut={onSignOut} onOpenProfile={onOpenProfile} />);
}

describe("Landing", () => {
  it("creates a room with the default stakes", async () => {
    const createRoom = vi.fn();
    renderLanding(makeGame({ createRoom }));

    await userEvent.click(screen.getByRole("button", { name: /create room/i }));

    expect(createRoom).toHaveBeenCalledWith(1, 10);
  });

  it("creates a room with the chosen stakes", async () => {
    const createRoom = vi.fn();
    renderLanding(makeGame({ createRoom }));

    fireEvent.change(screen.getByRole("slider", { name: /ante per pool/i }), {
      target: { value: "3" },
    });
    fireEvent.change(screen.getByRole("slider", { name: /max poker raise/i }), {
      target: { value: "20" },
    });
    await userEvent.click(screen.getByRole("button", { name: /create room/i }));

    expect(createRoom).toHaveBeenCalledWith(3, 20);
  });

  it("joins by code", async () => {
    const joinRoom = vi.fn();
    renderLanding(makeGame({ joinRoom }));

    await userEvent.type(screen.getByRole("textbox", { name: /room code/i }), "ABCD");
    await userEvent.click(screen.getByRole("button", { name: /^join$/i }));

    expect(joinRoom).toHaveBeenCalledWith("ABCD");
  });

  it("requires a code when joining by code", async () => {
    const joinRoom = vi.fn();
    renderLanding(makeGame({ joinRoom }));

    await userEvent.click(screen.getByRole("button", { name: /^join$/i }));

    expect(joinRoom).not.toHaveBeenCalled();
    expect(screen.getByText(/enter a room code/i)).toBeInTheDocument();
  });

  it("joins a listed open room, carrying the signed-in name", async () => {
    const joinRoom = vi.fn();
    const openRooms: OpenRoomView[] = [
      { code: "WXYZ", playerCount: 1, capacity: 9, antePerDeal: 18, maxRaise: 20 },
    ];
    renderLanding(makeGame({ joinRoom, openRooms }));

    await userEvent.click(screen.getByRole("button", { name: /WXYZ/ }));

    expect(joinRoom).toHaveBeenCalledWith("WXYZ");
  });

  it("shows each open room's stakes", () => {
    const openRooms: OpenRoomView[] = [
      { code: "WXYZ", playerCount: 1, capacity: 9, antePerDeal: 18, maxRaise: 20 },
    ];
    renderLanding(makeGame({ openRooms }));

    const card = screen.getByRole("button", { name: /WXYZ/ });
    expect(card).toHaveTextContent(/ante 18\/deal/i);
    expect(card).toHaveTextContent(/max raise 20/i);
  });

  it("shows who is signed in and can sign out", async () => {
    const onSignOut = vi.fn();
    renderLanding(makeGame(), onSignOut);

    expect(screen.getByText("Jeff")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /sign out/i }));

    expect(onSignOut).toHaveBeenCalledOnce();
  });

  it("links to the how-to-play page", () => {
    renderLanding(makeGame());

    expect(screen.getByRole("link", { name: /how to play/i })).toHaveAttribute(
      "href",
      "/how-to-play.html",
    );
  });

  it("links to the privacy policy page", () => {
    renderLanding(makeGame());

    expect(screen.getByRole("link", { name: /^privacy$/i })).toHaveAttribute(
      "href",
      "/privacy-policy.html",
    );
  });

  it("shows a placeholder when no rooms are open and surfaces connection errors", () => {
    renderLanding(makeGame({ connected: false, error: "no server" }));

    expect(screen.getByText(/no open rooms/i)).toBeInTheDocument();
    expect(screen.getByText("no server")).toBeInTheDocument();
    expect(screen.getByText(/connecting/i)).toBeInTheDocument();
  });

  it("opens the profile for a signed-in account", async () => {
    const onOpenProfile = vi.fn();
    renderLanding(makeGame(), vi.fn(), onOpenProfile);

    await userEvent.click(screen.getByRole("button", { name: /profile/i }));

    expect(onOpenProfile).toHaveBeenCalled();
  });

  it("offers guests a Google sign-in hint instead of a profile link", () => {
    renderLanding(makeGame(), vi.fn(), vi.fn(), { displayName: "Greg", isGuest: true });

    expect(screen.queryByRole("button", { name: /profile/i })).toBeNull();
    expect(screen.getByText(/sign in with google/i)).toBeInTheDocument();
  });
});
