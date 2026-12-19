const { defineConfig } = require('@playwright/test');
const path = require('node:path');
const previous = require('./playwright.fr06-change.config');
const baseURL = 'http://localhost:5217';

module.exports = defineConfig({
  ...previous,
  timeout: 60000,
  testMatch: '**/movies.feedback.js',
  use: { ...previous.use, baseURL },
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report/feedback' }]],
  outputDir: 'test-results/feedback',
  webServer: {
    cwd: path.resolve(__dirname, '../../MovieMatch.Web'),
    command: 'dotnet run --no-build --no-launch-profile --urls http://localhost:5217',
    url: baseURL + '/Account/Login',
    timeout: 120000,
    reuseExistingServer: false,
    stdout: 'pipe',
    stderr: 'pipe',
    env: {
      // --no-launch-profile skips launchSettings.json. Enable static web assets for this local build.
      DOTNET_ENVIRONMENT: 'Development',
      ASPNETCORE_ENVIRONMENT: 'Development',
      Logging__LogLevel__Default: 'Warning',
      'Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command': 'Warning',
    },
  },
});
