const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');
const { submitRegistration, verifySignedIn, createDisplayName } = require('./auth-helpers');
const button = (root, name) => root.getByRole('button', { name, exact: true });
const star = (page, n) => button(page, 'Оцени с ' + n + ' от 5');
async function openInteractive(page, path) {
  let ready = false;
  const observe = socket => {
    if (!new URL(socket.url()).pathname.endsWith('/_blazor')) return;
    socket.on('framesent', ({ payload }) => {
      if (payload.includes('OnRenderCompleted')) ready = true;
    });
  };
  page.on('websocket', observe);
  try {
    const response = await page.goto(path);
    expect(response?.status()).toBe(200);
    await expect.poll(() => ready, {
      message: 'Wait for the first Blazor interactive render before using controls',
      timeout: 15000,
    }).toBe(true);
  } finally {
    page.off('websocket', observe);
  }
}

const page2010 = '/recommendations?from=2010&to=2010';
const noMatches = 'Няма филми по тези ограничения';
const noPreferences = 'Кажете ни какво харесвате';

test.beforeEach(async ({ page, baseURL }) => {
  if (baseURL !== 'http://localhost:5218' || process.env.MM_DEMO_GROUP !== 'Recommendations')
    throw Error('Run node run-demo.cjs --recommendations');
  await page.route('https://image.tmdb.org/**', route => route.abort());
  const displayName = createDisplayName();
  await page.goto('/Account/Register');
  await submitRegistration(page, randomUUID() + '@example.test', 'Qa9!' + randomUUID(), { displayName });
  await verifySignedIn(page, displayName);
});

async function rateMatrix(page, value) {
  await page.goto('/movies?from=1999&to=1999');
  const card = page.locator('.movie-card').filter({ hasText: 'Матрицата' });
  await expect(card).toHaveCount(1);
  await openInteractive(page, new URL(await card.getAttribute('href'), page.url().split('/movies')[0] + '/').href);
  await expect(page.locator('.details h1')).toHaveText('Матрицата');
  await star(page, value).click();
  await expect(star(page, value)).toHaveAttribute('aria-pressed', 'true');
}

test.describe('Recommendations', () => {
  test('AC-05.01 — Verify new members see guidance before receiving recommendations', async ({ page }) => {
    await test.step('Open recommendations as a new member', async () => {
      await page.goto('/recommendations');
    });
    await test.step('Check guidance and empty results', async () => {
      await expect(page.locator('.state h2')).toHaveText(noPreferences);
      await expect(page.locator('.state a')).toHaveText(['Избери любими жанрове', 'Оцени филми от каталога']);
      await expect(page.locator('.rec-title')).toHaveCount(0);
    });
  });

  test('AC-05.02 — Verify three stars alone do not establish a preference', async ({ page }) => {
    await test.step('Give The Matrix three stars', async () => {
      await rateMatrix(page, 3);
    });
    await test.step('Check that no genre preference was inferred', async () => {
      await page.goto('/recommendations');
      await expect(page.locator('.state h2')).toHaveText(noPreferences);
      await expect(page.locator('.rec-title')).toHaveCount(0);
    });
  });

  test('AC-05.03 — Verify four stars yield an explained 67% genre match', async ({ page }) => {
    await test.step('Give four stars and limit results to 2010', async () => {
      await rateMatrix(page, 4);
      await page.goto(page2010);
    });
    await test.step('Check the title, matching genres and percentage', async () => {
      await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
      for (const genre of ['Екшън', 'Научна-фантастика'])
        await expect(page.locator('.rec .why')).toContainText('Харесали сте филми от жанра ' + genre);
      await expect(page.locator('.rec .match-text')).toContainText('67%');
    });
  });

  test('AC-05.04 — Verify the duration limit includes a 148-minute film', async ({ page }) => {
    await test.step('Exclude the 148-minute film at 147 minutes', async () => {
      await rateMatrix(page, 5);
      await page.goto(page2010 + '&max=147');
      await expect(page.locator('.state h2')).toHaveText(noMatches);
      await expect(page.locator('.rec-title')).toHaveCount(0);
    });
    await test.step('Include the film at the exact limit', async () => {
      await page.goto(page2010 + '&max=148');
      await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
    });
  });

  test('AC-05.05 — Verify watched films disappear from recommendations', async ({ page }) => {
    await test.step('Save a recommendation without dismissing it', async () => {
      await rateMatrix(page, 5);
      await openInteractive(page, page2010);
      await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
      await page.locator('.rec').getByRole('button', { name: /Искам да гледам/ }).click();
      await expect(page.locator('.rec .in-list')).toContainText('Искам да гледам');
    });
    await test.step('Mark it watched and check exclusion after reload', async () => {
      await button(page, 'Вече съм го гледал').click();
      await expect(page.locator('.state h2')).toHaveText(noMatches);
      await page.reload();
      await expect(page.locator('.state h2')).toHaveText(noMatches);
      await expect(page.locator('.rec-title')).toHaveCount(0);
    });
    await test.step('Confirm the film appears once in watched', async () => {
      await page.goto('/my-lists?tab=watched');
      await expect(page.locator('.item-title').filter({ hasText: 'Генезис' })).toHaveCount(1);
    });
  });
});
