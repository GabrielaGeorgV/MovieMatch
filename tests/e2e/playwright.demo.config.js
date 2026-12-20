const path = require('node:path');
const { defineConfig } = require('@playwright/test');
const group = process.env.MM_DEMO_GROUP;
const groups = {
  Accounts: [5212, '01-registration.spec.js', '02-login.spec.js', '03-logout.spec.js', '04-access-control.spec.js', 'email-settings.spec.js'],
  Catalog: [5216, 'movies.catalog.js'],
  Recommendations: [5218, "movies.recommendations.js"],
  Feedback: [5217, 'movies.feedback.js'],
  Roles: [5214, 'admin.roles.js'],
  FirstLogin: [5212, 'admin-first-login.fr06.js'],
  PasswordChange: [5213, 'admin-change.fr06.js'],
  BUG03: [5213, 'password-limit.bug03.js'],
  BUG04: [5215, 'display-name.fr01.js'],
};
if (!Object.hasOwn(groups, group)) throw Error('Use node run-demo.cjs');
const [port, ...files] = groups[group];
const baseURL = 'http://localhost:' + port;
const headed = process.env.MM_DEMO_VISIBLE === '1';
const dir = process.env.MM_DEMO_DIR;
module.exports = defineConfig({
  testDir: '.', testMatch: files.map(f => '**/' + f), workers: 1, retries: 0,
  timeout: 90000, expect: { timeout: 10000 },
  outputDir: path.join(dir,'runs',group),
  reporter: [['list'], ['blob', {outputFile:path.join(dir,group,'result.zip')}]],
  use: {baseURL, headless: !headed, launchOptions: {slowMo: headed ? 120 : 0},
    trace:'off', screenshot:'off', video:'off'},
  webServer: {
    cwd:path.resolve(__dirname,'../../MovieMatch.Web'),
    command:'dotnet run --no-build --no-launch-profile --urls ' + baseURL,
    url:baseURL + '/Account/Login', reuseExistingServer:false, timeout:120000,
    env:{DOTNET_ENVIRONMENT:'Development', ASPNETCORE_ENVIRONMENT:'Development',
      Logging__LogLevel__Default:'Warning', 'Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command':'Warning'},
  },
});
