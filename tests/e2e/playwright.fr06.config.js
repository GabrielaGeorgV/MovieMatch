const { defineConfig } = require('@playwright/test');

module.exports = defineConfig({
  testDir: '.',
  testMatch: '**/admin-first-login.fr06.js',
  workers: 1,
  retries: 0,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report/fr06' }]],
  outputDir: 'test-results/fr06',
  use: {
    baseURL: 'http://localhost:5212',
    trace: 'off',
    video: 'off',
    screenshot: 'off',
  },
});
