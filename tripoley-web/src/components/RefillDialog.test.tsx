import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

const mocks = vi.hoisted(() => ({
  createCheckout: vi.fn(),
  identityFromToken: vi.fn(),
  activePlatform: vi.fn(() => "web" as "web" | "native"),
  purchaseChips: vi.fn(),
  onComplete: undefined as (() => void) | undefined,
}));

vi.mock("../api/billing", () => ({ createCheckout: mocks.createCheckout }));
vi.mock("../api/session", () => ({ identityFromToken: mocks.identityFromToken }));
vi.mock("../native/features", () => ({ activePlatform: mocks.activePlatform }));
vi.mock("../native/nativeIap", () => ({ purchaseChips: mocks.purchaseChips }));
vi.mock("@stripe/stripe-js", () => ({ loadStripe: vi.fn(() => Promise.resolve({})) }));
vi.mock("@stripe/react-stripe-js", () => ({
  EmbeddedCheckoutProvider: ({
    children,
    options,
  }: {
    children: React.ReactNode;
    options: { clientSecret: string; onComplete: () => void };
  }) => {
    mocks.onComplete = options.onComplete;
    return <div data-testid="checkout-provider" data-secret={options.clientSecret}>{children}</div>;
  },
  EmbeddedCheckout: () => <div>card form</div>,
}));

vi.stubEnv("VITE_STRIPE_PUBLISHABLE_KEY", "pk_test_123");

const { RefillDialog } = await import("./RefillDialog");

describe("RefillDialog", () => {
  beforeEach(() => {
    mocks.createCheckout.mockReset().mockResolvedValue({ clientSecret: "cs_test_1" });
    mocks.identityFromToken.mockReset().mockReturnValue({ displayName: "jeff", isGuest: false });
    mocks.activePlatform.mockReset().mockReturnValue("web");
    mocks.purchaseChips.mockReset();
  });

  it("offers both packs, then shows the embedded checkout for the chosen one", async () => {
    render(<RefillDialog onClose={vi.fn()} />);

    expect(screen.getByRole("button", { name: /100 chips/ })).toBeInTheDocument();
    expect(screen.getByText("best value")).toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: /1,000 chips/ }));

    expect(mocks.createCheckout).toHaveBeenCalledWith("chips_1000");
    expect(await screen.findByText("card form")).toBeInTheDocument();
    expect(screen.getByTestId("checkout-provider")).toHaveAttribute("data-secret", "cs_test_1");
  });

  it("confirms the payment and tells a player who left that the chips go to the bank", async () => {
    const onClose = vi.fn();
    render(<RefillDialog onClose={onClose} />);
    await userEvent.click(screen.getByRole("button", { name: /100 chips/ }));
    await screen.findByText("card form");

    act(() => mocks.onComplete!());

    expect(await screen.findByText(/Payment received/)).toHaveTextContent(/go to your bank/);
    await userEvent.click(screen.getByRole("button", { name: "done" }));
    expect(onClose).toHaveBeenCalledOnce();
  });

  it("shows the server error and stays on the pack list when checkout cannot start", async () => {
    mocks.createCheckout.mockRejectedValue(new Error("Payments are not configured."));
    render(<RefillDialog onClose={vi.fn()} />);

    await userEvent.click(screen.getByRole("button", { name: /100 chips/ }));

    expect(await screen.findByText("Payments are not configured.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /1,000 chips/ })).toBeEnabled();
  });

  it("asks guests to sign in instead of selling them chips", () => {
    mocks.identityFromToken.mockReturnValue({ displayName: "guest", isGuest: true });
    render(<RefillDialog onClose={vi.fn()} />);

    expect(screen.getByText(/Sign in to buy chips/)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /chips/ })).not.toBeInTheDocument();
  });

  it("buys through the native store and confirms when the server credits the chips", async () => {
    mocks.activePlatform.mockReturnValue("native");
    mocks.purchaseChips.mockResolvedValue({ status: "credited", chips: 1000 });
    render(<RefillDialog onClose={vi.fn()} />);

    await userEvent.click(screen.getByRole("button", { name: /1,000 chips/ }));

    expect(mocks.purchaseChips).toHaveBeenCalledWith("chips_1000");
    expect(mocks.createCheckout).not.toHaveBeenCalled();
    expect(await screen.findByText(/Payment received/)).toBeInTheDocument();
  });

  it("shows a native store error and keeps the pack list", async () => {
    mocks.activePlatform.mockReturnValue("native");
    mocks.purchaseChips.mockResolvedValue({ status: "error", message: "The App Store is unavailable." });
    render(<RefillDialog onClose={vi.fn()} />);

    await userEvent.click(screen.getByRole("button", { name: /100 chips/ }));

    expect(await screen.findByText("The App Store is unavailable.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /1,000 chips/ })).toBeEnabled();
  });

  it("returns to the pack list without error when a native purchase is cancelled", async () => {
    mocks.activePlatform.mockReturnValue("native");
    mocks.purchaseChips.mockResolvedValue({ status: "cancelled" });
    render(<RefillDialog onClose={vi.fn()} />);

    await userEvent.click(screen.getByRole("button", { name: /100 chips/ }));

    expect(mocks.purchaseChips).toHaveBeenCalledWith("chips_100");
    expect(screen.queryByText(/Payment received/)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /100 chips/ })).toBeEnabled();
  });

  it("closes on Escape", async () => {
    const onClose = vi.fn();
    render(<RefillDialog onClose={onClose} />);

    await userEvent.keyboard("{Escape}");

    expect(onClose).toHaveBeenCalledOnce();
  });
});
