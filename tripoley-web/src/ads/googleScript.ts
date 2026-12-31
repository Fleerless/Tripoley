import type { AdConfig } from "./adConfig";

const ADSENSE_SCRIPT_URL = "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js";

export function injectAdSenseScript(config: AdConfig): Promise<void> {
  return new Promise((resolve, reject) => {
    window.adsbygoogle = window.adsbygoogle ?? [];
    const queue = window.adsbygoogle;
    window.adBreak = window.adConfig = (request) => {
      queue.push(request);
    };

    const script = document.createElement("script");
    script.async = true;
    script.crossOrigin = "anonymous";
    script.src = `${ADSENSE_SCRIPT_URL}?client=${encodeURIComponent(config.client)}`;
    if (config.testMode) script.dataset.adbreakTest = "on";
    script.addEventListener("load", () => resolve());
    script.addEventListener("error", () => {
      script.remove();
      reject(new Error("ad script failed to load"));
    });
    document.head.appendChild(script);
  });
}
