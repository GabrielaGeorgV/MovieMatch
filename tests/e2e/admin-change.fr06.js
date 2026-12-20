const { test, expect } = require('@playwright/test');
const { expectLoginPage, logoutButton } = require('./auth-helpers');
const origin = process.env.MOVIEMATCH_FR06_ISOLATED === '1' ? 'http://localhost:5213' : 'http://localhost:5212';
const email = 'admin@example.test';
const temporary = process.env.MOVIEMATCH_FR06_PASSWORD;
const replacement = process.env.MOVIEMATCH_FR06_NEW;
const warning = 'You must change your temporary password before accessing the application.';

async function login(page, password) {
  await page.goto(origin + '/Account/Login');
  await expect(page).toHaveURL(origin + '/Account/Login');
  await page.locator('input[name="Input.Email"]').fill(email);
  await page.locator('input[name="Input.Password"]').fill(password);
  await page.getByRole('button', { name: 'Log in', exact: true }).click();
}

async function verifyRoles(page) {
  await page.goto(origin + '/admin/roles');
  await expect(page).toHaveURL(origin + '/admin/roles');
  const self = page.getByRole('row').filter({ has: page.getByText(email, { exact: true }) });
  await expect(self.getByText('Вие', { exact: true })).toBeVisible();
  const role = self.locator('td[data-label="Роля"]');
  await expect(role).toBeVisible();
  await expect(role).toHaveText(/^(?:🛡️?\s*)?Администратор$/u);
}

test.describe('Initial administrator password change', () => {
  test.describe.configure({ mode: 'serial', retries: 0 });
  test.beforeEach(async ({ baseURL }) => {
    if (baseURL !== origin || !temporary || !replacement || temporary === replacement ||
        replacement.length < 8 || replacement.length > 100 || !/[a-z]/i.test(replacement) || !/\d/.test(replacement)) {
      throw new Error('Use the isolated local server and the FR-06 PowerShell launcher.');
    }
  });

  test('FR-06.06 — Verify a valid password change unlocks administration', async ({ page }) => {
    await test.step('Confirm the temporary password still requires a change', async () => {
      await login(page, temporary);
      await expect(page).toHaveURL(origin + '/Account/Manage/ChangePassword');
      await expect(page.getByText(warning, { exact: true })).toBeVisible();
    });
    await test.step('Submit a different valid password and confirm success', async () => {
      await page.getByPlaceholder('Current password', { exact: true }).fill(temporary);
      await page.getByPlaceholder('New password', { exact: true }).fill(replacement);
      await page.getByPlaceholder('Confirm new password', { exact: true }).fill(replacement);
      await page.getByRole('button', { name: 'Update password' }).click();
      await expect(page.getByRole('alert').filter({ hasText: 'Your password has been changed successfully.' })).toBeVisible();
      await expect(page.getByText(warning, { exact: true })).toHaveCount(0);
    });
    await test.step('Verify the administrator can now access role management', () => verifyRoles(page));
  });

  test('FR-06.07 — Verify the former temporary password is rejected', async ({ page }) => {
    await test.step('Attempt login with the old password', async () => {
      await login(page, temporary);
      await expect(page.getByRole('alert').filter({ hasText: 'Invalid login attempt.' })).toBeVisible();
      await expect(logoutButton(page)).toHaveCount(0);
    });
    await test.step('Confirm role management remains protected', async () => {
      await page.goto(origin + '/admin/roles');
      await expectLoginPage(page);
    });
  });

  test('FR-06.08 — Verify the new password allows login without another mandatory change', async ({ page }) => {
    await test.step('Sign in with the replacement password', async () => {
      await login(page, replacement);
      await expect(page).toHaveURL(origin + '/');
      await expect(logoutButton(page)).toBeVisible();
    });
    await test.step('Open role management without a password prompt', async () => {
      await verifyRoles(page);
    });
  });
});
