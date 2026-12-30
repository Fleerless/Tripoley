export interface IapEnv {
  VITE_IAP_ENABLED?: string;
}

export function iapEnabled(env: IapEnv = import.meta.env): boolean {
  return (env.VITE_IAP_ENABLED ?? "").trim().toLowerCase() === "true";
}
