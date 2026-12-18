const { randomUUID } = require('node:crypto');
const { test, expect } = require('@playwright/test');
const { expectLoginPage, createDisplayName, submitRegistration, verifySignedIn } = require('./auth-helpers');

test.describe('Access Control', () => {
  test('AC-01.11 — Verify guests are redirected to login when accessing role management', async ({ page }) => {
    await test.step('Open role management directly as a guest', async () => {
      await page.goto('/admin/roles');
    });
    await test.step('Show the login form and keep the user list hidden', async () => {
      await expectLoginPage(page);
      await expect(page.getByRole('table')).toHaveCount(0);
    });
  });

  test('AC-01.12 — Verify regular users are denied access to role management', async ({ page }) => {
    const email = `regular-${randomUUID()}@example.test`;
    const displayName = createDisplayName();
    await test.step('Register and confirm the new account is signed in', async () => {
      await page.goto('/Account/Register');
      await submitRegistration(page, email, 'MovieMatch123', { displayName });
      await verifySignedIn(page, displayName);
    });
    await test.step('Open role management directly and verify access is denied', async () => {
      await page.goto('/admin/roles');
      await expect(page.getByRole('heading', { name: 'Access denied', exact: true })).toBeVisible();
      await expect(page.getByRole('table')).toHaveCount(0);
      await verifySignedIn(page, displayName);
    });
  });

  test('AC-01.14 — Verify guests can browse the catalog and view movie details', async ({ page }) => {
    const main = page.getByRole('main');
    const login = page.getByRole('banner').getByRole('link', { name: 'Вход', exact: true });

    await test.step('Open the home page as a guest and browse the catalog', async () => {
      await page.goto('/');
      await expect(login).toBeVisible();
      await main.getByRole('link', { name: 'Разгледай каталога' }).click();
      await expect(page).toHaveURL(/\/movies\/?(?:[?#]|$)/i);
      await expect(main.getByRole('heading', { level: 1, name: 'Каталог' })).toBeVisible();
      await expect(main.getByRole('searchbox', { name: 'Търси по заглавие' })).toBeVisible();
    });

    await test.step('Open a movie and verify its title and address match the catalog', async () => {
      const card = main.getByRole('link').filter({ has: page.getByRole('heading', { level: 2 }) }).first();
      await expect(card, 'The test catalog must contain at least one movie').toBeVisible();
      const title = await card.getByRole('heading', { level: 2 }).innerText();
      const href = await card.getAttribute('href');
      expect(href).toMatch(/^\/?movies\/\d+$/);
      const target = new URL(href, new URL("/", page.url()));
      await card.click();
      await expect(page).toHaveURL(target.href);
      await expect(main.getByRole('heading', { level: 1 })).toHaveText(title);
    });

    await test.step('Show the rating and public reviews or their empty states', async () => {
      const details = main.getByRole('article').filter({ has: page.getByRole('heading', { level: 1 }) });
      await expect(details.getByText(/^(?:[1-5][,.]\d от 5|Още няма оценки)$/)).toBeVisible();
      const reviews = main.getByRole('region', { name: /^Ревюта\s*\d+$/ });
      const heading = reviews.getByRole('heading', { level: 2 });
      await expect(heading).toBeVisible();
      const count = Number((await heading.innerText()).match(/\d+/)[0]);
      await expect(reviews.getByRole('article')).toHaveCount(count);
      if (count === 0) {
        await expect(reviews.getByText('Още няма ревюта за този филм.')).toBeVisible();
      } else {
        const text = reviews.getByRole('article').first().getByRole('paragraph');
        await expect(text).toBeVisible();
        await expect(text).toHaveText(/\S/);
      }
    });

    await test.step('Keep the guest signed out and offer login for personal actions', async () => {
      await expect(login).toBeVisible();
      const actions = main.getByRole('region', { name: 'Гледали ли сте го?' });
      await expect(actions.getByRole('link', { name: 'Вход', exact: true })).toBeVisible();
    });
  });

  test('AC-01.15 — Verify personal pages require guests to sign in', async ({ page }) => {
    for (const [label, path] of [['My lists', '/my-lists'], ['Recommendations', '/recommendations'], ['Profile', '/profile']]) {
      await test.step(`Redirect guests to login from ${label} (${path})`, async () => {
        await page.goto(path);
        await expectLoginPage(page);
      });
    }
  });
});
