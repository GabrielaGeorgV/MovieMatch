const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');
const { submitRegistration, verifySignedIn, createDisplayName } = require('./auth-helpers');
const button = (root, name) => root.getByRole('button', { name, exact: true });
const star = (page, n) => button(page, 'Оцени с ' + n + ' от 5');
const mine = page => page.locator('.review.is-mine');
const text = 'Силен сюжет и запомняща се музика.';
const wanted = 'Искам да гледам';

test.beforeEach(async ({ baseURL }) => {
  if (baseURL !== 'http://localhost:5217' || process.env.MOVIEMATCH_FEEDBACK_ISOLATED !== '1')
    throw new Error('Use node run-feedback.cjs in tests/e2e.');
});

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

async function openMovie(page, title, register = true) {
  await page.route('https://image.tmdb.org/**', route => route.abort());
  const displayName = createDisplayName();
  if (register) {
    await page.goto('/Account/Register');
    await submitRegistration(page, randomUUID() + '@example.test', 'Qa9!' + randomUUID(), { displayName });
    await verifySignedIn(page, displayName);
  }
  await page.goto('/movies?q=' + encodeURIComponent(title));
  const card = page.locator('.movie-card').filter({ has: page.getByRole('heading', { name: title, exact: true }) });
  await expect(card).toHaveCount(1);
  const href = await card.getAttribute('href');
  await openInteractive(page, new URL(href, 'http://localhost:5217/').href);
  await expect(page.locator('.details h1')).toHaveText(title);
  if (register) await expect(star(page, 1)).toBeVisible();
  return displayName;
}

async function rate(page, value) {
  await star(page, value).click();
  await expect(star(page, value)).toHaveAttribute('aria-pressed', 'true');
  await expect(button(page, 'Гледан')).toHaveAttribute('aria-pressed', 'true');
}
async function score(page, value, count) {
  await expect(page.locator('.rating .big-score')).toHaveText(value);
  await expect(page.locator('.rating .muted')).toHaveText(count === 1 ? '1 оценка' : count + ' оценки');
}
async function publish(page) {
  await page.locator('#review-text').fill(text);
  await button(page, 'Публикувай').click();
  await expect(mine(page).locator('p.text')).toHaveText(text);
  await expect(page.locator('.new-review')).toHaveCount(0);
}

