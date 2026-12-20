const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');
const { submitLogin, submitRegistration, verifySignedIn, logoutButton, createDisplayName } = require('./auth-helpers');

const origin = 'http://localhost:5214';
const admin = 'admin@example.test';
const password = process.env.MOVIEMATCH_ROLES_NEW;
const temporary = process.env.MOVIEMATCH_ROLES_PASSWORD;
const member = `roles-${randomUUID()}@example.test`;
const memberPassword = 'Member9!' + randomUUID();
const displayName = createDisplayName();
const adminRole = /^(?:🛡️?\s*)?Администратор$/u;
const row = (page, email) => page.getByRole('row').filter({ has: page.getByText(email, { exact: true }) });
const role = (page, email) => row(page, email).locator('td[data-label="Роля"]');

async function signIn(page, email, secret) {
  await submitLogin(page, email, secret);
  await expect(logoutButton(page)).toBeVisible();
  if (email === member) await verifySignedIn(page, displayName);
}

// The first HTML response may contain a complete table before Blazor binds click events.
// Observe only the render acknowledgement, never log frame bodies, cookies or query strings.
async function openRoles(page, email, { beforeAction = false } = {}) {
  let ready = false;
  const events = [];
  const onSocket = socket => {
    if (!new URL(socket.url()).pathname.endsWith('/_blazor')) return;
    events.push('Blazor socket opened');
    socket.on('framesent', ({ payload }) => {
      if (payload.includes('OnRenderCompleted')) ready = true;
    });
    socket.on('close', () => events.push('Blazor socket closed'));
  };
  const onResponse = response => {
    const path = new URL(response.url()).pathname;
    if (path.startsWith('/_blazor') || path.endsWith('blazor.web.js') ||
        path.endsWith('.styles.css') || response.status() >= 400) {
      events.push(response.status() + ' ' + path);
    }
  };
  const onError = error => events.push('Page error: ' + error.name);
  page.on('websocket', onSocket);
  page.on('response', onResponse);
  page.on('pageerror', onError);
  try {
    await page.goto('/admin/roles');
    await expect(page).toHaveURL(origin + '/admin/roles');
    await expect(row(page, email).getByText('Вие', { exact: true })).toBeVisible();
    await expect(role(page, email)).toHaveText(adminRole);
    if (!beforeAction) return;
    await test.step('Confirm the first interactive Blazor render over WebSocket', async () => {
      await expect.poll(() => ready, { timeout: 10000,
        message: 'No Blazor render acknowledgement observed. Check the transport and server output.' }).toBe(true);
    });
  } catch (error) {
    const banner = await page.locator('#blazor-error-ui').isVisible().catch(() => false);
    console.log('Roles diagnostics:', events.join(' | '), 'Error banner visible:', banner);
    throw error;
  } finally {
    page.off('websocket', onSocket);
    page.off('response', onResponse);
    page.off('pageerror', onError);
  }
}

async function expectRoleMessage(page, type, message) {
  const main = page.getByRole('main');
  const feedback = main.getByRole('status').or(main.getByRole('alert'));
  try {
    await expect(feedback).toBeVisible();
    await expect(feedback).toContainText(message);
    await expect(main.getByRole(type)).toBeVisible();
  } catch (error) {
    console.log('Role action: Blazor error banner visible:', await page.locator('#blazor-error-ui').isVisible().catch(() => false));
    throw error;
  }
}

async function updateRole(page, grant) {
  await expect(role(page, member)).toHaveText(grant ? 'Потребител' : adminRole);
  const action = grant ? 'Направи администратор' : 'Отнеми администратор';
  await row(page, member).getByRole('button', { name: action, exact: true }).click();
  const result = grant ? 'вече е администратор.' : 'вече не е администратор.';
  await expectRoleMessage(page, 'status', member + ' ' + result);
  await expect(role(page, member)).toHaveText(grant ? adminRole : 'Потребител');
}

async function freshSession(browser, check) {
  const context = await browser.newContext({ baseURL: origin });
  try {
    await check(await context.newPage());
  } finally {
    await context.close();
  }
}

async function expectDenied(page) {
  await page.goto('/admin/roles');
  await expect(page.getByRole('heading', { name: 'Access denied', exact: true })).toBeVisible();
  await expect(page.getByRole('table')).toHaveCount(0);
  await verifySignedIn(page, displayName);
}

