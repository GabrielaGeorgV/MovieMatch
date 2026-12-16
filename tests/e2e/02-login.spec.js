const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { checkEmailValidation, expectLoginPage, logoutButton, submitLogin, submitRegistration, verifySignedIn } = require('./auth-helpers');

test.describe('Login', () => {
  test('AC-01.06 — Verify successful login with valid credentials', async ({ page, browser, baseURL }) => {
    const email = `signin-${randomUUID()}@example.test`;
    const displayName = `QA-${randomUUID()}`;
    const password = 'MovieMatch123';

    await test.step('Create the account for this test', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, password, { displayName });
      await verifySignedIn(page, displayName);
    });

    const guestContext = await browser.newContext({ baseURL });
    try {
      const guestPage = await guestContext.newPage();

      await test.step('Sign in with the registered email and password', async () => {
        await submitLogin(guestPage, email, password);
      });

      await test.step('Verify the account is signed in', async () => {
        await verifySignedIn(guestPage, displayName);
      });
    } finally {
      await guestContext.close();
    }
  });

  test('AC-01.07 — Verify login rejects empty or malformed email addresses', async ({ page }) => {
    await checkEmailValidation(page, email => submitLogin(page, email, 'MovieMatch123'));
  });

  test('AC-01.08 — Verify login is rejected with an incorrect password', async ({ page, browser, baseURL }) => {
    const email = `signin-invalid-${randomUUID()}@example.test`;
    const displayName = `QA-${randomUUID()}`;
    const password = 'MovieMatch123';

    await test.step('Create the account for this test', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, password, { displayName });
      await verifySignedIn(page, displayName);
    });

    const guestContext = await browser.newContext({ baseURL });
    try {
      const guestPage = await guestContext.newPage();

      await test.step('Attempt sign-in with the correct email and a wrong password', async () => {
        await submitLogin(guestPage, email, 'Different123');
      });

      await test.step('Verify the sign-in error', async () => {
        await expect(guestPage.getByRole('alert').filter({ hasText: 'Invalid login attempt.' }))
          .toBeVisible();
      });

      await test.step('Verify account management still requires sign-in', async () => {
        await guestPage.goto('/Account/Manage');
        await expect(guestPage).toHaveURL(/\/Account\/Login(?:[?#]|$)/i);
      });
    } finally {
      await guestContext.close();
    }
  });

  test('AC-01.09 — Verify login is rejected with an empty password', async ({ page }) => {
    await test.step('Submit the sign-in form without a password', async () => {
      await submitLogin(page, 'validation@example.test', '');
    });

    await test.step('Verify the required password message', async () => {
      const message = 'The Password field is required.';
      await expect(page.getByRole('alert').filter({ hasText: message })).toBeVisible();
    });
  });

  test('AC-01.13 — Verify login is rejected for an unregistered email address', async ({ page }) => {
    await test.step('Sign in with a new, unregistered email address', async () => {
      await submitLogin(page, `unknown-${randomUUID()}@example.test`, 'MovieMatch123');
    });
    await test.step('Show the generic error used for an incorrect password', async () => {
      await expect(page.getByRole('alert').filter({ hasText: 'Invalid login attempt.' }))
        .toHaveText('Error: Invalid login attempt.');
      await expect(logoutButton(page)).toHaveCount(0);
    });
    await test.step('Confirm account management still requires sign-in', async () => {
      await page.goto('/Account/Manage');
      await expectLoginPage(page);
    });
  });
});
