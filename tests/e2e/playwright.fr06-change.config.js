const { defineConfig } = require('@playwright/test');

module.exports = defineConfig({
  testDir: '.',
  testMatch: '**/admin-change.fr06.js',
  workers: 1,
  retries: 0,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report/fr06-change' }]],
  outputDir: 'test-results/fr06-change',
  use: {
    baseURL: 'http://localhost:5212',
    trace: 'off',
    video: 'off',
    screenshot: 'off',
  },
});
