const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { createDisplayName, submitRegistration, logoutButton, verifySignedIn } = require('./auth-helpers');

test.describe('Logout', () => {
  test('AC-01.10 — Verify logout terminates the user session', async ({ page }) => {
    const email = `signout-${randomUUID()}@example.test`;
    const displayName = createDisplayName();
    const password = 'MovieMatch123';

    await test.step('Create a signed-in session for this test', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, password, { displayName });
      await verifySignedIn(page, displayName);
    });

    await test.step('Sign out', async () => {
      await logoutButton(page).click();
      await expect(logoutButton(page)).toHaveCount(0);
    });

    await test.step('Verify account management requires sign-in again', async () => {
      await page.goto('/Account/Manage');
      await expect(page).toHaveURL(/\/Account\/Login(?:[?#]|$)/i);
    });
  });
});
