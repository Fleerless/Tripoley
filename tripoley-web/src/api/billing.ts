import type {
  AppleIapRequest,
  CheckoutRequest,
  CheckoutResponse,
  GoogleIapRequest,
  IapPurchaseResponse,
} from "./contracts";
import { authorizedFetch } from "./session";

export async function createCheckout(sku: string): Promise<CheckoutResponse> {
  const request: CheckoutRequest = { sku };
  const res = await authorizedFetch("/billing/checkout", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });
  return (await res.json()) as CheckoutResponse;
}

async function postJson<T>(path: string, body: unknown): Promise<T> {
  const res = await authorizedFetch(path, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  return (await res.json()) as T;
}

export function validateApplePurchase(signedTransaction: string): Promise<IapPurchaseResponse> {
  const request: AppleIapRequest = { signedTransaction };
  return postJson<IapPurchaseResponse>("/billing/iap/apple", request);
}

export function validateGooglePurchase(productId: string, purchaseToken: string): Promise<IapPurchaseResponse> {
  const request: GoogleIapRequest = { productId, purchaseToken };
  return postJson<IapPurchaseResponse>("/billing/iap/google", request);
}
