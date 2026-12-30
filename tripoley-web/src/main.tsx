import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'
import { AdProvider } from './ads/AdProvider.tsx'
import { readAdConfig } from './ads/adConfig.ts'
import { createFrequencyPolicy, DEFAULT_FREQUENCY_LIMITS } from './ads/adPolicy.ts'
import { createAdService } from './ads/createAdService.ts'
import { features } from './native/features.ts'
import { initNative } from './native/init.ts'

const ads = {
  service: createAdService(features().ads ? readAdConfig(import.meta.env) : null),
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
