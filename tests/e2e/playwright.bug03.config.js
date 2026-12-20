const isolated = require('./playwright.fr06-retest.config.js');
module.exports = {
  ...isolated,
  testMatch: '**/password-limit.bug03.js',
  reporter: [['list']],
  outputDir: 'test-results/bug03',
};
