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

test.describe('Movie catalog', () => {
  test('AC-04.01 — Verify partial title search', async ({ page }) => {
    await test.step('Search for a fragment of the title', async () => {
      await openInteractiveCatalog(page, '/movies');
      const search = page.getByRole('searchbox');
      await search.fill('Матриц');
      await expect(search).toHaveValue('Матриц');
      await page.getByRole('button', { name: 'Търси', exact: true }).click();
    });
    await test.step('Check the query and the matching film', async () => {
      await expect(page).toHaveURL(url => url.searchParams.get('q') === 'Матриц');
      await expect(titles(page)).toHaveText(['Матрицата']);
    });
  });

  test('AC-04.02 — Verify clearing filters restores the catalog', async ({ page }) => {
    await test.step('Search for a nonexistent title', async () => {
      await page.goto('/movies?q=NoSuchMovieQa99999');
      await expect(page.getByRole('heading', { name: 'Няма филми по тези критерии' })).toBeVisible();
      await expect(titles(page)).toHaveCount(0);
    });
    await test.step('Clear filters and check that films return', async () => {
      await page.getByRole('link', { name: 'Изчисти филтрите' }).click();
      await expect(page).toHaveURL(/\/movies\/?$/);
      await expect(page.getByRole('searchbox')).toHaveValue('');
      await expect(titles(page).first()).toBeVisible();
    });
  });

  test('AC-04.03 — Verify both films from the selected year appear', async ({ page }) => {
    await test.step('Limit the release year to 1999', async () => {
      await page.goto(year);
      await expect(titles(page)).toHaveCount(2);
    });
    await test.step('Check both titles and their release years', async () => {
      expect((await titles(page).allTextContents()).map(s => s.trim()).sort()).toEqual(['Боен клуб', 'Матрицата']);
      await expect(page.locator('.movie-card .meta')).toHaveText([/1999/, /1999/]);
    });
  });

  test('AC-04.04 — Verify the duration limit includes the exact boundary', async ({ page }) => {
    await test.step('Include the film at 136 minutes', async () => {
      await page.goto(year + '&max=136');
      await expect(titles(page)).toHaveText(['Матрицата']);
      await expect(page.locator('.movie-card .meta')).toContainText('136 мин');
    });
    await test.step('Exclude it at 135 minutes', async () => {
      await page.goto(year + '&max=135');
      await expect(page.getByRole('heading', { name: 'Няма филми по тези критерии' })).toBeVisible();
    });
  });

  test('AC-04.05 — Verify reversing duration order preserves the year range', async ({ page }) => {
    await test.step('Check ascending duration', async () => {
      await openInteractiveCatalog(page, year + '&sort=duration');
      await expect(titles(page)).toHaveText(['Матрицата', 'Боен клуб']);
    });
    await test.step('Reverse the sort and check both year limits', async () => {
      await page.getByRole('button', { name: /Смени на низходящ/ }).click();
      await expect(titles(page)).toHaveText(['Боен клуб', 'Матрицата']);
      for (const key of ['from', 'to']) expect(new URL(page.url()).searchParams.get(key)).toBe('1999');
    });
  });

  test('AC-04.06 — Verify an inverted year range is rejected', async ({ page }) => {
    await test.step('Request a start year later than the end year', async () => {
      await page.goto('/movies?from=2001&to=1999');
    });
    await test.step('Check the warning and empty results', async () => {
      await expect(page.getByRole('alert')).toContainText('Избери валиден период');
      await expect(titles(page)).toHaveCount(0);
    });
  });

  test('AC-04.07 — Verify movie details match the selected film', async ({ page }) => {
    await test.step('Open The Matrix from the 1999 catalog', async () => {
      await page.goto(year);
      await page.locator('.movie-card').filter({ hasText: 'Матрицата' }).click();
      await expect(page).toHaveURL(/\/movies\/\d+$/);
    });
    await test.step('Check the title, year, duration and genre', async () => {
      const film = page.locator('article.details');
      await expect(film.locator('h1')).toHaveText('Матрицата');
      await expect(film.locator('.facts span')).toHaveText(['1999', '2 ч 16 мин']);
      await expect(film.locator('.genres')).toContainText('Екшън');
    });
  });

  test('AC-04.08 — Verify a missing film offers a way back to the catalog', async ({ page }) => {
    await test.step('Open an unknown movie ID', async () => {
      await page.goto('/movies/999999');
      await expect(page.getByRole('heading', { name: 'Филмът не е намерен' })).toBeVisible();
    });
    await test.step('Return to a populated catalog', async () => {
      await page.getByRole('link', { name: 'Към каталога' }).click();
      await expect(page).toHaveURL(/\/movies\/?$/);
      await expect(titles(page).first()).toBeVisible();
    });
  });
});
