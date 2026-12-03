---
name: actors-use-cases
description: Danh sách Actor và Use Case chi tiết cho QLKTX
metadata:
  type: reference
---

# Actor & Use Case - Website QLKTX TDU

## Danh Sách Actor (Tác Nhân)

| Mã | Actor | Mô Tả | Quyền Truy Cập |
|----|-------|-------|----------------|
| A1 | **Admin** | Quản trị viên hệ thống cao nhất | Full access: cấu hình hệ thống, quản trị user, phân quyền, audit log, backup/restore |
| A2 | **Ban Quản Lý KTX (BQL)** | Nhân viên phòng QLCTV-Cong tác SV | Quản lý sinh viên, phòng, khu, hợp đồng, hóa đơn điện nước, duyệt đăng ký, xử lý yêu cầu |
| A3 | **Sinh Viên (SV)** | Sinh viên ĐH Thành Đông có nhu cầu ở KTX | Đăng ký tài khoản, tìm kiếm phòng, đăng ký phòng, xem hợp đồng, thanh toán, gửi yêu cầu, nhận thông báo |

---

## Use Case Tổng Quát (Từ Sơ Đồ Chương 2)

### Hệ Thống Chức Năng Theo Module

#### Module 1: Xác Thực & Phân Quyền (Authentication & Authorization)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC01 | Đăng nhập | A1, A2, A3 | Đăng nhập bằng username/password,_CAPTCHA, remember me |
| UC02 | Đăng ký tài khoản (SV) | A3 | SV tự đăng ký: MSV, mật khẩu, email, SĐT, chính sách |
| UC03 | Phê duyệt tài khoản SV | A2 | BQL duyệt/từ chối tài khoản SV mới |
| UC04 | Quản lý tài khoản BQL | A1 | Admin tạo/sửa/xóa/vô hiệu hóa tài khoản BQL |
| UC05 | Phân quyền & Role | A1 | Gán role, permission cho user |
| UC06 | Đổi mật khẩu | A1, A2, A3 | Tự đổi mật khẩu, quên mật khẩu (reset qua email) |
| UC07 | Audit log đăng nhập | A1 | Xem lịch sử đăng nhập, IP, device |

#### Module 2: Quản Lý Sinh Viên (Student Management)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC10 | CRUD Sinh viên | A1, A2 | Thêm/sửa/xóa/xem danh sách SV, import Excel |
| UC11 | Xem hồ sơ chi tiết SV | A1, A2 | Thông tin cá nhân, phòng đang ở, hợp đồng, lịch sử thanh toán |
| UC12 | Tìm kiếm/Lọc SV | A1, A2 | Theo MSV, họ tên, khoa, lớp, khu, phòng, trạng thái |
| UC13 | Xuất danh sách SV | A1, A2 | Export Excel/PDF: danh sách ở KTX, danh sách nợ tiền |
| UC14 | Chuyển phòng SV | A2 | BQL thực hiện chuyển phòng, cập nhật hợp đồng |

#### Module 3: Quản Lý Khu & Phòng (Area & Room Management)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC20 | CRUD Khu | A1, A2 | Thêm/sửa/xóa khu (A, B, C...), mô tả, ghi chú |
| UC21 | CRUD Phòng | A1, A2 | Thêm/sửa/xóa phòng: mã phòng, khu, tầng, loại, sức chứa, giá, trạng thái |
| UC22 | Quản lý loại phòng | A1, A2 | Đơn, đôi, 4 người, VIP... với giá khác nhau |
| UC23 | Quản lý thiết bị phòng | A1, A2 | Danh sách thiết bị: điều hòa, tủ lạnh, bàn, giường, wifi... |
| UC24 | Cập nhật trạng thái phòng | A2, System | Trống / Đang ở / Bảo trì / Khóa (tự động khi hết hạn hợp đồng) |
| UC25 | Sơ đồ phòng (Room Map) | A2, A3 | Hiển thị trực quan tầng/khu, màu theo trạng thái |
| UC26 | Tìm kiếm phòng (SV) | A3 | Lọc: khu, tầng, loại phòng, giá, tiện nghi, trạng thái trống |

#### Module 4: Quản Lý Hợp Đồng (Contract Management)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC30 | Tạo hợp đồng | A2 | BQL tạo hợp đồng từ đăng ký đã duyệt: mã HD, ngày BD/KT, giá, điều khoản |
| UC31 | Duyệt/Hủy hợp đồng | A2 | Workflow: Chờ duyệt → Đã duyệt → Hiệu lực → Hết hạn / Hủy |
| UC32 | Gia hạn hợp đồng | A2, A3 | SV xin gia hạn → BQL duyệt → Cập nhật ngày KT, tạo hóa đơn mới |
| UC33 | Chấm dứt hợp đồng | A2 | Trả phòng sớm, vi phạm quy định, tốt nghiệp |
| UC34 | Xem/Lưu trữ hợp đồng | A1, A2, A3 | SV xem HD của mình; BQL/Admin xem tất cả; Export PDF |
| UC35 | Template hợp đồng | A1 | Cấu hình mẫu HD, điều khoản chuẩn |

