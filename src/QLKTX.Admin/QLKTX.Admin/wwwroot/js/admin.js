// QLKTX Admin JavaScript

document.addEventListener('DOMContentLoaded', function() {
    initSidebar();
    initTooltips();
    initDropdowns();
    initTables();
    initForms();
    initNotifications();
});

/* Sidebar Toggle */
function initSidebar() {
    const sidebar = document.getElementById('sidebar');
    const sidebarToggle = document.getElementById('sidebarToggle');
    const mainContent = document.querySelector('.main-content');

    if (sidebarToggle && sidebar) {
        sidebarToggle.addEventListener('click', function() {
            sidebar.classList.toggle('show');
            document.body.classList.toggle('sidebar-open');
        });
    }

    // Close sidebar when clicking outside on mobile
    document.addEventListener('click', function(e) {
        if (window.innerWidth < 992) {
            if (!sidebar.contains(e.target) && !sidebarToggle.contains(e.target)) {
                sidebar.classList.remove('show');
                document.body.classList.remove('sidebar-open');
            }
        }
    });

    // Handle resize
    window.addEventListener('resize', function() {
        if (window.innerWidth >= 992) {
            sidebar.classList.remove('show');
            document.body.classList.remove('sidebar-open');
        }
    });
}

/* Bootstrap Tooltips */
function initTooltips() {
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function(tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
}

/* Dropdowns */
function initDropdowns() {
    // Auto-close dropdowns when clicking outside
    document.addEventListener('click', function(e) {
        if (!e.target.closest('.dropdown')) {
            document.querySelectorAll('.dropdown-menu.show').forEach(function(menu) {
                bootstrap.Dropdown.getInstance(menu)?.hide();
            });
        }
    });
}

/* Tables */
function initTables() {
    // Add loading state to table rows with data-action
    document.querySelectorAll('[data-action]').forEach(function(el) {
        el.addEventListener('click', function(e) {
            if (this.tagName === 'A' || this.tagName === 'BUTTON') {
                const action = this.dataset.action;
                if (action === 'delete' && !confirm('Bạn có chắc chắn muốn xóa?')) {
                    e.preventDefault();
                    return false;
                }
                showLoading(this);
            }
        });
    });

    // Sortable table headers
    document.querySelectorAll('th[data-sort]').forEach(function(th) {
        th.style.cursor = 'pointer';
        th.addEventListener('click', function() {
            const table = this.closest('table');
            const column = this.cellIndex;
            const currentSort = this.dataset.sortDirection || 'asc';
            const newSort = currentSort === 'asc' ? 'desc' : 'asc';

            // Update UI
            table.querySelectorAll('th[data-sort]').forEach(h => {
                h.dataset.sortDirection = '';
                h.classList.remove('sort-asc', 'sort-desc');
            });
            this.dataset.sortDirection = newSort;
            this.classList.add(newSort === 'asc' ? 'sort-asc' : 'sort-desc');

            // Sort rows
            const tbody = table.querySelector('tbody');
            const rows = Array.from(tbody.querySelectorAll('tr'));
            rows.sort((a, b) => {
                const aVal = a.cells[column].textContent.trim();
                const bVal = b.cells[column].textContent.trim();
                return newSort === 'asc'
                    ? aVal.localeCompare(bVal, undefined, { numeric: true })
                    : bVal.localeCompare(aVal, undefined, { numeric: true });
            });
            rows.forEach(row => tbody.appendChild(row));
        });
    });
}

/* Forms */
function initForms() {
    // Auto-submit on enter for search forms
    document.querySelectorAll('form[data-auto-submit]').forEach(function(form) {
        form.addEventListener('keypress', function(e) {
            if (e.key === 'Enter' && e.target.tagName !== 'TEXTAREA') {
                e.preventDefault();
                form.submit();
            }
        });
    });

    // File input preview
    document.querySelectorAll('input[type="file"][data-preview]').forEach(function(input) {
        input.addEventListener('change', function() {
            const previewId = this.dataset.preview;
            const preview = document.getElementById(previewId);
            if (preview && this.files[0]) {
                const reader = new FileReader();
                reader.onload = function(e) {
                    preview.src = e.target.result;
                    preview.style.display = 'block';
                };
                reader.readAsDataURL(this.files[0]);
            }
        });
    });

    // Confirm delete buttons
    document.querySelectorAll('[data-confirm]').forEach(function(el) {
        el.addEventListener('click', function(e) {
            const message = this.dataset.confirm || 'Bạn có chắc chắn?';
            if (!confirm(message)) {
                e.preventDefault();
                return false;
            }
        });
    });
}

/* Notifications */
function initNotifications() {
    // SignalR connection for real-time notifications
    if (typeof signalR !== 'undefined') {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/notifications", {
                accessTokenFactory: () => sessionStorage.getItem('accessToken') || ''
            })
            .withAutomaticReconnect()
            .build();

        connection.on("ReceiveNotification", function(notification) {
            showNotification(notification);
            updateNotificationCount();
        });

        connection.start().catch(function(err) {
            console.error('SignalR connection error:', err);
        });

        window.notificationConnection = connection;
    }
}