test.describe('Ratings and reviews', () => {
  test('AC-02.01 — Verify changing a rating does not add a vote', async ({ page }) => {
    await test.step('Submit the minimum rating', async () => {
      await openMovie(page, 'Матрицата');
      await rate(page, 1);
      await score(page, '1,0', 1);
    });
    await test.step('Change to five stars and verify one saved vote', async () => {
      await rate(page, 5);
      await page.reload();
      await expect(star(page, 5)).toHaveAttribute('aria-pressed', 'true');
      await score(page, '5,0', 1);
    });
  });

  test('AC-02.02 — Verify two votes retain individual scores and produce the correct average', async ({ page, browser }) => {
    await test.step('Rate the film as the first member', async () => {
      await openMovie(page, 'Боен клуб');
      await rate(page, 2);
    });
    await test.step('Add a second vote and check both views', async () => {
      const other = await browser.newPage({ baseURL: 'http://localhost:5217' });
      try {
        await openMovie(other, 'Боен клуб');
        await expect(star(other, 2)).toHaveAttribute('aria-pressed', 'false');
        await rate(other, 5);
        await score(other, '3,5', 2);
        await page.reload();
        await expect(star(page, 2)).toHaveAttribute('aria-pressed', 'true');
        await score(page, '3,5', 2);
      } finally { await other.close(); }
    });
  });

  test('AC-02.03 — Verify removing a rating keeps the review and watched status', async ({ page }) => {
    await test.step('Rate and review the same film', async () => {
      await openMovie(page, 'Форест Гъмп');
      await rate(page, 4);
      await publish(page);
    });
    await test.step('Remove the rating and reload the film', async () => {
      await button(page, 'Изтрий оценката').click();
      await expect(page.locator('.rating strong')).toHaveText('Още няма оценки');
      await page.reload();
      await expect(mine(page).locator('p.text')).toHaveText(text);
      await expect(page.locator('.rating strong')).toHaveText('Още няма оценки');
      await expect(button(page, 'Гледан')).toHaveAttribute('aria-pressed', 'true');
    });
  });

  test('AC-02.04 — Verify guests can read a review posted without a rating', async ({ page, browser }) => {
    const title = 'Генезис';
    const author = await openMovie(page, title);
    await test.step('Publish without rating', async () => {
      await publish(page);
    });
    await test.step('Check public content and guest restrictions', async () => {
      const guest = await browser.newPage({ baseURL: 'http://localhost:5217' });
      try {
        await openMovie(guest, title, false);
        await expect(guest.locator('.review header strong')).toHaveText(author);
        await expect(guest.locator('.review p.text')).toHaveText(text);
        await expect(guest.locator('.rating strong')).toHaveText('Още няма оценки');
        await expect(guest.locator('.mine a').filter({ hasText: 'Вход' })).toBeVisible();
        await expect(guest.locator('.rating-input, .review-form, .review-actions')).toHaveCount(0);
      } finally { await guest.close(); }
    });
  });

  test('AC-02.05 — Verify editing a review does not create a duplicate', async ({ page }) => {
    await test.step('Publish the original review', async () => {
      await openMovie(page, 'Интерстелар');
      await publish(page);
    });
    await test.step('Save edits and verify one review after reload', async () => {
      await button(mine(page), 'Редактирай').click();
      const updated = 'Отлична музика и впечатляващ финал.';
      await page.locator('#review-text').fill(updated);
      await expect(page.locator('#review-count')).toHaveText(updated.length + ' / 2000');
      await button(page, 'Запази промените').click();
      await expect(mine(page).locator('p.text')).toHaveText(updated);
      await page.reload();
      await expect(page.locator('.review p.text')).toHaveText([updated]);
    });
  });

  test('AC-02.06 — Verify deleting a review keeps the rating', async ({ page }) => {
    await test.step('Rate and review the film', async () => {
      await openMovie(page, 'Титаник');
      await rate(page, 4);
      await publish(page);
    });
    const remove = button(mine(page), 'Изтрий');
    await test.step('Cancel deletion and check the original text', async () => {
      await remove.click();
      await button(mine(page), 'Отказ').click();
      await expect(mine(page).locator('.review-actions')).toBeVisible();
      await expect(mine(page).locator('p.text')).toHaveText(text);
    });
    await test.step('Confirm deletion and verify the rating remains', async () => {
      await remove.click();
      await button(mine(page).locator('.confirm'), 'Изтрий').click();
      await expect(page.locator('.new-review')).toBeVisible();
      await page.reload();
      await expect(page.locator('#reviews-title .count')).toHaveText('0');
      await score(page, '4,0', 1);
    });
  });

  test('AC-02.07 — Verify blank reviews are blocked and the limit is 2000 characters', async ({ page }) => {
    await openMovie(page, 'Паразит');
    const field = page.locator('#review-text');
    const submit = button(page, 'Публикувай');
    await test.step('Check empty, single-letter and blank input', async () => {
      await expect(submit).toBeDisabled();
      await field.fill('А');
      await expect(submit).toBeEnabled();
      await field.fill('   ');
      await expect(submit).toBeDisabled();
    });
    await test.step('Attempt a 2001st character and publish the maximum length', async () => {
      await expect(field).toHaveAttribute('maxlength', '2000');
      const limit = 'А'.repeat(2000);
      await field.fill(limit);
      await field.press('End');
      await field.press('x');
      await expect(field).toHaveValue(limit);
      await submit.click();
      await expect(mine(page).locator('p.text')).toHaveText(limit);
    });
  });
});

test.describe('Personal lists', () => {
  async function addToList(page, title) {
    await openMovie(page, title);
    await button(page, wanted).click();
    await expect(button(page, wanted)).toHaveAttribute('aria-pressed', 'true');
  }
  async function checkLists(page, counts, expected) {
    await expect(page.locator('.tabs .count')).toHaveText(counts);
    await expect(page.locator('.item-title')).toHaveText(expected);
  }

  test('AC-03.01 — Verify undo restores a removed watchlist entry', async ({ page }) => {
    await test.step('Save the film and open personal lists', async () => {
      await addToList(page, 'Матрицата');
      await openInteractive(page, '/my-lists');
      await checkLists(page, ['1', '0'], ['Матрицата']);
    });
    await test.step('Remove, undo and verify after reload', async () => {
      await button(page, 'Премахни от списъците').click();
      await button(page, 'Върни').click();
      await checkLists(page, ['1', '0'], ['Матрицата']);
      await page.reload();
      await checkLists(page, ['1', '0'], ['Матрицата']);
    });
  });

  test('AC-03.02 — Verify moving a film does not duplicate it', async ({ page }) => {
    await test.step('Move a saved film to watched', async () => {
      await addToList(page, 'Боен клуб');
      await button(page, 'Гледан').click();
      await expect(button(page, 'Гледан')).toHaveAttribute('aria-pressed', 'true');
    });
    await test.step('Check both lists for duplicates', async () => {
      await page.goto('/my-lists');
      await checkLists(page, ['0', '1'], []);
      await page.goto('/my-lists?tab=watched');
      await checkLists(page, ['0', '1'], ['Боен клуб']);
    });
  });

  test('AC-03.03 — Verify rating a saved film moves it to watched', async ({ page }) => {
    await test.step('Rate a film from the watchlist', async () => {
      await addToList(page, 'Титаник');
      await rate(page, 3);
    });
    await test.step('Check the watched list and both counts', async () => {
      await page.goto('/my-lists?tab=watched');
      await checkLists(page, ['0', '1'], ['Титаник']);
    });
  });
});
