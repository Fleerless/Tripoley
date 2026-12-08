import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { RoomMemberView, RoomView } from "../api/contracts";
import type { Game } from "../useGame";
import { Lobby } from "./Lobby";

function member(name: string, isReady: boolean, isConnected = true): RoomMemberView {
  return { playerId: name, name, isReady, isConnected };
}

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
    addBot: vi.fn(),
    removeBot: vi.fn(),
    setBotStrength: vi.fn(),
    leaveRoom: vi.fn(),
    ...overrides,
  };
}

const botMember: RoomMemberView = {
  playerId: "bot-1",
  name: "Bender",
  isReady: true,
  isConnected: true,
  isBot: true,
};

function room(members: RoomMemberView[], maxPlayers = 9, botAggression = 0.5): RoomView {
  return { code: "ABCD", state: "Lobby", members, maxPlayers, botAggression };
}

describe("Lobby", () => {
  it("lists the room code and each member's ready status", () => {
    render(<Lobby game={makeGame()} room={room([member("Jeff", true), member("Ann", false)])} />);

    expect(screen.getByText("ABCD")).toBeInTheDocument();
    expect(screen.getByText("Jeff")).toBeInTheDocument();
    expect(screen.getByText(/✓ ready/)).toBeInTheDocument();
    expect(screen.getByText(/waiting/)).toBeInTheDocument();
  });

  it("toggles ready state through the hub", async () => {
    const setReady = vi.fn();
    render(<Lobby game={makeGame({ setReady })} room={room([member("Jeff", false)])} />);

    await userEvent.click(screen.getByRole("button", { name: /^ready$/i }));
    await userEvent.click(screen.getByRole("button", { name: /unready/i }));

    expect(setReady).toHaveBeenNthCalledWith(1, true);
    expect(setReady).toHaveBeenNthCalledWith(2, false);
  });

  it("disables start until at least two players are all ready", () => {
    render(<Lobby game={makeGame()} room={room([member("Jeff", true)])} />);

    expect(screen.getByRole("button", { name: /start game/i })).toBeDisabled();
    expect(screen.getByText(/need at least two players/i)).toBeInTheDocument();
  });

  it("enables start and calls the hub when everyone is ready", async () => {
    const startGame = vi.fn();
    render(
      <Lobby
        game={makeGame({ startGame })}
        room={room([member("Jeff", true), member("Ann", true)])}
      />,
    );

    const start = screen.getByRole("button", { name: /start game/i });
    expect(start).toBeEnabled();
    await userEvent.click(start);

    expect(startGame).toHaveBeenCalledOnce();
  });

  it("leaves the room through the hub", async () => {
    const leaveRoom = vi.fn();
    render(<Lobby game={makeGame({ leaveRoom })} room={room([member("Jeff", false)])} />);

    await userEvent.click(screen.getByRole("button", { name: /leave room/i }));

    expect(leaveRoom).toHaveBeenCalledOnce();
  });

  it("adds a bot through the hub", async () => {
    const addBot = vi.fn();
    render(<Lobby game={makeGame({ addBot })} room={room([member("Jeff", true)])} />);

    await userEvent.click(screen.getByRole("button", { name: /add bot/i }));

    expect(addBot).toHaveBeenCalledOnce();
  });

  it("disables add bot when the room is at max players", () => {
    render(
      <Lobby game={makeGame()} room={room([member("Jeff", true), member("Ann", true)], 2)} />,
    );

    expect(screen.getByRole("button", { name: /add bot/i })).toBeDisabled();
  });

  it("shows a bot with a dismiss control and removes it through the hub", async () => {
    const removeBot = vi.fn();
    render(<Lobby game={makeGame({ removeBot })} room={room([member("Jeff", true), botMember])} />);

    expect(screen.getByText("Bender")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: /dismiss bender/i }));

    expect(removeBot).toHaveBeenCalledWith("bot-1");
  });

  it("hides the bot strength slider until a bot is present", () => {
    const { rerender } = render(
      <Lobby game={makeGame()} room={room([member("Jeff", true)])} />,
    );
    expect(screen.queryByLabelText(/bot strength/i)).not.toBeInTheDocument();

    rerender(<Lobby game={makeGame()} room={room([member("Jeff", true), botMember])} />);
    expect(screen.getByLabelText(/bot strength/i)).toBeInTheDocument();
  });

  it("sets shared bot strength through the hub", async () => {
    const setBotStrength = vi.fn();
    render(
      <Lobby
        game={makeGame({ setBotStrength })}
        room={room([member("Jeff", true), botMember], 9, 0.5)}
      />,
    );

    const slider = screen.getByLabelText(/bot strength/i);
    expect(slider).toHaveValue("0.5");

    fireEvent.change(slider, { target: { value: "0.8" } });
    expect(setBotStrength).toHaveBeenCalledWith(0.8);
  });

  it("shows an away member and keeps start disabled while they are gone", () => {
    render(
      <Lobby
        game={makeGame()}
        room={room([member("Jeff", true), member("Ann", true, false)])}
      />,
    );

    expect(screen.getByText("away")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /start game/i })).toBeDisabled();
  });
});
