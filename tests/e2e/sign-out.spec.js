const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { submitRegistration } = require('./auth-helpers');

test.describe('Logout', () => {
  test('AC-01.10 — Verify logout terminates the user session', async ({ page }) => {
    const email = `signout-${randomUUID()}@example.test`;
    const password = 'MovieMatch123';
    const accountLink = page.getByRole('banner').getByRole('link', { name: email, exact: true });

    await test.step('Create a signed-in session for this test', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, password);
      await expect(accountLink).toBeVisible();
    });

    await test.step('Sign out', async () => {
      await page.getByRole('banner').getByRole('button', { name: /^(изход|log out|logout|sign out)$/i })
        .click();
      await expect(accountLink).toHaveCount(0);
    });

    await test.step('Verify account management requires sign-in again', async () => {
      await page.goto('/Account/Manage');
      await expect(page).toHaveURL(/\/Account\/Login(?:[?#]|$)/i);
    });
  });
});
