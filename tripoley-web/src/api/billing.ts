import type { CheckoutRequest, CheckoutResponse } from "./contracts";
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
