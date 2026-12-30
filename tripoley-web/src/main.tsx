import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource/orbitron/500.css'
import '@fontsource/orbitron/700.css'
import '@fontsource/orbitron/800.css'
import '@fontsource/monoton/400.css'
import '@fontsource/pacifico/400.css'
import './index.css'
import App from './App.tsx'
import { AdProvider } from './ads/AdProvider.tsx'
import { readAdConfig } from './ads/adConfig.ts'
import { readAdMobConfig } from './ads/admobConfig.ts'
import type { AdService } from './ads/adService.ts'
import { createFrequencyPolicy, DEFAULT_FREQUENCY_LIMITS } from './ads/adPolicy.ts'
import { capacitorAdMobGateway } from './ads/capacitorAdMobGateway.ts'
import { createAdService } from './ads/createAdService.ts'
import { createNativeAdService } from './ads/nativeAdService.ts'
import { initNativeAds } from './ads/nativeAdInit.ts'
import { unavailableAdService } from './ads/unavailableAdService.ts'
import { activePlatform, features } from './native/features.ts'
import { nativeOs } from './native/platform.ts'
import { initNative } from './native/init.ts'

const DISPLAY_TIMEOUT_MS = 8_000

function buildAdService(): AdService {
  if (activePlatform() === 'native') {
    const config = readAdMobConfig(import.meta.env, nativeOs())
    if (config === null) return unavailableAdService
    const gateway = capacitorAdMobGateway()
    const ready = initNativeAds(gateway)
    return createNativeAdService(config, gateway, { ready, displayTimeoutMs: DISPLAY_TIMEOUT_MS })
  }
  return createAdService(features().ads ? readAdConfig(import.meta.env) : null)
}

const ads = {
  service: buildAdService(),
  policy: createFrequencyPolicy(DEFAULT_FREQUENCY_LIMITS, Date.now),
}

void initNative()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <AdProvider ads={ads}>
      <App />
    </AdProvider>
  </StrictMode>,
)
