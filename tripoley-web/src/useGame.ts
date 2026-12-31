import { useCallback, useEffect, useRef, useState } from "react";
import * as signalR from "@microsoft/signalr";
import { createConnection, nextReconnectDelayMs } from "./api/gameConnection";
import {
  HubMethods,
  ServerEvents,
  type CardDto,
  type GameStateView,
  type OpenRoomView,
  type PokerActionType,
  type RoomView,
  type SelfView,
} from "./api/contracts";

export interface Game {
  connected: boolean;
  room: RoomView | null;
  gameState: GameStateView | null;
  hand: SelfView | null;
  openRooms: OpenRoomView[];
  error: string | null;
  createRoom: (anteAmount: number, maxRaise: number) => Promise<RoomView | undefined>;
  joinRoom: (code: string) => Promise<RoomView | undefined>;
  setReady: (isReady: boolean) => Promise<void>;
  startGame: () => Promise<void>;
  playCard: (card: CardDto) => Promise<void>;
  selectPokerCards: (cards: CardDto[]) => Promise<void>;
  pokerAction: (type: PokerActionType, amount: number) => Promise<void>;
  confirmPokerResult: () => Promise<void>;
  ante: () => Promise<void>;
  addBot: () => Promise<void>;
  removeBot: (botPlayerId: string) => Promise<void>;
  setBotStrength: (aggression: number) => Promise<void>;
  leaveRoom: () => Promise<void>;
}

export function useGame(): Game {
  const connRef = useRef<signalR.HubConnection | null>(null);
  const lastSequenceRef = useRef(0);
  const [connected, setConnected] = useState(false);
  const [room, setRoom] = useState<RoomView | null>(null);
  const [gameState, setGameState] = useState<GameStateView | null>(null);
  const [hand, setHand] = useState<SelfView | null>(null);
  const [openRooms, setOpenRooms] = useState<OpenRoomView[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const conn = createConnection();
    connRef.current = conn;
    let disposed = false;
    let attempt = 0;
    let retryTimer: ReturnType<typeof setTimeout> | undefined;

    conn.on(ServerEvents.LobbyUpdated, (r: RoomView) => setRoom(r));
    conn.on(ServerEvents.GameStateUpdated, (s: GameStateView) => {
      if (s.sequence <= lastSequenceRef.current) return;
      lastSequenceRef.current = s.sequence;
      setGameState(s);
    });
    conn.on(ServerEvents.HandUpdated, (h: SelfView) => setHand(h));
    conn.on(ServerEvents.OpenRoomsUpdated, (rooms: OpenRoomView[]) => {
      setOpenRooms(rooms);
      lastSequenceRef.current = 0;
      setRoom(null);
      setGameState(null);
      setHand(null);
    });

    conn.onreconnecting(() => setConnected(false));
    conn.onreconnected(() => {
      setConnected(true);
      setError(null);
    });

    async function start() {
      try {
        await conn.start();
        if (disposed) return;
        attempt = 0;
        setConnected(true);
        setError(null);
      } catch (e) {
        if (disposed) return;
        setError(e instanceof Error ? e.message : String(e));
        scheduleStart();
      }
    }

    function scheduleStart() {
      if (disposed) return;
      retryTimer = setTimeout(() => void start(), nextReconnectDelayMs(attempt++));
    }

    conn.onclose(() => {
      setConnected(false);
      scheduleStart();
    });

    void start();

    return () => {
      disposed = true;
      clearTimeout(retryTimer);
      setConnected(false);
      connRef.current = null;
      void conn.stop();
    };
  }, []);

  const call = useCallback(
    async <T>(action: (c: signalR.HubConnection) => Promise<T>): Promise<T | undefined> => {
      const conn = connRef.current;
      if (!conn) return undefined;
      try {
        setError(null);
        return await action(conn);
      } catch (e) {
        setError(e instanceof Error ? e.message : String(e));
        return undefined;
      }
    },
    [],
  );

  const createRoom = useCallback(
    (anteAmount: number, maxRaise: number) =>
      call(async (c) => {
        const r = await c.invoke<RoomView>(HubMethods.CreateRoom, anteAmount, maxRaise);
        lastSequenceRef.current = 0;
        setRoom(r);
        return r;
      }),
    [call],
  );

  const joinRoom = useCallback(
    (code: string) =>
      call(async (c) => {
        const r = await c.invoke<RoomView>(HubMethods.JoinRoom, code);
        lastSequenceRef.current = 0;
        setRoom(r);
        return r;
      }),
    [call],
  );

  const setReady = useCallback(
    async (isReady: boolean) => {
      await call((c) => c.invoke(HubMethods.SetReady, isReady));
    },
    [call],
  );

  const startGame = useCallback(async () => {
    await call((c) => c.invoke(HubMethods.StartGame));
  }, [call]);

  const playCard = useCallback(
    async (card: CardDto) => {
      await call((c) => c.invoke(HubMethods.PlayCard, card));
    },
    [call],
  );

  const selectPokerCards = useCallback(
    async (cards: CardDto[]) => {
      await call((c) => c.invoke(HubMethods.SelectPokerCards, cards));
    },
    [call],
  );

  const pokerAction = useCallback(
    async (type: PokerActionType, amount: number) => {
      await call((c) => c.invoke(HubMethods.PokerAction, type, amount));
    },
    [call],
  );

  const confirmPokerResult = useCallback(async () => {
    await call((c) => c.invoke(HubMethods.ConfirmPokerResult));
  }, [call]);

  const ante = useCallback(async () => {
    await call((c) => c.invoke(HubMethods.Ante));
  }, [call]);

  const addBot = useCallback(async () => {
    await call((c) => c.invoke(HubMethods.AddBot));
  }, [call]);

  const removeBot = useCallback(
    async (botPlayerId: string) => {
      await call((c) => c.invoke(HubMethods.RemoveBot, botPlayerId));
    },
    [call],
  );

  const setBotStrength = useCallback(
    async (aggression: number) => {
      await call((c) => c.invoke(HubMethods.SetBotStrength, aggression));
    },
    [call],
  );

  const leaveRoom = useCallback(async () => {
    await call((c) => c.invoke(HubMethods.LeaveRoom));
  }, [call]);

  return { connected, room, gameState, hand, openRooms, error, createRoom, joinRoom, setReady, startGame, playCard, selectPokerCards, pokerAction, confirmPokerResult, ante, addBot, removeBot, setBotStrength, leaveRoom };
}
