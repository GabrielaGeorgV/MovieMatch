const { test, expect } = require('@playwright/test');

test.describe('Password validation', () => {
  test('BUG-03 — Verify the 100-character limit is explained for an overlong password', async ({ page, baseURL }) => {
    const temporary = process.env.MOVIEMATCH_FR06_PASSWORD;
    if (baseURL !== 'http://localhost:5213' || !temporary || process.env.MOVIEMATCH_FR06_ISOLATED !== '1')
      throw new Error('Run node run-bug03.cjs from tests/e2e.');

    await test.step('Sign in with the temporary password', async () => {
      await page.goto('/Account/Login');
      await page.locator('input[name="Input.Email"]').fill('admin@example.test');
      await page.locator('input[name="Input.Password"]').fill(temporary);
      await page.getByRole('button', { name: 'Log in', exact: true }).click();
    });
    const change = /^http:\/\/localhost:5213\/Account\/Manage\/ChangePassword\/?(?:[?#]|$)/i;
    await expect(page).toHaveURL(change);
    const warning = page.getByRole('alert').filter({ hasText: 'You must change your temporary password' });
    await expect(warning).toBeVisible();

    const message = await test.step('Submit and reject a 101-character password', async () => {
      const candidate = 'Abc1' + 'a'.repeat(97);
      const field = name => page.getByPlaceholder(name, { exact: true });
      await field('Current password').fill(temporary);
      for (const name of ['New password', 'Confirm new password']) {
        await field(name).fill(candidate);
        expect(await field(name).evaluate(input => input.value.length)).toBe(101);
      }
      await page.getByRole('button', { name: 'Update password' }).click();
      const validation = page.locator('form').getByRole('alert');
      await expect(validation).toBeVisible();
      return (await validation.innerText()).trim();
    });
    console.log('Validation for 101 characters:', message);
    await test.step('Check the restriction and the maximum length message', async () => {
      await expect(page).toHaveURL(change);
      await expect(warning).toBeVisible();
      await page.goto('/admin/roles');
      await expect(page).toHaveURL(change);
      await expect(warning).toBeVisible();
      expect(message, 'Explain the upper limit or the allowed range').toMatch(
        /(?:at most|no more than|maximum(?: length)?(?: of| is)?|cannot exceed|up to|between 8 and|8\s*[-–]|8 to)\s*100\b|\b100\s+characters?\s+(?:or (?:less|fewer)|maximum)/i
      );
    });
  });
});
