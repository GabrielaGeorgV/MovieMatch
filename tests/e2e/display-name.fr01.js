const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');
const { submitRegistration, logoutButton, verifySignedIn } = require('./auth-helpers');

test.describe('Display name validation', () => {
  test('AC-01.24 — Verify name length is checked after trimming spaces (BUG-04)', async ({ browser, baseURL }) => {
    test.setTimeout(60000);
    if (baseURL !== 'http://localhost:5215' || process.env.MOVIEMATCH_FR01_ISOLATED !== '1')
      throw new Error('Use node run-fr01.cjs from tests/e2e.');

    for (const displayName of ['Ив', ' Ива ', ' Ив ']) {
      const label = JSON.stringify(displayName);
      await test.step('Register with ' + label, async () => {
        const page = await browser.newPage({ baseURL });
        try {
          const response = await page.goto('/Account/Register');
          expect(response?.status()).toBe(200);
          await submitRegistration(page, 'name-' + randomUUID() + '@example.test',
            'Qa9!' + randomUUID(), { displayName });
          const invalid = page.getByRole('alert').filter({ hasText: 'Името трябва да е между 3 и 30 символа.' });
          const signedIn = logoutButton(page);
          await expect(invalid.or(signedIn)).toBeVisible();
          const accepted = await signedIn.isVisible();
          if (accepted) {
            const profile = await page.goto('/Account/Manage');
            expect(profile?.status()).toBe(200);
            const field = page.locator('#display-name');
            await expect(field).toBeVisible();
            const saved = await field.inputValue();
            console.log(label, 'ACCEPTED, profile value:', JSON.stringify(saved), 'length:', saved.length);
            await expect(field).toHaveValue(displayName.trim());
            await verifySignedIn(page, displayName.trim());
          } else {
            await expect(invalid).toBeVisible();
            await expect(page).toHaveURL(/\/Account\/Register\/?(?:[?#]|$)/i);
            console.log(label, 'REJECTED by length validation');
          }
          expect.soft(accepted, 'Registration with ' + label + ' after trimming').toBe(displayName.trim().length >= 3);
        } finally {
          await page.close();
        }
      });
    }
  });
});