function showNotification(notification) {
    // Create toast
    const toastContainer = document.getElementById('toast-container') || createToastContainer();
    const toast = document.createElement('div');
    toast.className = 'toast align-items-center text-white bg-primary border-0';
    toast.setAttribute('role', 'alert');
    toast.innerHTML = `
        <div class="d-flex">
            <div class="toast-body">
                <strong>${notification.title}</strong><br>
                ${notification.message}
            </div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
        </div>
    `;
    toastContainer.appendChild(toast);
    const bsToast = new bootstrap.Toast(toast, { delay: 5000 });
    bsToast.show();

    toast.addEventListener('hidden.bs.toast', function() {
        toast.remove();
    });
}

function createToastContainer() {
    const container = document.createElement('div');
    container.id = 'toast-container';
    container.className = 'toast-container position-fixed bottom-0 end-0 p-3';
    document.body.appendChild(container);
    return container;
}

function updateNotificationCount() {
    // TODO: Fetch count from API
    const badge = document.querySelector('.notification-count');
    if (badge) {
        const count = parseInt(badge.textContent) + 1;
        badge.textContent = count;
        badge.style.display = 'flex';
    }
}

/* Loading State */
function showLoading(element) {
    if (element.tagName === 'BUTTON') {
        element.disabled = true;
        element.dataset.originalText = element.innerHTML;
        element.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Đang xử lý...';
    } else if (element.tagName === 'A') {
        element.classList.add('disabled');
        element.dataset.originalText = element.innerHTML;
        element.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Đang tải...';
    }
}

function hideLoading(element) {
    if (element.dataset.originalText) {
        element.innerHTML = element.dataset.originalText;
        element.disabled = false;
        element.classList.remove('disabled');
    }
}

/* Utility Functions */
function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND',
        minimumFractionDigits: 0
    }).format(amount);
}

function formatDate(dateString) {
    return new Date(dateString).toLocaleDateString('vi-VN');
}

function formatDateTime(dateString) {
    return new Date(dateString).toLocaleString('vi-VN');
}

function showToast(message, type = 'info') {
    const toastContainer = document.getElementById('toast-container') || createToastContainer();
    const bgClass = {
        'success': 'bg-success',
        'error': 'bg-danger',
        'warning': 'bg-warning',
        'info': 'bg-primary'
    }[type] || 'bg-primary';

    const toast = document.createElement('div');
    toast.className = `toast align-items-center text-white ${bgClass} border-0`;
    toast.setAttribute('role', 'alert');
    toast.innerHTML = `
        <div class="d-flex">
            <div class="toast-body">${message}</div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
        </div>
    `;
    toastContainer.appendChild(toast);
    const bsToast = new bootstrap.Toast(toast, { delay: 3000 });
    bsToast.show();
    toast.addEventListener('hidden.bs.toast', () => toast.remove());
}

/* API Helper */
async function apiRequest(url, options = {}) {
    const token = sessionStorage.getItem('accessToken');
    const headers = {
        'Content-Type': 'application/json',
        ...options.headers
    };

    if (token) {
        headers['Authorization'] = `Bearer ${token}`;
    }

    const response = await fetch(url, {
        ...options,
        headers
    });

    if (response.status === 401) {
        // Try refresh token
        const refreshed = await refreshAccessToken();
        if (refreshed) {
            return apiRequest(url, options); // Retry
        } else {
            window.location.href = '/Account/Login';
            return;
        }
    }

    return response.json();
}

async function refreshAccessToken() {
    const refreshToken = sessionStorage.getItem('refreshToken');
    if (!refreshToken) return false;

    try {
        const response = await fetch('/api/auth/refresh', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ refreshToken })
        });

        if (response.ok) {
            const data = await response.json();
            sessionStorage.setItem('accessToken', data.accessToken);
            sessionStorage.setItem('refreshToken', data.refreshToken);
            return true;
        }
    } catch (e) {
        console.error('Token refresh failed:', e);
    }
    return false;
}

/* Export to Excel */
function exportTableToExcel(tableId, filename = 'export.xlsx') {
    const table = document.getElementById(tableId);
    if (!table) return;

    const wb = XLSX.utils.table_to_book(table, { sheet: "Sheet1" });
    XLSX.writeFile(wb, filename);
}

/* Print */
function printElement(elementId) {
    const element = document.getElementById(elementId);
    if (!element) return;

    const printWindow = window.open('', '', 'height=600,width=800');
    printWindow.document.write('<html><head><title>In ấn</title>');
    printWindow.document.write('<link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/css/bootstrap.min.css" rel="stylesheet">');
    printWindow.document.write('<link href="/css/admin.css" rel="stylesheet">');
    printWindow.document.write('</head><body>');
    printWindow.document.write(element.outerHTML);
    printWindow.document.write('</body></html>');
    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    printWindow.close();
}

/* Initialize on page load */
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initPage);
} else {
    initPage();
}

function initPage() {
    // Add fade-in animation to main content
    document.querySelector('main').classList.add('animate-fade-in');

    // Initialize any data tables
    initDataTables();
}

function initDataTables() {
    // Simple client-side search for tables with data-search
    document.querySelectorAll('[data-search]').forEach(function(input) {
        const targetSelector = input.dataset.search;
        const targetTable = document.querySelector(targetSelector);
        if (!targetTable) return;

        input.addEventListener('input', function() {
            const searchTerm = this.value.toLowerCase();
            const rows = targetTable.querySelectorAll('tbody tr');
            rows.forEach(row => {
                const text = row.textContent.toLowerCase();
                row.style.display = text.includes(searchTerm) ? '' : 'none';
            });
        });
    });
}