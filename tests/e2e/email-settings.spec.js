const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { submitRegistration, logoutButton } = require('./auth-helpers');

test.describe('Email settings', () => {
  test('BUG-01 — Verify email settings load for the signed-in user', async ({ page }) => {
    const email = `email-settings-${randomUUID()}@example.test`;

    await test.step('Register and confirm the signed-in menu is visible', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, 'MovieMatch123');
      await expect(logoutButton(page)).toBeVisible();
    });

    await test.step('Open email settings in the same tab and verify HTTP 200', async () => {
      const response = await page.goto('/Account/Manage/Email');
      expect(response.status(), 'Email settings HTTP status').toBe(200);
      await expect(page).toHaveURL(/\/Account\/Manage\/Email\/?(?:[?#]|$)/i);
    });

    await test.step('Verify the current email belongs to the registered account', async () => {
      const currentEmail = page.getByRole('textbox').and(page.locator('input[disabled], input[readonly]'));
      await expect(currentEmail).toHaveValue(email);
    });
  });
});
