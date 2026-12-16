const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { expectLoginPage, submitRegistration, verifySignedIn } = require('./auth-helpers');

test.describe('Access Control', () => {
  test('AC-01.11 — Verify guests are redirected to login when accessing role management', async ({ page }) => {
    await test.step('Open role management directly as a guest', async () => {
      await page.goto('/admin/roles');
    });
    await test.step('Show the login form and keep the user list hidden', async () => {
      await expectLoginPage(page);
      await expect(page.getByRole('table')).toHaveCount(0);
    });
  });

  test('AC-01.12 — Verify regular users are denied access to role management', async ({ page }) => {
    const email = `regular-${randomUUID()}@example.test`;
    const displayName = `QA-${randomUUID()}`;
    await test.step('Register and confirm the new account is signed in', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, 'MovieMatch123', { displayName });
      await verifySignedIn(page, displayName);
    });
    await test.step('Open role management directly and verify access is denied', async () => {
      await page.goto('/admin/roles');
      await expect(page.getByRole('heading', { name: 'Access denied', exact: true })).toBeVisible();
      await expect(page.getByRole('table')).toHaveCount(0);
      await verifySignedIn(page, displayName);
    });
  });
});
