import { test, expect, type Page } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const directory = path.dirname(fileURLToPath(import.meta.url));
const environmentFile = path.resolve(directory, '../../.env');
const localEnvironment = fs.existsSync(environmentFile)
  ? Object.fromEntries(fs.readFileSync(environmentFile, 'utf8').split(/\r?\n/)
      .filter(line => line && !line.startsWith('#') && line.includes('='))
      .map(line => [line.slice(0, line.indexOf('=')), line.slice(line.indexOf('=') + 1)]))
  : {};
const password = process.env.DEMO_PASSWORD || localEnvironment.DEMO_PASSWORD;
const api = process.env.API_URL || 'http://127.0.0.1:5100';
if (!['localhost', '127.0.0.1'].includes(new URL(api).hostname)) throw new Error('Run these checks only against a disposable local demo.');

async function login(page: Page, email: string, displayName: string) {
  await page.getByRole('button', { name: 'Giriş Yap', exact: true }).click();
  await page.getByPlaceholder('E-posta adresi').fill(email);
  await page.getByPlaceholder('Şifre', { exact: true }).fill(password!);
  await page.locator('form button[type="submit"]').click();
  await expect(page.locator('nav').getByText(displayName, { exact: true })).toBeVisible();
}

async function capture(page: Page, name: string) {
  if (process.env.CAPTURE_PORTFOLIO !== '1') return;
  const assets = path.resolve(directory, '../../docs/assets');
  fs.mkdirSync(assets, { recursive: true });
  const studioImage = page.locator('.studio-modal img');
  if (await studioImage.count()) {
    await expect.poll(() => studioImage.evaluate((image: HTMLImageElement) => image.complete && image.naturalWidth > 0), { timeout: 25_000 }).toBeTruthy();
  }
  await page.locator('.toast').waitFor({ state: 'hidden' });
  await page.screenshot({ path: path.join(assets, name + '.png') });
}

test('customized mixed-store checkout uses server prices and creates two packages', async ({ page, request }) => {
  test.skip(!password, 'Set DEMO_PASSWORD or generate the private local .env.');
  const response = await request.get(api + '/api/products');
  expect(response.ok()).toBeTruthy();
  const products = await response.json();
  const notebook = products.find((p: any) => p.name.includes('Defter') && p.stock > 0);
  const wallet = products.find((p: any) => p.name.includes('Kartlık') && p.stock > 0);
  expect(notebook).toBeTruthy();
  expect(wallet).toBeTruthy();
  await page.goto('/');
  await expect(page.getByRole('heading', { name: /Tüm Koleksiyon/ })).toBeVisible();
  await page.getByRole('heading', { name: /Öne Çıkan/ }).scrollIntoViewIfNeeded();
  await capture(page, 'catalogue');
  await login(page, 'musteri@sinirlicarsi.com', 'Demo Müşteri');
  const notebookCard = page.locator('article.card').filter({ has: page.getByRole('heading', { name: notebook.name, exact: true }) }).last();
  await notebookCard.getByRole('button', { name: 'Özelleştir', exact: true }).click();
  await page.getByPlaceholder('İsme özel baskı / kazıma yazısı (+75 ₺)').fill('Özel Seri');
  await page.locator('.studio-modal select').selectOption('Premium');
  await page.getByRole('checkbox', { name: /Özel Atölye Hediye Paketi/ }).check();
  await capture(page, 'customization');
  await page.locator('.studio-modal').getByRole('button', { name: /Sepete Ekle/ }).click();
  await page.locator('.drawer').getByRole('button', { name: '✕', exact: true }).click();
  const walletCard = page.locator('article.card').filter({ has: page.getByRole('heading', { name: wallet.name, exact: true }) }).last();
  await walletCard.getByRole('button', { name: 'Sepete Ekle', exact: true }).click();
  await page.getByRole('button', { name: /Sepet \(2\)/ }).click();
  await expect(page.locator('.drawer').getByRole('heading', { name: /Sepetim \(2\)/ })).toBeVisible();
  await page.getByRole('button', { name: /Ödemeye Geç/ }).click();
  await expect(page.getByText(/Gerçek ödeme alınmaz/)).toBeVisible();
  await page.getByRole('button', { name: /Test Bilgilerini Doldur/ }).click();
  const orderResponse = page.waitForResponse(r => new URL(r.url()).pathname === '/api/orders' && r.request().method() === 'POST');
  await page.getByRole('button', { name: /Demo Siparişini Onayla/ }).click();
  const order = await (await orderResponse).json();
  expect(order.vendorOrders).toHaveLength(2);
  expect(order.totalAmount).toBe(notebook.price + wallet.price + 75 + 120 + 45);
  await expect(page.getByRole('heading', { name: /Demo Sipariş Oluşturuldu/ })).toBeVisible();
  await page.getByRole('heading', { name: /Demo Sipariş Oluşturuldu/ }).scrollIntoViewIfNeeded();
  await capture(page, 'order-split');
});

test('seller sees their own order workspace', async ({ page }) => {
  test.skip(!password, 'Set DEMO_PASSWORD or generate the private local .env.');
  await page.goto('/');
  await login(page, 'satici1@sinirlicarsi.com', 'Elif Kaya');
  await page.getByRole('button', { name: /Mağaza Siparişleri/ }).click();
  await expect(page.getByRole('heading', { name: /Mağaza Siparişleri, Kargo/ })).toBeVisible();
  await expect(page.locator('.modal-backdrop').getByText('Anadolu Atölye', { exact: true }).first()).toBeVisible();
  await expect(page.locator('.modal-backdrop').getByText('Zanaat Han', { exact: true })).toHaveCount(0);
  await capture(page, 'seller-orders');
});

test('mobile catalogue has no horizontal overflow', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/');
  await expect(page.getByRole('heading', { name: /El Yapımı/ })).toBeVisible();
  const size = await page.evaluate(() => ({ document: document.documentElement.scrollWidth, viewport: innerWidth }));
  expect(size.document).toBeLessThanOrEqual(size.viewport + 1);
});
