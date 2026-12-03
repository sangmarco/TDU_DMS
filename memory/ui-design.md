---
name: ui-design
description: UI/UX Design Specification, Design System, Wireframes cho QLKTX
metadata:
  type: reference
---

# UI/UX Design Specification - Website QLKTX TDU

## Design Principles

| Nguyên Tắc | Mô Tả |
|------------|-------|
| **Clarity First** | Ưu tiên tính rõ ràng, dễ hiểu hơn là đẹp mắt |
| **Mobile-First** | Thiết kế 375px trước, scale lên desktop |
| **Accessibility by Default** | WCAG 2.1 AA baked vào mọi component |
| **Consistency** | Design system统一 across 3 portal (Admin, BQL, SV) |
| **Performance** | Lightweight, minimal JS, optimized assets |
| **Vietnamese Context** | Hỗ trợ tiếng Việt, format date/VNĐ, RTL-ready |

---

## Design Tokens (Design System)

### Color Palette

```scss
// _variables.scss - Bootstrap 5 Override

// Brand Colors
$brand-primary:       #1E40AF;  // Blue 800 - Trust, Education
$brand-primary-hover: #1E3A8A;  // Blue 900
$brand-primary-light: #DBEAFE;  // Blue 50
$brand-secondary:     #059669;  // Emerald 600 - Growth, Safety
$brand-accent:        #F59E0B;  // Amber 500 - Warning, Attention

// Semantic Colors (Light Mode)
$success:   #059669;  // Emerald 600
$info:      #0284C7;  // Sky 600
$warning:   #D97706;  // Amber 600
$danger:    #DC2626;  // Red 600

// Neutral Scale
$gray-50:   #F9FAFB;
$gray-100:  #F3F4F6;
$gray-200:  #E5E7EB;
$gray-300:  #D1D5DB;
$gray-400:  #9CA3AF;
$gray-500:  #6B7280;
$gray-600:  #4B5563;
$gray-700:  #374151;
$gray-800:  #1F2937;
$gray-900:  #111827;

// CSS Custom Properties (for Dark Mode)
:root {
  --color-primary: #1E40AF;
  --color-primary-hover: #1E3A8A;
  --color-primary-light: #DBEAFE;
  --color-secondary: #059669;
  --color-accent: #F59E0B;
  --color-success: #059669;
  --color-info: #0284C7;
  --color-warning: #D97706;
  --color-danger: #DC2626;
  
  --bg-primary: #FFFFFF;
  --bg-secondary: #F9FAFB;
  --bg-tertiary: #F3F4F6;
  --bg-hover: #F3F4F6;
  
  --text-primary: #111827;
  --text-secondary: #4B5563;
  --text-muted: #9CA3AF;
  --text-inverse: #FFFFFF;
  
  --border-light: #E5E7EB;
  --border-medium: #D1D5DB;
  --border-focus: #1E40AF;
  
  --shadow-sm: 0 1px 2px 0 rgb(0 0 0 / 0.05);
  --shadow-md: 0 4px 6px -1px rgb(0 0 0 / 0.1);
  --shadow-lg: 0 10px 15px -3px rgb(0 0 0 / 0.1);
  
  --radius-sm: 4px;
  --radius-md: 8px;
  --radius-lg: 12px;
  --radius-full: 9999px;
  
  --font-sans: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  --font-mono: 'JetBrains Mono', 'Fira Code', monospace;
}

// Dark Mode
@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) {
    --bg-primary: #111827;
    --bg-secondary: #1F2937;
    --bg-tertiary: #374151;
    --bg-hover: #374151;
    
    --text-primary: #F9FAFB;
    --text-secondary: #D1D5DB;
    --text-muted: #9CA3AF;
    
    --border-light: #374151;
    --border-medium: #4B5563;
  }
}

[data-theme="light"] { /* force light */ }
[data-theme="dark"] { /* force dark */ }
```

### Typography Scale

