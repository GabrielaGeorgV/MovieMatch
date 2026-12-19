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

test('AC-05.01 — Guide a new member without preferences to the profile and catalog', async ({ page }) => {
  await page.goto('/recommendations');
  await expect(page.locator('.state h2')).toHaveText(noPreferences);
  await expect(page.locator('.state a')).toHaveText(['Избери любими жанрове', 'Оцени филми от каталога']);
  await expect(page.locator('.rec-title')).toHaveCount(0);
});

test('AC-05.02 — Three stars alone do not establish a genre preference', async ({ page }) => {
  await rateMatrix(page, 3);
  await page.goto('/recommendations');
  await expect(page.locator('.state h2')).toHaveText(noPreferences);
  await expect(page.locator('.rec-title')).toHaveCount(0);
});

test('AC-05.03 — Four stars produce an explained two-of-three genre match', async ({ page }) => {
  await rateMatrix(page, 4);
  await page.goto(page2010);
  await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
  for (const genre of ['Екшън', 'Научна-фантастика'])
    await expect(page.locator('.rec .why')).toContainText('Харесали сте филми от жанра ' + genre);
  await expect(page.locator('.rec .match-text')).toContainText('67%');
});

test('AC-05.04 — Apply the inclusive 148-minute limit to the 2010 recommendations', async ({ page }) => {
  await rateMatrix(page, 5);
  await page.goto(page2010 + '&max=147');
  await expect(page.locator('.state h2')).toHaveText(noMatches);
  await expect(page.locator('.rec-title')).toHaveCount(0);
  await page.goto(page2010 + '&max=148');
  await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
});

test('AC-05.05 — Keep a watchlisted recommendation and exclude it after watching', async ({ page }) => {
  await rateMatrix(page, 5);
  await openInteractive(page, page2010);
  await expect(page.locator('.rec-title')).toHaveText(['Генезис']);
  await page.locator('.rec').getByRole('button', { name: /Искам да гледам/ }).click();
  await expect(page.locator('.rec .in-list')).toContainText('Искам да гледам');
  await button(page, 'Вече съм го гледал').click();
  await expect(page.locator('.state h2')).toHaveText(noMatches);
  await page.reload();
  await expect(page.locator('.state h2')).toHaveText(noMatches);
  await expect(page.locator('.rec-title')).toHaveCount(0);
  await page.goto('/my-lists?tab=watched');
  await expect(page.locator('.item-title').filter({ hasText: 'Генезис' })).toHaveCount(1);
});
