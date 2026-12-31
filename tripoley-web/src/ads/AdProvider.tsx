import type { ReactNode } from "react";
import { AdContext, type Ads } from "./adContext";

export function AdProvider({ ads, children }: { ads: Ads; children: ReactNode }) {
  return <AdContext.Provider value={ads}>{children}</AdContext.Provider>;
}
