import { Capacitor } from "@capacitor/core";
import { validateApplePurchase, validateGooglePurchase } from "../api/billing";

export const IAP_SKUS = ["chips_100", "chips_1000"] as const;

export type PurchaseOutcome =
  | { status: "credited"; chips: number }
  | { status: "cancelled" }
  | { status: "error"; message: string };

interface CdvTransaction {
  platform: string;
  products: { id: string }[];
  jwsRepresentation?: string;
  nativePurchase?: { purchaseToken?: string };
  finish(): Promise<void>;
}

interface CdvOffer {
  id: string;
}

interface CdvProduct {
  getOffer(): CdvOffer | undefined;
}

interface CdvError {
  isError?: boolean;
  code?: number;
  message?: string;
}

interface CdvStore {
  register(products: { id: string; type: string; platform: string }[]): void;
  initialize(platforms: string[]): Promise<unknown>;
  when(): { approved(handler: (transaction: CdvTransaction) => void): unknown };
  order(offer: CdvOffer): Promise<CdvError | undefined>;
  get(productId: string, platform: string): CdvProduct | undefined;
}

interface CdvPurchaseApi {
  store: CdvStore;
  ProductType: { CONSUMABLE: string };
  Platform: { APPLE_APPSTORE: string; GOOGLE_PLAY: string };
  ErrorCode: { PAYMENT_CANCELLED: number };
}

interface Context {
  api: CdvPurchaseApi;
  platform: string;
}

let setup: Promise<Context> | null = null;
let pending: ((outcome: PurchaseOutcome) => void) | null = null;

function resolvePending(outcome: PurchaseOutcome): void {
  const resolve = pending;
  pending = null;
  resolve?.(outcome);
}

async function ensureSetup(): Promise<Context> {
  setup ??= (async () => {
    await import("cordova-plugin-purchase");
    const api = (window as unknown as { CdvPurchase: CdvPurchaseApi }).CdvPurchase;
    const platform =
      Capacitor.getPlatform() === "ios" ? api.Platform.APPLE_APPSTORE : api.Platform.GOOGLE_PLAY;

    api.store.register(
      IAP_SKUS.map((id) => ({ id, type: api.ProductType.CONSUMABLE, platform })),
    );
    api.store.when().approved((transaction) => void deliver(api, transaction));
    await api.store.initialize([platform]);
    return { api, platform };
  })();
  return setup;
}

async function deliver(api: CdvPurchaseApi, transaction: CdvTransaction): Promise<void> {
  try {
    const productId = transaction.products[0]?.id ?? "";
    const response =
      transaction.platform === api.Platform.APPLE_APPSTORE
        ? await validateApplePurchase(transaction.jwsRepresentation ?? "")
        : await validateGooglePurchase(productId, transaction.nativePurchase?.purchaseToken ?? "");
    await transaction.finish();
    resolvePending({ status: "credited", chips: response.chips });
  } catch (error) {
    resolvePending({ status: "error", message: error instanceof Error ? error.message : String(error) });
  }
}

export async function purchaseChips(sku: string): Promise<PurchaseOutcome> {
  const { api, platform } = await ensureSetup();
  const offer = api.store.get(sku, platform)?.getOffer();
  if (!offer) return { status: "error", message: "That chip pack is not available right now." };

  return new Promise<PurchaseOutcome>((resolve) => {
    pending = resolve;
    void api.store.order(offer).then((error) => {
      if (!error) return;
      resolvePending(
        error.code === api.ErrorCode.PAYMENT_CANCELLED
          ? { status: "cancelled" }
          : { status: "error", message: error.message ?? "The purchase could not be completed." },
      );
    });
  });
}
