const { defineConfig } = require('@playwright/test');
const path = require('node:path');
const previous = require('./playwright.fr06-change.config');
const baseURL = 'http://localhost:5213';

module.exports = defineConfig({
  ...previous,
  use: { ...previous.use, baseURL },
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report/fr06-retest' }]],
  outputDir: 'test-results/fr06-retest',
  webServer: {
    cwd: path.resolve(__dirname, '../../MovieMatch.Web'),
    command: 'dotnet run --no-build --no-launch-profile --urls http://localhost:5213',
    url: baseURL + '/Account/Login',
    timeout: 120000,
    reuseExistingServer: false,
    stderr: 'pipe',
  },
});
