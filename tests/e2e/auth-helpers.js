const { test, expect } = require('@playwright/test');

const emailCases = [
  { label: 'Reject an empty email address', email: '', message: 'The Email field is required.' },
  { label: 'Reject an email address without @', email: 'not-an-email' },
  { label: 'Reject an email address without a name before @', email: '@example.com' },
  { label: 'Reject an email address without a domain', email: 'user@' },
  { label: 'Reject an email address with multiple @ signs', email: 'user@@example.com' },
];

async function checkEmailValidation(page, submit) {
  for (const { label, email, message } of emailCases) {
    await test.step(email ? `${label} — ${email}` : label, async () => {
      await submit(email);
      const expected = message ?? 'The Email field is not a valid e-mail address.';
      await expect.soft(page.getByRole('alert').filter({ hasText: expected })).toBeVisible();
    });
  }
}

async function submitLogin(page, email, password) {
  await page.goto('/Account/Login');
  const form = page.locator('form').filter({
    has: page.locator('input[name="Input.Password"]'),
  });
  await form.locator('input[name="Input.Email"]').fill(email);
  await form.locator('input[name="Input.Password"]').fill(password);
  await form.getByRole('button', { name: /^(log in|sign in|вход|влез)$/i }).click();
}

async function submitRegistration(page, email, password, confirmation = password) {
  const registerButton = page.getByRole('button', { name: 'Register', exact: true });
  const form = page.locator('form').filter({ has: registerButton });
  await form.locator('input[name="Input.Email"]').fill(email);
  await form.locator('input[name="Input.Password"]').fill(password);
  await form.locator('input[name="Input.ConfirmPassword"]').fill(confirmation);
  await registerButton.click();
}

module.exports = { checkEmailValidation, submitLogin, submitRegistration };
