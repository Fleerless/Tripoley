import { useEffect, useState } from "react";
import { EmbeddedCheckout, EmbeddedCheckoutProvider } from "@stripe/react-stripe-js";
import { loadStripe, type Stripe } from "@stripe/stripe-js";
import { createCheckout } from "../api/billing";
import { identityFromToken } from "../api/session";
import { activePlatform } from "../native/features";

interface Pack {
  sku: string;
  chips: number;
  price: string;
  badge?: string;
}

const PACKS: Pack[] = [
  { sku: "chips_100", chips: 100, price: "$0.99" },
  { sku: "chips_1000", chips: 1000, price: "$4.99", badge: "best value" },
];

const publishableKey = import.meta.env.VITE_STRIPE_PUBLISHABLE_KEY as string | undefined;

let stripePromise: Promise<Stripe | null> | null = null;
function getStripe(): Promise<Stripe | null> {
  stripePromise ??= loadStripe(publishableKey!);
  return stripePromise;
}

type Step = "pick" | "pay" | "paid";

export function RefillDialog({ onClose }: { onClose: () => void }) {
  const isGuest = identityFromToken()?.isGuest ?? true;
  const native = activePlatform() === "native";
  const [step, setStep] = useState<Step>("pick");
  const [clientSecret, setClientSecret] = useState<string | null>(null);
  const [pendingSku, setPendingSku] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  const chooseWeb = async (pack: Pack) => {
    setPendingSku(pack.sku);
    setError(null);
    try {
      const response = await createCheckout(pack.sku);
      setClientSecret(response.clientSecret);
      setStep("pay");
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setPendingSku(null);
    }
  };

  const chooseNative = async (pack: Pack) => {
    setPendingSku(pack.sku);
    setError(null);
    try {
      const { purchaseChips } = await import("../native/nativeIap");
      const outcome = await purchaseChips(pack.sku);
      if (outcome.status === "credited") setStep("paid");
      else if (outcome.status === "error") setError(outcome.message);
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setPendingSku(null);
    }
  };

  const canPick = native ? !isGuest : !isGuest && !!publishableKey;

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="modal refill-modal panel"
        role="dialog"
        aria-modal="true"
        aria-label="refill chips"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="whoami">
          <h3>refill chips</h3>
          <button className="link-btn" onClick={onClose}>
            close
          </button>
        </div>

        {isGuest && (
          <p className="muted">Sign in to buy chips. Guests can't hold a chip bank.</p>
        )}

        {!isGuest && !native && !publishableKey && (
          <p className="field-error">Payments are not available right now.</p>
        )}

        {canPick && step === "pick" && (
          <>
            <div className="refill-packs">
              {PACKS.map((pack) => (
                <button
                  key={pack.sku}
                  type="button"
                  className="refill-pack"
                  disabled={pendingSku !== null}
                  onClick={() => void (native ? chooseNative(pack) : chooseWeb(pack))}
                >
                  {pack.badge && <span className="refill-badge">{pack.badge}</span>}
                  <strong>{pack.chips.toLocaleString("en-US")} chips</strong>
                  <span>{pack.price}</span>
                </button>
              ))}
            </div>
            {error && <span className="field-error">{error}</span>}
          </>
        )}

        {!native && canPick && step === "pay" && clientSecret && (
          <EmbeddedCheckoutProvider
            stripe={getStripe()}
            options={{ clientSecret, onComplete: () => setStep("paid") }}
          >
            <EmbeddedCheckout />
          </EmbeddedCheckoutProvider>
        )}

        {step === "paid" && (
          <>
            <p>Payment received. Your chips arrive in a moment. If you left the table, they go to your bank.</p>
            <button type="button" className="btn-primary" onClick={onClose}>
              done
            </button>
          </>
        )}
      </div>
    </div>
  );
}