#### Module 5: Quản Lý Thời Gian Đăng Ký (Registration Period)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC40 | CRUD Kỳ đăng ký | A1, A2 | Tạo kỳ: Học kỳ 1, Hè, Học kỳ 2... với ngày mở/đóng |
| UC41 | Cấu hình quy tắc | A1 | Giới hạn số lượng, ưu tiên (sinh viên xa, khuyết tật, học bổng) |
| UC42 | Thông báo mở/đóng kỳ | System | Tự động gửi email/app notification khi đến hạn |

#### Module 6: Quản Lý Hóa Đơn & Thanh Toán (Billing & Payment)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC50 | CRUD Loại hóa đơn | A1 | Phí phòng, điện, nước, internet, vệ sinh, phạt, khác |
| UC51 | Tạo hóa đơn định kỳ | A2, System | Tự động hàng tháng: tiền phòng + điện nước (chỉ số cũ/mới) |
| UC52 | Tạo hóa đơn đơn lẻ | A2 | Phí đăng ký, phạt vi phạm, bồi thường thiết bị |
| UC53 | Xem hóa đơn (SV) | A3 | Xem lịch sử, chi tiết, trạng thái: Chưa thanh toán / Đã thanh toán / Quá hạn |
| UC54 | Thanh toán online | A3 | Tích hợp VNPAY/MoMo/Ngân hàng - QR code, link thanh toán |
| UC55 | Xác nhận thanh toán | A2, System | Tự động qua IPN/webhook hoặc BQL xác nhận thủ công |
| UC56 | Nhắc nhở thanh toán | System | Email/SMS trước hạn 3 ngày, ngày đáo hạn, quá hạn 7 ngày |
| UC57 | Báo cáo công nợ | A1, A2 | Danh sách SV nợ, tổng tiền, aging report |

#### Module 7: Quản Lý Yêu Cầu & Hỗ Trợ (Request & Support)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC60 | Gửi yêu cầu sửa chữa | A3 | SV báo hỏng: mô tả, ảnh, độ khẩn, phòng |
| UC61 | Xử lý yêu cầu | A2 | BQL tiếp nhận → Phân công team bảo trì → Cập nhật tiến độ → Hoàn thành |
| UC62 | Đánh giá dịch vụ | A3 | SV đánh giá sau khi xử lý xong (1-5 sao, nhận xét) |
| UC63 | Gửi khiếu nại/ý kiến | A3 | Form liên hệ, góp ý cải tiến |
| UC64 | FAQ & Hướng dẫn | A3 | Xem câu hỏi thường gặp, video hướng dẫn |

#### Module 8: Thông Báo & Tra Cứu (Notification & Lookup)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC70 | Gửi thông báo | A1, A2 | Tạo thông báo: cho tất cả / theo khu / theo phòng / cá nhân |
| UC71 | Nhận thông báo (SV) | A3 | Xem lịch sử, đánh dấu đã đọc, realtime (SignalR) |
| UC72 | Tra cứu thông tin phòng | A3 | Tìm phòng trống, xem chi tiết, tiện nghi, giá |
| UC73 | Tra cứu hóa đơn cá nhân | A3 | Lịch sử thanh toán, in biên lai |
| UC74 | Tra cứu quy định KTX | A3 | Xem nội quy, quy định an ninh, thủ tục vào/ra |

#### Module 9: Báo Cáo & Thống Kê (Reporting & Analytics)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC80 | Dashboard tổng quan | A1, A2 | Tỷ lệ lấp đầy, doanh thu, nợ, yêu cầu chờ xử lý |
| UC81 | Báo cáo lấp đầy phòng | A1, A2 | Theo khu, tầng, loại, thời gian |
| UC82 | Báo cáo doanh thu | A1, A2 | Theo kỳ, loại HD, trạng thái thu |
| UC83 | Báo cáo sinh viên | A1, A2 | Theo khoa, lớp, năm, khu vực quê quán |
| UC84 | Báo cáo thiết bị/hư hỏng | A2 | Thống kê hỏng theo phòng, loại thiết bị, tần suất |
| UC85 | Export báo cáo | A1, A2 | Excel, PDF, Chart |

#### Module 10: Cấu Hình Hệ Thống (System Configuration)
| UC ID | Use Case | Actor | Mô Tả |
|-------|----------|-------|-------|
| UC90 | Cấu hình chung | A1 | Tên trường, logo, email, SĐT, địa chỉ |
| UC91 | Cấu hình email/SMS | A1 | SMTP, template, provider (SendGrid, Twilio) |
| UC92 | Cấu hình thanh toán | A1 | Merchant ID, secret key, callback URL |
| UC93 | Backup & Restore | A1 | Lịch sao lưu DB, quản lý file backup |
| UC94 | Quản lý menu/UI | A1 | Tùy biến sidebar, theme, ngôn ngữ |

---

