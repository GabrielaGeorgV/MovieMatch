const { randomUUID } = require('node:crypto');
const { mkdtemp, rm } = require('node:fs/promises');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { chromium, test, expect } = require('@playwright/test');
const { checkEmailValidation, expectLoginPage, logoutButton, submitLogin, createDisplayName, submitRegistration, verifySignedIn } = require('./auth-helpers');

test.describe('Login', () => {
  test('AC-01.06 — Verify successful login with valid credentials', async ({ page, browser, baseURL }) => {
    const email = `signin-${randomUUID()}@example.test`;
    const displayName = createDisplayName();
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
    const displayName = createDisplayName();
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

  for (const [id, rememberMe, outcome] of [
    ['AC-01.16', true, 'the same account stays signed in'],
    ['AC-01.17', false, 'sign-in is required again'],
  ]) {
    const state = rememberMe ? 'enabled' : 'disabled';
    test(`${id} — Verify ${outcome} after browser restart with Remember me ${state}`, async ({ page, baseURL }, testInfo) => {
      test.setTimeout(60_000);
      const email = `remember-${randomUUID()}@example.test`;
      const displayName = createDisplayName();
      const password = 'MovieMatch123';

      await test.step('Register the account in a separate session', async () => {
        await page.goto('/Account/Register');
        await submitRegistration(page, email, password, { displayName });
        await verifySignedIn(page, displayName);
      });

      const profile = await mkdtemp(join(tmpdir(), 'moviematch-e2e-'));
      async function withProfile(action) {
        const context = await chromium.launchPersistentContext(profile, {
          baseURL, channel: 'chromium', headless: testInfo.project.use.headless ?? true,
        });
        try {
          const tab = context.pages()[0] ?? await context.newPage();
          await action(tab);
        } finally {
          await context.close();
        }
      }

      async function expectLists(tab) {
        await expect(tab).toHaveURL(/\/my-lists\/?(?:[?#]|$)/i);
        await expect(tab.getByRole('heading', { level: 1, name: 'Моите списъци' })).toBeVisible();
        await verifySignedIn(tab, displayName);
      }

      try {
        await test.step(`Sign in with Remember me ${state}, open My lists and close Chromium`, async () => {
          await withProfile(async tab => {
            await submitLogin(tab, email, password, { rememberMe });
            await verifySignedIn(tab, displayName);
            await tab.goto('/my-lists');
            await expectLists(tab);
          });
        });
        await test.step(`Restart Chromium with the same profile and verify ${outcome}`, async () => {
          await withProfile(async tab => {
            await tab.goto('/my-lists');
            if (rememberMe) {
              await expectLists(tab);
            } else {
              await expectLoginPage(tab);
              await expect(logoutButton(tab)).toHaveCount(0);
            }
          });
        });
      } finally {
        await rm(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
      }
    });
  }
});
