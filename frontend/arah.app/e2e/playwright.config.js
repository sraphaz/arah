const { defineConfig, devices } = require('@playwright/test');

const python = process.platform === 'win32' ? 'python' : 'python3';
const baseURL = process.env.PLAYWRIGHT_BASE_URL || 'http://127.0.0.1:4173';
const useExternalBaseUrl = Boolean(process.env.PLAYWRIGHT_BASE_URL);
const mobileProfile = {
  ...devices['iPhone 13'],
  viewport: { width: 390, height: 844 },
  deviceScaleFactor: 2,
  isMobile: true,
  hasTouch: true,
};

module.exports = defineConfig({
  testDir: './tests',
  fullyParallel: false,
  // Fora do CI (Windows, Babel do handoff compilando no navegador) a primeira carga é bem mais lenta.
  timeout: process.env.CI ? 30000 : 120000,
  retries: process.env.CI ? 1 : 0,
  reporter: [
    ['list'],
    ['html', { open: 'never', outputFolder: 'playwright-report' }],
  ],
  use: {
    ...mobileProfile,
    baseURL,
    headless: true,
    // O headless do Chromium no Linux usa hinting "full", que prende os glifos
    // do handoff à grade de pixels (o navegador normal não faz isso, e o
    // CanvasKit do Flutter também não). Sem hinting, o texto do handoff fica
    // como num navegador de verdade e a comparação mede o layout, não o hinting.
    launchOptions: { args: ['--font-render-hinting=none'] },
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    {
      name: 'mobile-chromium',
      use: {
        browserName: 'chromium',
      },
    },
  ],
  webServer: useExternalBaseUrl
    ? undefined
    : [
        {
          command: `${python} -m http.server 4173 --bind 127.0.0.1 --directory ../build/web`,
          port: 4173,
          reuseExistingServer: !process.env.CI,
        },
        {
          command: `${python} -m http.server 4184 --bind 127.0.0.1 --directory ../../..`,
          port: 4184,
          reuseExistingServer: !process.env.CI,
        },
      ],
});
