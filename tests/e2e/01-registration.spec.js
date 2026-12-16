const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { checkEmailValidation, submitRegistration, logoutButton, verifySignedIn } = require('./auth-helpers');

const passwordCases = [
  {
    label: 'Reject a 7-character password',
    password: 'Abc1234',
    message: /at least 8 (?:and at max 100 )?characters/i,
  },
  {
    label: 'Accept an 8-character password',
    password: 'Abc12345',
    accepted: true,
  },
  {
    label: 'Reject a password without a letter',
    password: '12345678',
    message: 'Password must contain at least one letter.',
  },
  {
    label: 'Reject a password without a digit',
    password: 'Abcdefgh',
    message: 'Password must contain at least one digit.',
  },
  {
    label: 'Reject an empty password',
    password: '',
    message: 'The Password field is required.',
  },
  {
    label: 'Accept a 100-character password',
    password: 'Abc1' + 'a'.repeat(96),
    accepted: true,
  },
  {
    label: 'Reject a 101-character password',
    password: 'Abc1' + 'a'.repeat(97),
    message: /at max 100 characters/i,
  },
];

test.describe('Registration', () => {
  test('AC-01.01 — Verify successful registration with valid credentials', async ({ page }) => {
    const email = `registration-${randomUUID()}@example.test`;
    const displayName = `QA-${randomUUID()}`;
    const password = 'MovieMatch123';

    await test.step('Open the registration page', async () => {
      await page.goto('/Account/Register');
    });

    await test.step('Submit valid registration details', async () => {
      await submitRegistration(page, email, password, { displayName });
    });

    await test.step('Verify the new account is signed in', async () => {
      await verifySignedIn(page, displayName);
    });
  });

  test('AC-01.02 — Verify registration is rejected for an existing email', async ({ page, browser, baseURL }) => {
    const email = `registration-${randomUUID()}@example.test`;
    const displayName = `QA-${randomUUID()}`;
    const password = 'MovieMatch123';

    await test.step('Create an account with a unique email address', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, password, { displayName });
      await verifySignedIn(page, displayName);
    });

    const guestContext = await browser.newContext({ baseURL });
    try {
      const guestPage = await guestContext.newPage();

      await test.step('Try to register with the same email in a fresh session', async () => {
        await guestPage.goto('/Account/Register');
        await submitRegistration(guestPage, email, password);
      });

      await test.step('Verify the duplicate email error and confirm the guest stays signed out', async () => {
        await expect(guestPage.getByRole('alert').filter({ hasText: 'already taken' }))
          .toContainText(`Email '${email}' is already taken.`);
        await expect(logoutButton(guestPage)).toHaveCount(0);
        await guestPage.goto('/Account/Manage');
        await expect(guestPage).toHaveURL(/\/Account\/Login(?:[?#]|$)/i);
      });
    } finally {
      await guestContext.close();
    }
  });

  test('AC-01.03 — Verify registration rejects empty or malformed email addresses', async ({ page }) => {
    await checkEmailValidation(page, async email => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, 'MovieMatch123');
    });
  });

  test('AC-01.04 — Verify password requirements during registration', async ({ page, context }) => {
    test.setTimeout(90_000);
    for (const { label, password, message, accepted } of passwordCases) {
      await test.step(label, async () => {
        await context.clearCookies();
        await page.goto('/Account/Register');
        const email = `password-rules-${randomUUID()}@example.test`;
        const displayName = accepted ? `QA-${randomUUID()}` : null;
        await submitRegistration(page, email, password, { displayName });
        if (accepted) {
          await verifySignedIn(page, displayName, expect.soft);
        } else {
          const error = page.getByRole('alert').filter({ hasText: message });
          await expect.soft(error, label).toBeVisible();
        }
      });
    }
  });

  test('AC-01.05 — Verify registration is rejected when passwords do not match', async ({ page }) => {

    await test.step('Open the registration page', async () => {
      await page.goto('/Account/Register');
    });

    await test.step('Submit registration with mismatched passwords', async () => {
      await submitRegistration(page, 'registration-test@example.test', 'MovieMatch123', { confirmation: 'Different123' });
    });

    await test.step('Verify the password mismatch message', async () => {
      await expect(page.getByRole('alert').filter({ hasText: 'do not match' })).toContainText(
        'The password and confirmation password do not match.',
      );
    });
  });
});
