import { test, expect } from '@playwright/test';

test.describe('RoomType Management (Admin)', () => {
  test.beforeEach(async ({ page }) => {
    // Login as Admin
    await page.goto('/Account/Login');
    await page.fill('#UserName', 'admin');
    await page.fill('#Password', 'Admin@123');
    await page.click('button[type="submit"]');
    await expect(page).toHaveURL('/Admin');
  });

  test('should display RoomType list', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Check page title
    await expect(page.locator('h1')).toContainText('Loại phòng');

    // Check table headers
    await expect(page.locator('th[data-sort="code"]')).toContainText('Mã');
    await expect(page.locator('th[data-sort="name"]')).toContainText('Tên');
    await expect(page.locator('th[data-sort="capacity"]')).toContainText('Sức chứa');
    await expect(page.locator('th[data-sort="baseprice"]')).toContainText('Giá cơ bản');

    // Check seeded data exists
    await expect(page.locator('table tbody tr')).toHaveCountGreaterOrEqual(4);
  });

  test('should create new RoomType', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Click create button
    await page.click('a[href="/Admin/RoomType/Create"]');
    await expect(page).toHaveURL('/Admin/RoomType/Create');
    await expect(page.locator('h1')).toContainText('Thêm loại phòng');

    // Fill form
    const testCode = `TEST_${Date.now()}`;
    await page.fill('#Code', testCode);
    await page.fill('#Name', 'Phòng test E2E');
    await page.fill('#Capacity', '2');
    await page.fill('#BasePrice', '1200000');
    await page.fill('#Description', 'Tạo từ test E2E');
    await page.check('#IsActive');

    // Submit
    await page.click('button[type="submit"]:has-text("Tạo loại phòng")');

    // Verify success
    await expect(page.locator('.alert-success')).toContainText('Tạo loại phòng thành công');
    await expect(page).toHaveURL('/Admin/RoomType');

    // Verify in list
    await expect(page.locator(`tbody tr:has-text("${testCode}")`)).toBeVisible();
  });

  test('should show validation error for duplicate code', async ({ page }) => {
    await page.goto('/Admin/RoomType/Create');

    // Try to create with existing code (SINGLE)
    await page.fill('#Code', 'SINGLE');
    await page.fill('#Name', 'Phòng đơn test');
    await page.fill('#Capacity', '1');
    await page.fill('#BasePrice', '1000000');
    await page.click('button[type="submit"]:has-text("Tạo loại phòng")');

    // Verify error
    await expect(page.locator('.alert-danger, .invalid-feedback')).toContainText('đã tồn tại');
  });

  test('should edit existing RoomType', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Find and click edit on SINGLE row
    const singleRow = page.locator('tbody tr:has-text("SINGLE")');
    await singleRow.locator('a[href*="/Edit/"]').click();

    await expect(page).toHaveURL(/\/Admin\/RoomType\/Edit\/\d+/);
    await expect(page.locator('h1')).toContainText('Chỉnh sửa');

    // Update name
    await page.fill('#Name', 'Phòng đơn (Updated)');
    await page.fill('#BasePrice', '1600000');

    // Submit
    await page.click('button[type="submit"]:has-text("Lưu thay đổi")');

    // Verify success
    await expect(page.locator('.alert-success')).toContainText('Cập nhật loại phòng thành công');

    // Verify update in list
    await expect(page.locator('tbody tr:has-text("Phòng đơn (Updated)")')).toBeVisible();
  });

  test('should view RoomType details', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Click details on first row
    await page.locator('tbody tr').first().locator('a[href*="/Details/"]').click();

    await expect(page).toHaveURL(/\/Admin\/RoomType\/Details\/\d+/);
    await expect(page.locator('h1')).toContainText('Chi tiết');
    await expect(page.locator('code')).toBeVisible(); // Code display
  });

  test('should activate/deactivate RoomType', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Find a room type that has no rooms (TEST_* from previous test)
    const testRow = page.locator('tbody tr:has-text("TEST_")').first();

    if (await testRow.count() > 0) {
      // Click deactivate
      await testRow.locator('form[action*="/Activate/"] button').click();

      // Wait for reload
      await page.waitForLoadState('networkidle');

      // Verify deactivated badge
      await expect(testRow.locator('.badge.bg-secondary')).toContainText('Ngừng');

      // Reactivate
      await testRow.locator('form[action*="/Activate/"] button').click();
      await page.waitForLoadState('networkidle');

      // Verify activated badge
      await expect(testRow.locator('.badge.bg-success')).toContainText('Hoạt động');
    }
  });

  test('should filter and search RoomTypes', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Search by code
    await page.fill('#search', 'SINGLE');
    await page.click('button:has-text("Lọc")');

    await expect(page.locator('tbody tr')).toHaveCount(1);
    await expect(page.locator('tbody tr:has-text("SINGLE")')).toBeVisible();

    // Clear search
    await page.click('a:has-text("Xóa lọc")');
    await expect(page.locator('tbody tr')).toHaveCountGreaterOrEqual(4);

    // Filter by status
    await page.selectOption('#isActive', 'false');
    await page.click('button:has-text("Lọc")');

    // Should show only inactive (if any)
    const rows = page.locator('tbody tr');
    for (const row of await rows.all()) {
      await expect(row.locator('.badge.bg-secondary')).toBeVisible();
    }
  });

  test('should sort table columns', async ({ page }) => {
    await page.goto('/Admin/RoomType');

    // Click Name header to sort
    await page.click('th[data-sort="name"] a');
    await page.waitForLoadState('networkidle');

    // Verify sort direction indicator
    await expect(page.locator('th[data-sort="name"] .bi-arrow-down, th[data-sort="name"] .bi-arrow-up')).toBeVisible();

    // Click again to reverse
    await page.click('th[data-sort="name"] a');
    await page.waitForLoadState('networkidle');
  });
});

test.describe('RoomType API Endpoints', () => {
  test('CheckCode API returns valid for unique code', async ({ request }) => {
    const response = await request.get('/Admin/RoomType/CheckCode?code=API_TEST_UNIQUE');
    expect(response.ok()).toBeTruthy();

    const data = await response.json();
    expect(data.valid).toBe(true);
  });

  test('CheckCode API returns invalid for existing code', async ({ request }) => {
    const response = await request.get('/Admin/RoomType/CheckCode?code=SINGLE');
    expect(response.ok()).toBeTruthy();

    const data = await response.json();
    expect(data.valid).toBe(false);
  });

  test('SelectList API returns active room types', async ({ request }) => {
    const response = await request.get('/Admin/RoomType/SelectList');
    expect(response.ok()).toBeTruthy();

    const data = await response.json();
    expect(Array.isArray(data)).toBe(true);
    expect(data.length).toBeGreaterOrEqual(4);
    expect(data[0]).toHaveProperty('id');
    expect(data[0]).toHaveProperty('code');
    expect(data[0]).toHaveProperty('name');
  });
});