```scss
// Type Scale (Mobile-first, fluid with clamp)
$font-size-xs:   clamp(0.75rem, 0.7rem + 0.25vw, 0.875rem);   // 12-14px
$font-size-sm:   clamp(0.875rem, 0.825rem + 0.25vw, 1rem);     // 14-16px
$font-size-base: clamp(1rem, 0.925rem + 0.375vw, 1.125rem);    // 16-18px
$font-size-lg:   clamp(1.125rem, 1.025rem + 0.5vw, 1.25rem);   // 18-20px
$font-size-xl:   clamp(1.25rem, 1.125rem + 0.625vw, 1.5rem);   // 20-24px
$font-size-2xl:  clamp(1.5rem, 1.3rem + 1vw, 2rem);            // 24-32px
$font-size-3xl:  clamp(1.875rem, 1.5rem + 1.875vw, 3rem);      // 30-48px

$font-weight-normal:  400;
$font-weight-medium:  500;
$font-weight-semibold: 600;
$font-weight-bold:    700;

$line-height-tight:   1.25;
$line-height-normal:  1.5;
$line-height-relaxed: 1.75;
```

### Spacing System (4px base unit)

```scss
$spacer: 1rem; // 16px base
$spacers: (
  0: 0,
  1: 0.25rem,  // 4px
  2: 0.5rem,   // 8px
  3: 1rem,     // 16px
  4: 1.5rem,   // 24px
  5: 2rem,     // 32px
  6: 3rem,     // 48px
  7: 4rem,     // 64px
  8: 6rem,     // 96px
);
```

### Breakpoints

```scss
$grid-breakpoints: (
  xs: 0,
  sm: 576px,   // Mobile landscape / Small tablet
  md: 768px,   // Tablet portrait
  lg: 992px,   // Desktop small
  xl: 1200px,  // Desktop standard
  xxl: 1400px  // Desktop large
);
```

---

## Component Library

### 1. Button System

```html
<!-- Variants -->
<button class="btn btn-primary">Primary</button>
<button class="btn btn-secondary">Secondary</button>
<button class="btn btn-outline-primary">Outline</button>
<button class="btn btn-ghost">Ghost</button>
<button class="btn btn-danger">Danger</button>
<button class="btn btn-success">Success</button>

<!-- Sizes -->
<button class="btn btn-primary btn-sm">Small</button>
<button class="btn btn-primary">Default</button>
<button class="btn btn-primary btn-lg">Large</button>

<!-- States -->
<button class="btn btn-primary" disabled>Disabled</button>
<button class="btn btn-primary loading" aria-busy="true">
  <span class="spinner-border spinner-border-sm" aria-hidden="true"></span>
  Loading...
</button>
```

**SCSS Customization:**
```scss
.btn {
  font-weight: 500;
  border-radius: var(--radius-md);
  padding: 0.5rem 1rem;
  transition: all 0.15s ease;
  
  &:focus-visible {
    outline: 2px solid var(--border-focus);
    outline-offset: 2px;
  }
  
  &.btn-sm { padding: 0.375rem 0.75rem; font-size: 0.875rem; }
  &.btn-lg { padding: 0.75rem 1.5rem; font-size: 1.125rem; }
}

.btn-primary {
  background-color: var(--color-primary);
  border-color: var(--color-primary);
  &:hover:not(:disabled) { background-color: var(--color-primary-hover); border-color: var(--color-primary-hover); }
}

.btn-outline-primary {
  color: var(--color-primary);
  border-color: var(--color-primary);
  &:hover:not(:disabled) { background-color: var(--color-primary-light); }
}

.btn-ghost {
  background: transparent;
  border: 1px solid transparent;
  &:hover:not(:disabled) { background-color: var(--bg-hover); }
}
```

### 2. Form Controls

```html
<!-- Input with Label + Validation -->
<div class="form-floating mb-3">
  <input type="text" class="form-control" id="studentCode" 
         placeholder="SV001234" required aria-describedby="studentCode-error">
  <label for="studentCode">Mã sinh viên</label>
  <div id="studentCode-error" class="invalid-feedback" role="alert">
    Mã sinh viên là bắt buộc
  </div>
</div>

<!-- Select -->
<div class="form-floating mb-3">
  <select class="form-select" id="roomType" aria-label="Loại phòng">
    <option value="">Chọn loại phòng</option>
    <option value="1">Phòng đơn</option>
    <option value="2">Phòng đôi</option>
  </select>
  <label for="roomType">Loại phòng</label>
</div>

<!-- Date Picker (flatpickr) -->
<div class="form-floating mb-3">
  <input type="text" class="form-control datepicker" id="startDate" 
         placeholder="01/08/2024" data-date-format="d/m/Y">
  <label for="startDate">Ngày bắt đầu</label>
</div>

<!-- File Upload -->
<div class="form-floating mb-3">
  <input type="file" class="form-control" id="contractFile" accept=".pdf,.jpg,.png">
  <label for="contractFile" class="form-label">Tải lên hợp đồng</label>
  <div class="form-text">Chỉ chấp nhận PDF, JPG, PNG (tối đa 5MB)</div>
</div>
```

