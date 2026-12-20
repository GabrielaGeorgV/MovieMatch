const { test, expect } = require('@playwright/test');

async function expectRequiredChange(page) {
  await expect(page).toHaveURL(/^http:\/\/localhost:5212\/Account\/Manage\/ChangePassword\/?(?:[?#]|$)/i);
  await expect(page.getByRole('alert').filter({ hasText: 'You must change your temporary password' })).toBeVisible();
  for (const field of ['Current password', 'New password', 'Confirm new password']) {
    await expect(page.getByPlaceholder(field, { exact: true })).toBeVisible();
  }
  await expect(page.getByRole('button', { name: 'Update password' })).toBeVisible();
}

async function signIn(page) {
  const password = process.env.MOVIEMATCH_FR06_PASSWORD;
  if (!password) throw new Error('Provide the temporary test password in the PowerShell prompt.');
  await test.step('Sign in as the initial administrator on the local test server', async () => {
    const response = await page.goto('/Account/Login');
    expect(response?.status(), 'Login page HTTP status').toBe(200);
    await expect(page).toHaveURL('http://localhost:5212/Account/Login');
    await page.locator('input[name="Input.Email"]').fill('admin@example.test');
    await page.locator('input[name="Input.Password"]').fill(password);
    await page.getByRole('button', { name: 'Log in', exact: true }).click();
  });
  await test.step('Verify the mandatory change notice and all three password fields', async () => {
    await expectRequiredChange(page);
  });
  return password;
}

async function verifyRestriction(page) {
  await test.step('Open role management directly and verify the restriction remains', async () => {
    const response = await page.goto('/admin/roles');
    expect(response?.status(), 'Final HTTP status after opening role management').toBe(200);
    await expectRequiredChange(page);
    await expect(page.getByRole('table')).toHaveCount(0);
  });
}

test.describe('First administrator login', () => {
  test('FR-06.01 — Verify the initial administrator must change the temporary password before managing roles', async ({ page }) => {
    await signIn(page);
    await verifyRestriction(page);
  });

  async function expectRejected(page, current, next, confirmation, message) {
    await page.getByPlaceholder('Current password', { exact: true }).fill(current);
    await page.getByPlaceholder('New password', { exact: true }).fill(next);
    await page.getByPlaceholder('Confirm new password', { exact: true }).fill(confirmation);
    await page.getByRole('button', { name: 'Update password' }).click();
    await expect(page.getByRole('alert').filter({ hasText: message })).toBeVisible();
    await expectRequiredChange(page);
    await verifyRestriction(page);
  }

  function differentPassword(current) {
    return current === 'DemoChange9482' ? 'OtherChange8274' : 'DemoChange9482';
  }

  test('FR-06.02 — Verify an incorrect current password is rejected', async ({ page }) => {
    const current = await signIn(page);
    const next = differentPassword(current);
    await test.step('Reject an incorrect current password with matching new passwords', async () => {
      await expectRejected(page, current === 'WrongOld938' ? 'WrongOld937' : 'WrongOld938',
        next, next, /Incorrect password/i);
    });
  });

  test('FR-06.03 — Verify the temporary password cannot be reused', async ({ page }) => {
    const current = await signIn(page);
    await test.step('Reject reuse of the temporary password', async () => {
      await expectRejected(page, current, current, current,
        'The new password must be different from the temporary password.');
    });
  });

  test('FR-06.04 — Verify new password requirements during the mandatory change', async ({ page }) => {
    test.setTimeout(90000);
    const current = await signIn(page);
    const minimumError = /(?:at least|minimum(?: length)?(?: of| is)?|between)\s*8\b|\b8\s*(?:[-–]|to)\s*100\b/i;
    // BUG-03: a minimum-only message does not explain an overlong password.
    const maximumError = /(?:at most|no more than|maximum(?: length)?(?: of| is)?|cannot exceed|up to|between 8 and|8\s*[-–]|8 to)\s*100\b|\b100\s+characters?\s+(?:or (?:less|fewer)|maximum)/i;
    for (const [label, next, message] of [
      ['Reject a 7-character password', 'Abc1234', minimumError],
      ['Reject a password without a letter', '12345678', 'Password must contain at least one letter.'],
      ['Reject a password without a digit', 'Abcdefgh', 'Password must contain at least one digit.'],
      ['Reject a 101-character password', 'Abc1' + 'a'.repeat(97), maximumError],
      ['Reject an empty new password', '', 'The New password field is required.'],
    ]) {
      await test.step(label, async () => {
        await expectRejected(page, current, next, next, message);
      });
    }
  });

  test('FR-06.05 — Verify mismatched password confirmation is rejected', async ({ page }) => {
    const current = await signIn(page);
    const next = differentPassword(current);
    await test.step('Reject a confirmation that differs from the new password', async () => {
      await expectRejected(page, current, next, 'Mismatch8274',
        'The new password and confirmation password do not match.');
    });
  });
});