## Ma Trận Phân Quyền (Permission Matrix)

| Use Case | Admin | BQL KTX | Sinh Viên |
|----------|-------|---------|-----------|
| UC01-07 (Auth) | ✅ Full | ✅ Đăng nhập/Đổi MK | ✅ Đăng nhập/Đăng ký/Đổi MK |
| UC10-14 (SV Mgmt) | ✅ Full | ✅ CRUD/Xem/Xuất | ❌ |
| UC20-26 (Room Mgmt) | ✅ Full | ✅ CRUD/Trạng thái | ✅ Tìm kiếm/Xem |
| UC30-35 (Contract) | ✅ Full | ✅ Tạo/Duyệt/Gia hạn/Chấm dứt | ✅ Xem HD cá nhân |
| UC40-42 (Reg Period) | ✅ Full | ✅ CRUD | ✅ Xem kỳ mở |
| UC50-57 (Billing) | ✅ Full | ✅ Tạo/Xác nhận/Báo cáo | ✅ Xem/Thanh toán |
| UC60-64 (Request) | ✅ Xem tất cả | ✅ Xử lý/Phân công | ✅ Gửi/Đánh giá |
| UC70-74 (Notify) | ✅ Full | ✅ Gửi/Xem | ✅ Nhận/Xem |
| UC80-85 (Report) | ✅ Full | ✅ Xem/Xuất | ❌ |
| UC90-94 (Config) | ✅ Full | ❌ | ❌ |

---

## Use Case Ưu Tiên Cao (MVP - Minimum Viable Product)

**Giai đoạn 1 (Core - Bắt buộc):**
1. UC01, UC02, UC03, UC06 - Auth cơ bản
2. UC10, UC11, UC12 - Quản lý SV
3. UC20, UC21, UC22, UC24, UC26 - Quản lý phòng & tìm kiếm
4. UC30, UC31, UC34 - Hợp đồng cơ bản
5. UC40, UC41 - Kỳ đăng ký
6. UC50, UC51, UC53, UC55 - Hóa đơn & thanh toán thủ công
7. UC60, UC61 - Yêu cầu sửa chữa
8. UC70, UC71, UC72 - Thông báo & tra cứu

**Giai đoạn 2 (Enhancement):**
- UC54 (Thanh toán online), UC56 (Nhắc nhở auto)
- UC62, UC63 (Đánh giá, khiếu nại)
- UC80-85 (Dashboard, báo cáo nâng cao)
- UC90-94 (Cấu hình hệ thống)
- UC05, UC07 (Phân quyền nâng cao, Audit log)
- UC23, UC25 (Thiết bị, sơ đồ phòng)
- UC32, UC33, UC35 (Gia hạn, chấm dứt, template HD)

---

## Luồng Nghiệp Vụ Chính (Business Flow)

### Flow 1: Đăng Ký Phòng (Student Registration)
```
SV: Đăng ký TK → BQL: Duyệt TK → SV: Chọn kỳ đăng ký → SV: Tìm phòng trống → SV: Chọn phòng → SV: Gửi đăng ký
    ↓
BQL: Xem đăng ký → BQL: Duyệt/Từ chối → (Duyệt) Tạo hợp đồng → BQL: Gửi thông báo → SV: Xem HD → SV: Ký điện tử
    ↓
SV: Thanh toán phí phòng (đầu kỳ) → BQL: Xác nhận thanh toán → SV: Nhận phòng → Cập nhật trạng thái phòng = "Đang ở"
```

### Flow 2: Thu Tiền Điện Nước Hàng Tháng
```
System (Scheduler): Mở kỳ thu tiền → BQL: Nhập chỉ số điện/nước (hoặc SV tự nhập) → System: Tính tiền → Tạo hóa đơn
    ↓
System: Gửi email/SMS hóa đơn → SV: Xem hóa đơn → SV: Thanh toán online/offline
    ↓
System/BQL: Xác nhận thanh toán → Cập nhật trạng thái HD = "Đã thanh toán" → Gửi biên lai
    ↓
(Hết hạn + 7 ngày chưa TT) → System: Gửi nhắc nhở nợ → BQL: Xuất DS nợ → Xử lý theo quy định
```

### Flow 3: Xử Lý Yêu Cầu Sửa Chữa
```
SV: Gửi yêu cầu (mô tả, ảnh, độ khẩn) → System: Tạo ticket → BQL: Nhận ticket
    ↓
BQL: Phân công team bảo trì → Team: Tiếp nhận → Team: Xử lý → Team: Cập nhật "Hoàn thành" + ảnh sau sửa
    ↓
System: Thông báo SV → SV: Xem kết quả → SV: Đánh giá (1-5 sao) → BQL: Xem báo cáo hiệu suất
```

---

## Liên Kết
- [[project-overview]] - Tổng quan dự án
- [[database-design]] - Thiết kế CSDL mapping từ UC này
- [[sdlc-plan]] - Kế hoạch SDLC theo ưu tiên UC
- [[api-design]] - Thiết kế API endpoints cho các UC