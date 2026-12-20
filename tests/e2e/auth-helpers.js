const { randomUUID } = require('node:crypto');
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

async function submitLogin(page, email, password, { rememberMe } = {}) {
  await page.goto('/Account/Login');
  const form = page.locator('form').filter({
    has: page.locator('input[name="Input.Password"]'),
  });
  await form.locator('input[name="Input.Email"]').fill(email);
  await form.locator('input[name="Input.Password"]').fill(password);
  if (rememberMe !== undefined) {
    const checkbox = form.getByRole('checkbox', { name: 'Remember me', exact: true });
    await checkbox.setChecked(rememberMe);
    await expect(checkbox).toBeChecked({ checked: rememberMe });
  }
  await form.getByRole('button', { name: /^(log in|sign in|вход|влез)$/i }).click();
}

function createDisplayName() {
  return `QA-${randomUUID().slice(0, 18)}`;
}

function registrationNameField(page) {
  return page.getByLabel('Име (показва се до вашите ревюта)', { exact: true });
}

async function submitRegistration(page, email, password, { confirmation = password, displayName = createDisplayName() } = {}) {
  const registerButton = page.getByRole('button', { name: 'Register', exact: true });
  const form = page.locator('form').filter({ has: registerButton });
  await form.locator('input[name="Input.Email"]').fill(email);
  await form.locator('input[name="Input.Password"]').fill(password);
  await registrationNameField(form).fill(displayName);
  await form.locator('input[name="Input.ConfirmPassword"]').fill(confirmation);
  await registerButton.click();
}

function logoutButton(page) {
  return page.getByRole('banner').getByRole('button', { name: /^(изход|log out|logout|sign out)$/i });
}

async function verifySignedIn(page, displayName, check = expect) {
  await check(logoutButton(page), 'The signed-in menu offers logout').toBeVisible();
  const account = page.getByRole('banner').getByRole('link', { name: displayName, exact: true });
  await check(account, 'The menu shows the expected display name').toBeVisible();
  await check(account, 'The name links to account management')
    .toHaveAttribute('href', /^\/?Account\/Manage\/?$/i);
}

async function expectLoginPage(page) {
  await expect(page).toHaveURL(/\/Account\/Login\/?(?:[?#]|$)/i);
  await expect(page.getByRole('heading', { name: 'Log in', exact: true })).toBeVisible();
  await expect(page.locator('input[name="Input.Password"]')).toBeVisible();
}

module.exports = { createDisplayName, registrationNameField, checkEmailValidation, expectLoginPage, logoutButton, submitLogin, submitRegistration, verifySignedIn };