**Accessibility Notes:**
- `form-floating` pattern cho label animation
- `aria-describedby` link error message
- `role="alert"` trên error message
- `required` attribute + `aria-required="true"`

### 3. Table (Data Grid)

```html
<div class="table-responsive" role="region" aria-label="Danh sách sinh viên" tabindex="0">
  <table class="table table-hover table-striped align-middle" id="studentTable">
    <thead class="table-light">
      <tr>
        <th scope="col" style="width: 40px;">
          <input type="checkbox" class="form-check-input" id="selectAll" aria-label="Chọn tất cả">
        </th>
        <th scope="col" data-sort="studentCode">Mã SV <button class="btn btn-link btn-sm p-0" aria-label="Sắp xếp theo mã SV"><i class="bi bi-arrow-down-up"></i></button></th>
        <th scope="col" data-sort="fullName">Họ tên</th>
        <th scope="col" data-sort="email">Email</th>
        <th scope="col" data-sort="roomNumber">Phòng</th>
        <th scope="col" data-sort="status">Trạng thái</th>
        <th scope="col" style="width: 120px;">Thao tác</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><input type="checkbox" class="form-check-input" value="123" aria-label="Chọn sinh viên SV001234"></td>
        <td>SV001234</td>
        <td>Nguyễn Văn An</td>
        <td>an.nguyen@student.tdu.edu.vn</td>
        <td><span class="badge bg-primary">A-101</span></td>
        <td><span class="badge bg-success">Đang ở</span></td>
        <td>
          <div class="btn-group btn-group-sm" role="group">
            <button class="btn btn-outline-primary" data-bs-toggle="tooltip" title="Xem"><i class="bi bi-eye"></i></button>
            <button class="btn btn-outline-secondary" data-bs-toggle="tooltip" title="Sửa"><i class="bi bi-pencil"></i></button>
            <button class="btn btn-outline-danger" data-bs-toggle="tooltip" title="Xóa"><i class="bi bi-trash"></i></button>
          </div>
        </td>
      </tr>
    </tbody>
  </table>
</div>

<!-- Pagination -->
<nav aria-label="Phân trang danh sách sinh viên">
  <ul class="pagination pagination-sm justify-content-center">
    <li class="page-item disabled"><a class="page-link" href="#" aria-label="Trước">«</a></li>
    <li class="page-item active"><a class="page-link" href="#">1</a></li>
    <li class="page-item"><a class="page-link" href="#">2</a></li>
    <li class="page-item"><a class="page-link" href="#">3</a></li>
    <li class="page-item"><a class="page-link" href="#" aria-label="Tiếp">»</a></li>
  </ul>
</nav>
```

### 4. Card Component

```html
<!-- Room Card (Room Map) -->
<article class="room-card" data-room-id="101" tabindex="0" role="button" aria-label="Phòng A-101, Phòng đôi, Đang ở, 2/2 người">
  <div class="room-card-header">
    <span class="room-number">A-101</span>
    <span class="room-status-badge bg-success">Đang ở</span>
  </div>
  <div class="room-card-body">
    <div class="room-type"><i class="bi bi-people"></i> Phòng đôi</div>
    <div class="room-occupancy"><i class="bi bi-person-fill"></i> 2/2 người</div>
    <div class="room-price"><i class="bi bi-currency-dollar"></i> 1.000.000đ/tháng</div>
  </div>
  <div class="room-card-footer">
    <button class="btn btn-sm btn-outline-primary w-100" data-action="view-detail">Xem chi tiết</button>
  </div>
</article>

<style>
.room-card {
  border: 1px solid var(--border-light);
  border-radius: var(--radius-lg);
  background: var(--bg-primary);
  transition: box-shadow 0.2s, border-color 0.2s;
  
  &:hover, &:focus-within {
    box-shadow: var(--shadow-md);
    border-color: var(--color-primary);
  }
  
  &:focus-visible {
    outline: 2px solid var(--color-primary);
    outline-offset: 2px;
  }
}

.room-status-badge {
  font-size: 0.7rem;
  padding: 0.125rem 0.5rem;
  border-radius: var(--radius-full);
}
</style>
```