test.describe('Role management', () => {
  // One lifecycle in a disposable database. Do not retry mutations.
  test.describe.configure({ mode: 'serial', retries: 0, timeout: 60000 });
  test.beforeAll(async ({ browser, baseURL, request }) => {
    if (baseURL !== origin || process.env.MOVIEMATCH_ROLES_ISOLATED !== '1' ||
        !/;Database=MovieMatch_ROLES_[a-f0-9]{32};/.test(process.env.ConnectionStrings__DefaultConnection || '') ||
        !temporary || !password || password === temporary) throw new Error('Use node run-roles.cjs');
    await test.step('Verify the local server serves Blazor and the application styles', async () => {
      for (const [path, type] of [
        ['/_framework/blazor.web.js', /javascript/i],
        ['/MovieMatch.Web.styles.css', /text\/css/i],
      ]) {
        const response = await request.get(origin + path, { maxRedirects: 0 });
        const status = response.status();
        const contentType = response.headers()['content-type'] || '';
        await response.dispose();
        console.log('Roles preflight:', path, status, contentType);
        expect(status, path + ' HTTP status').toBe(200);
        expect(contentType, path + ' content type').toMatch(type);
      }
    });
    await freshSession(browser, async page => {
      await submitLogin(page, admin, temporary);
      await expect(page).toHaveURL(origin + '/Account/Manage/ChangePassword');
      await page.getByPlaceholder('Current password', { exact: true }).fill(temporary);
      await page.getByPlaceholder('New password', { exact: true }).fill(password);
      await page.getByPlaceholder('Confirm new password', { exact: true }).fill(password);
      await page.getByRole('button', { name: 'Update password' }).click();
      await expect(page.getByRole('alert').filter({ hasText: 'Your password has been changed successfully.' })).toBeVisible();
    });
  });

  test('AC-01.19 — Verify an administrator can access role management', async ({ page }) => {
    await test.step('Sign in as the initial administrator', () => signIn(page, admin, password));
    await test.step('Verify the roles table identifies the signed-in administrator', () => openRoles(page, admin));
  });

  test('AC-01.20 — Verify granting administrator privileges enables role management', async ({ page, browser }) => {
    await test.step('Register an ordinary member and verify access is denied', () => freshSession(browser, async tab => {
      await tab.goto('/Account/Register');
      await submitRegistration(tab, member, memberPassword, { displayName });
      await verifySignedIn(tab, displayName);
      await expectDenied(tab);
    }));
    await test.step('Grant administrator privileges to that member', async () => {
      await signIn(page, admin, password);
      await openRoles(page, admin, { beforeAction: true });
      await updateRole(page, true);
    });
    await test.step('Verify the promoted member can manage roles after a fresh login', () => freshSession(browser, async tab => {
      await signIn(tab, member, memberPassword);
      await openRoles(tab, member);
      await expect(row(tab, admin).getByRole('button', { name: 'Отнеми администратор' })).toBeVisible();
    }));
  });

  test('AC-01.21 — Verify revoking administrator privileges removes access after a fresh login', async ({ page, browser }) => {
    await test.step('Revoke the privileges granted to the test member', async () => {
      await signIn(page, admin, password);
      await openRoles(page, admin, { beforeAction: true });
      await updateRole(page, false);
    });
    await test.step('Verify the member can sign in but cannot manage roles', () => freshSession(browser, async tab => {
      await signIn(tab, member, memberPassword);
      await expectDenied(tab);
    }));
  });

  test('AC-01.22 — Verify the last administrator cannot lose administrator privileges', async ({ page, browser }) => {
    await test.step('Confirm exactly one administrator remains', async () => {
      await signIn(page, admin, password);
      await openRoles(page, admin, { beforeAction: true });
      await expect(page.locator('td[data-label="Роля"]').filter({ hasText: adminRole })).toHaveCount(1);
    });
    await test.step('Attempt removal and verify the specific refusal', async () => {
      await row(page, admin).getByRole('button', { name: 'Отнеми администратор', exact: true }).click();
      await expectRoleMessage(page, 'alert', 'Това е последният администратор и не може да загуби ролята си.');
      await expect(role(page, admin)).toHaveText(adminRole);
    });
    await test.step('Confirm the administrator retains access in a new session', () => freshSession(browser, async tab => {
      await signIn(tab, admin, password);
      await openRoles(tab, admin);
    }));
  });
});
