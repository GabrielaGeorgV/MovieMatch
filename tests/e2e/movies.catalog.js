const { test, expect } = require('@playwright/test');
const year = '/movies?from=1999&to=1999';
const titles = page => page.locator('.movie-card .title');

// The server renders the controls before Blazor attaches event handlers.
// Wait for the first acknowledged interactive render, as in admin.roles.js.
async function openInteractiveCatalog(page, path) {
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
      message: 'Wait for the first Blazor interactive render before using catalog controls',
      timeout: 15000,
    }).toBe(true);
    await expect(titles(page).first()).toBeVisible();
  } finally {
    page.off('websocket', observe);
  }
}

test.beforeEach(async ({ page, baseURL }) => {
  if (baseURL !== 'http://localhost:5216' || !process.env.MOVIEMATCH_CATALOG_ISOLATED)
    throw new Error('Run node run-catalog.cjs from tests/e2e.');
  // The tests verify catalog data, not external poster availability.
  await page.route('https://image.tmdb.org/**', route => route.abort());
});

test('AC-04.01 — Find a film by part of its title', async ({ page }) => {
  await openInteractiveCatalog(page, '/movies');
  const search = page.getByRole('searchbox');
  await search.fill('Матриц');
  await expect(search).toHaveValue('Матриц');
  await page.getByRole('button', { name: 'Търси', exact: true }).click();
  await expect(page).toHaveURL(url => url.searchParams.get('q') === 'Матриц');
  await expect(titles(page)).toHaveText(['Матрицата']);
});

test('AC-04.02 — Recover from an empty search by clearing filters', async ({ page }) => {
  await page.goto('/movies?q=NoSuchMovieQa99999');
  await expect(page.getByRole('heading', { name: 'Няма филми по тези критерии' })).toBeVisible();
  await expect(titles(page)).toHaveCount(0);
  await page.getByRole('link', { name: 'Изчисти филтрите' }).click();
  await expect(page).toHaveURL(/\/movies\/?$/);
  await expect(page.getByRole('searchbox')).toHaveValue('');
  await expect(titles(page).first()).toBeVisible();
});

test('AC-04.03 — Include both boundaries of a single-year filter', async ({ page }) => {
  await page.goto(year);
  await expect(titles(page)).toHaveCount(2);
  expect((await titles(page).allTextContents()).map(s => s.trim()).sort()).toEqual(['Боен клуб', 'Матрицата']);
  await expect(page.locator('.movie-card .meta')).toHaveText([/1999/, /1999/]);
});

test('AC-04.04 — Apply an inclusive duration limit within a year', async ({ page }) => {
  await page.goto(year + '&max=136');
  await expect(titles(page)).toHaveText(['Матрицата']);
  await expect(page.locator('.movie-card .meta')).toContainText('136 мин');
  await page.goto(year + '&max=135');
  await expect(page.getByRole('heading', { name: 'Няма филми по тези критерии' })).toBeVisible();
});

test('AC-04.05 — Reverse duration sorting without losing year filters', async ({ page }) => {
  await openInteractiveCatalog(page, year + '&sort=duration');
  await expect(titles(page)).toHaveText(['Матрицата', 'Боен клуб']);
  await page.getByRole('button', { name: /Смени на низходящ/ }).click();
  await expect(titles(page)).toHaveText(['Боен клуб', 'Матрицата']);
  for (const key of ['from', 'to']) expect(new URL(page.url()).searchParams.get(key)).toBe('1999');
});

test('AC-04.06 — Reject an inverted year range', async ({ page }) => {
  await page.goto('/movies?from=2001&to=1999');
  await expect(page.getByRole('alert')).toContainText('Избери валиден период');
  await expect(titles(page)).toHaveCount(0);
});

test('AC-04.07 — Verify film metadata after opening a catalog card', async ({ page }) => {
  await page.goto(year);
  await page.locator('.movie-card').filter({ hasText: 'Матрицата' }).click();
  await expect(page).toHaveURL(/\/movies\/\d+$/);
  const film = page.locator('article.details');
  await expect(film.locator('h1')).toHaveText('Матрицата');
  await expect(film.locator('.facts span')).toHaveText(['1999', '2 ч 16 мин']);
  await expect(film.locator('.genres')).toContainText('Екшън');
});

test('AC-04.08 — Navigate back from a missing film', async ({ page }) => {
  await page.goto('/movies/999999');
  await expect(page.getByRole('heading', { name: 'Филмът не е намерен' })).toBeVisible();
  await page.getByRole('link', { name: 'Към каталога' }).click();
  await expect(page).toHaveURL(/\/movies\/?$/);
  await expect(titles(page).first()).toBeVisible();
});