### 5. Modal Dialog

```html
<!-- Confirm Delete Modal -->
<div class="modal fade" id="deleteConfirmModal" tabindex="-1" aria-labelledby="deleteConfirmLabel" aria-hidden="true">
  <div class="modal-dialog modal-dialog-centered">
    <div class="modal-content">
      <div class="modal-header">
        <h5 class="modal-title" id="deleteConfirmLabel">Xác nhận xóa</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Đóng"></button>
      </div>
      <div class="modal-body">
        <p>Bạn có chắc chắn muốn xóa <strong>Phòng A-101</strong>?</p>
        <p class="text-danger small">Hành động này không thể hoàn tác. Phòng phải ở trạng thái "Trống" mới có thể xóa.</p>
      </div>
      <div class="modal-footer">
        <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Hủy</button>
        <button type="button" class="btn btn-danger" id="confirmDeleteBtn">Xóa</button>
      </div>
    </div>
  </div>
</div>
```

### 6. Alert/Toast Notifications

```html
<!-- Toast Container (top-right) -->
<div class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1080" aria-live="polite" aria-atomic="true">
  <div class="toast align-items-center text-bg-success border-0" role="alert" aria-live="assertive" aria-atomic="true">
    <div class="d-flex">
      <div class="toast-body"><i class="bi bi-check-circle-fill me-2"></i>Đăng ký phòng thành công!</div>
      <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Đóng"></button>
    </div>
  </div>
</div>

<!-- Inline Alert -->
<div class="alert alert-warning alert-dismissible fade show" role="alert">
  <i class="bi bi-exclamation-triangle-fill me-2"></i>
  <strong>Cảnh báo:</strong> Hợp đồng sẽ hết hạn trong 7 ngày. Vui lòng gia hạn sớm.
  <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Đóng"></button>
</div>
```

### 7. Badge/Status Indicators

```html
<!-- Status Badges -->
<span class="badge bg-success">Trống</span>
<span class="badge bg-primary">Đang ở</span>
<span class="badge bg-warning text-dark">Bảo trì</span>
<span class="badge bg-danger">Khóa</span>
<span class="badge bg-secondary">Chờ duyệt</span>
<span class="badge bg-info text-dark">Đã duyệt</span>

<!-- Pill Badges -->
<span class="badge rounded-pill bg-success">Đã thanh toán</span>
<span class="badge rounded-pill bg-warning text-dark">Chưa thanh toán</span>
<span class="badge rounded-pill bg-danger">Quá hạn</span>
```

---

## Page Layouts (Wireframe Structure)

### 1. Admin Layout

```
┌─────────────────────────────────────────────────────────────────┐
│  Top Navbar: Logo | Search | Notifications | User Menu          │
├──────────────┬──────────────────────────────────────────────────┤
│              │                                                  │
│  Sidebar     │  Main Content                                    │
│  (Collapsible)│  ┌──────────────────────────────────────────┐  │
│  - Dashboard │  │  Page Header: Title | Breadcrumb | Actions │  │
│  - Users     │  ├──────────────────────────────────────────┤  │
│    - Students│  │  Content Area: Tables, Forms, Cards        │  │
│    - BQL     │  │                                            │  │
│  - Rooms     │  │                                            │  │
│    - Areas   │  │                                            │  │
│    - Rooms   │  │                                            │  │
│    - Types   │  │                                            │  │
│  - Contracts │  │                                            │  │
│  - Invoices  │  │                                            │  │
│  - Reports   │  │                                            │  │
│  - Settings  │  │                                            │  │
│              │  └──────────────────────────────────────────┘  │
└──────────────┴──────────────────────────────────────────────────┘
```

### 2. BQL Layout (Similar, fewer menu items)

```
Sidebar: Dashboard | Students | Rooms | Contracts | Invoices | Maintenance | Notifications
```

### 3. Student Layout (Simplified)

```
Top Nav: Logo | Home | Tìm phòng | Đăng ký | Hợp đồng | Hóa đơn | Yêu cầu | Thông báo | Profile
Main: Single column, card-based, mobile-optimized
```

---

## Key Screens (User Flows)

### SV Flow: Đăng Ký Phòng
```
1. Login/Register → 2. Dashboard (Trạng thái) → 3. Tìm phòng (Filter) → 
4. Chi tiết phòng → 5. Form đăng ký (Kỳ, ưu tiên) → 6. Xác nhận → 7. Chờ duyệt → 
8. Xem hợp đồng → 9. Thanh toán → 10. Nhận phòng
```

**Màn hình chính:**
- **Dashboard SV**: Cards: Trạng thái đăng ký, Hợp đồng hiện tại, Hóa đơn cần thanh toán, Yêu cầu đang xử lý
- **Tìm phòng**: Sidebar filter (Khu, Loại, Tầng, Giá, Tiện nghi) + Grid Room Card + Map view toggle
- **Chi tiết phòng**: Gallery ảnh, Thiết bị, Giá, Phòng lân cận, Nút "Đăng ký"
- **Form đăng ký**: Stepper (1. Chọn kỳ → 2. Ưu tiên → 3. Xác nhận)
- **Hợp đồng**: PDF viewer, Nút ký điện tử, Lịch sử
- **Hóa đơn**: Tabs (Chưa TT, Đã TT, Quá hạn), Chi tiết điện/nước, QR thanh toán

### BQL Flow: Quản Lý Phòng & Duyệt Đăng Ký
```
Dashboard → Danh sách đăng ký (Filter: Kỳ, Trạng thái) → 
Chi tiết đăng ký → Phân phòng (Auto/Manual) → Tạo hợp đồng → 
Gửi thông báo → Theo dõi thanh toán
```

### Admin Flow: Cấu Hệ Thống
```
Dashboard → User Management (CRUD, Role) → System Config → Audit Log → Backup
```

---

## Responsive Behavior

| Component | Mobile (<576px) | Tablet (576-991px) | Desktop (≥992px) |
|-----------|-----------------|-------------------|------------------|
| **Sidebar** | Off-canvas drawer | Collapsible (icon only) | Expanded |
| **Tables** | Horizontal scroll / Card stack | Horizontal scroll | Full columns |
| **Forms** | Single column, stacked | 2-column grid | Multi-column |
| **Room Map** | List view (cards) | Grid 2-col | Grid 4-col + Map |
| **Modals** | Full screen (bottom sheet) | Centered, max-width 500px | Centered |
| **Navbar** | Hamburger menu | Condensed | Full |

---

## Accessibility Checklist (WCAG 2.1 AA)

### Perceivable
- [ ] Color contrast ≥ 4.5:1 (text), ≥ 3:1 (UI, large text)
- [ ] Text resize up to 200% without loss of function
- [ ] Images have alt text / decorative marked `aria-hidden="true"`
- [ ] Icons have text labels or `aria-label`
- [ ] Focus indicators visible (2px solid, offset 2px)
- [ ] Error messages announced (`role="alert"`, `aria-live`)

### Operable
- [ ] All functionality keyboard accessible
- [ ] No keyboard traps
- [ ] Skip to main content link
- [ ] Focus order logical (top→bottom, left→right)
- [ ] Timeout warnings (if any) with extend option
- [ ] Motion/animation reducible (`prefers-reduced-motion`)

### Understandable
- [ ] Language declared (`lang="vi"`)
- [ ] Consistent navigation/identification
- [ ] Form labels + instructions
- [ ] Error suggestions (not just "invalid")
- [ ] Confirmation for legal/financial actions

### Robust
- [ ] Valid HTML5 semantics
- [ ] ARIA roles only when native HTML insufficient
- [ ] Tested with NVDA/VoiceOver
- [ ] Compatible with zoom 200%, high contrast mode

---

## Icon System

**Library**: Bootstrap Icons (SVG, ~1.5KB gzipped)
```html
<!-- Usage -->
<i class="bi bi-house-door-fill" aria-hidden="true"></i>
<i class="bi bi-people" aria-hidden="true"></i>
<i class="bi bi-calendar-check" aria-hidden="true"></i>
<i class="bi bi-credit-card" aria-hidden="true"></i>
<i class="bi bi-tools" aria-hidden="true"></i>
<i class="bi bi-bell" aria-hidden="true"></i>
<i class="bi bi-gear" aria-hidden="true"></i>
<i class="bi bi-person" aria-hidden="true"></i>
<i class="bi bi-box-arrow-right" aria-hidden="true"></i>
<i class="bi bi-search" aria-hidden="true"></i>
<i class="bi bi-filter" aria-hidden="true"></i>
<i class="bi bi-download" aria-hidden="true"></i>
<i class="bi bi-upload" aria-hidden="true"></i>
<i class="bi bi-eye" aria-hidden="true"></i>
<i class="bi bi-pencil" aria-hidden="true"></i>
<i class="bi bi-trash" aria-hidden="true"></i>
<i class="bi bi-check-circle-fill" aria-hidden="true"></i>
<i class="bi bi-exclamation-triangle-fill" aria-hidden="true"></i>
<i class="bi bi-x-circle-fill" aria-hidden="true"></i>
```

---

## Animation & Motion

```scss
// Reduced motion support
@media (prefers-reduced-motion: reduce) {
  *, *::before, *::after {
    animation-duration: 0.01ms !important;
    animation-iteration-count: 1 !important;
    transition-duration: 0.01ms !important;
    scroll-behavior: auto !important;
  }
}

// Standard transitions
$transition-fast:  100ms ease;
$transition-base:  150ms ease;
$transition-slow:  250ms ease;

// Loading spinner
.spinner {
  border: 2px solid var(--border-light);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  width: 1rem; height: 1rem;
  animation: spin 0.6s linear infinite;
}

@keyframes spin { to { transform: rotate(360deg); } }
```

---

## File Structure (Assets)

```
wwwroot/
├── css/
│   ├── site.css           # Compiled from SCSS
│   ├── site.css.map
│   └── vendor/            # Flatpickr, DataTables, etc.
├── scss/
│   ├── _variables.scss    # Design tokens (override Bootstrap)
│   ├── _mixins.scss
│   ├── _components.scss   # Custom components
│   ├── _utilities.scss
│   ├── _layout.scss       # Page layouts
│   ├── _pages.scss        # Page-specific styles
│   └── site.scss          # Main entry
├── js/
│   ├── site.js            # Main app JS
│   ├── modules/
│   │   ├── room-map.js    # Room map interaction
│   │   ├── contract-sign.js
│   │   ├── invoice-payment.js
│   │   └── notification.js # SignalR client
│   └── vendor/            # Bootstrap, Flatpickr, Chart.js
├── images/
│   ├── logo.svg
│   ├── illustrations/
│   └── placeholders/
└── fonts/
    └── Inter/             # Self-hosted (optional)
```

---

## Handoff to Development (Antigravity → Codex)

### Component Spec Template
```markdown
## Component: RoomCard
**Props:**
- roomNumber: string (required)
- roomType: { name, capacity } (required)
- status: 'Available'|'Occupied'|'Maintenance'|'Locked' (required)
- occupancy: { current, max } (required)
- price: number (required)
- onClick: (roomId) => void

**States:**
- Default, Hover, Focus, Selected, Disabled

**A11y:**
- role="button", tabindex="0"
- aria-label="Phòng {roomNumber}, {roomType.name}, {status}, {current}/{max} người"
- Keyboard: Enter/Space = click

**Responsive:**
- Mobile: Full width card
- Desktop: Grid item, min-width 280px

**Variants:**
- Compact (for list view)
- Detailed (for map view with image)
```

---

## Liên Kết
- [[tech-stack]] - Bootstrap 5, SCSS
- [[actors-use-cases]] - Screen mapping to Use Cases
- [[api-design]] - Data shapes for components
- [[ai-collaboration]] - Antigravity role, component spec template