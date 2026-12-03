---
name: project-overview
description: Tổng quan dự án Website Quản Lý KTX Trường Đại Học Thành Đông
metadata:
  type: project
---

# Tổng Quan Dự Án: Website Quản Lý KTX - Trường Đại Học Thành Đông

## Thông Tin Cơ Bản
- **Tên đề tài**: Xây dựng Website Quản Lý Ký Túc Xá Của Trường Đại Học Thành Đông
- **Mã số**: (được cấp khi phê duyệt)
- **Loại**: Độc lập, Cấp trường
- **Thời gian**: 01/2024 – 12/2024 (12 tháng)
- **Kinh phí**: 5.000.000 VNĐ (từ Nhà trường)
- **Chủ nhiệm**: CN. Trần Văn Tuấn (Giảng viên Khoa CNTT)
- **Đơn vị chủ trì**: Khoa Công Nghệ Thông Tin - Trường ĐH Thành Đông

## Mục Tiêu Dự Án
Xây dựng website quản lý ký túc xá với các chức năng:
1. Cập nhật, lưu trữ thông tin sinh viên, phòng, điện nước
2. Quản lý thiết bị theo từng phòng
3. Sinh viên đăng ký/cập nhật phòng ở online
4. Xử lý tiền điện nước hàng tháng
5. Tra cứu thông tin sinh viên
6. Giao diện thân thiện, responsive
7. Cập nhật biểu mẫu đăng ký

## Yêu Cầu Kỹ Thuật
- **Framework**: ASP.NET MVC 5
- **Frontend**: Bootstrap, HTML, CSS, JavaScript
- **Database**: SQL Server 2019
- **Bảo mật**: SSL, phân quyền truy cập, mã hóa dữ liệu nhạy cảm
- **Kiến trúc**: MVC (Model-View-Controller)

## Đối Tượng Sử Dụng (Actors)
1. **Admin**: Quản trị hệ thống toàn diện
2. **Ban Quản Lý KTX**: Quản lý phòng, hợp đồng, sinh viên, hóa đơn điện nước
3. **Sinh Viên**: Đăng ký phòng, tra cứu, gửi yêu cầu, thanh toán

## Chức Năng Chính (Use Cases)
- Quản lý sinh viên (CRUD, phê duyệt hồ sơ)
- Quản lý phòng/khu (CRUD, trạng thái phòng)
- Quản lý hợp đồng thuê
- Quản lý thời gian đăng ký
- Quản lý hóa đơn điện nước
- Quản lý loại hóa đơn
- Đăng nhập/Phân quyền
- Tìm kiếm phòng cho sinh viên
- Gửi thông báo qua email

## Quy Trình Nghiệp Vụ (5 Bước)
1. **Đăng ký & Phê duyệt**: SV tạo TK → BQL duyệt hồ sơ
2. **Đặt phòng & Phân bổ**: SV chọn phòng → BQL duyệt, cập nhật trạng thái
3. **Thanh toán**: Tạo hóa đơn thuê, gửi tiền điện nước
4. **Quản lý cơ sở vật chất**: Theo dõi tình trạng, xử lý yêu cầu sửa chữa
5. **Thông báo & Tra cứu**: Email, tin tức, ý kiến đóng góp

## Giai Đoạn Triển Khai (Theo Thuyết Minh)
| Giai Đoạn | Thời Gian | Công Việc Chính |
|-----------|-----------|-----------------|
| 1. Khảo sát thực trạng | 01-03/2024 | Thu thập yêu cầu, phân tích ưu/nhược điểm |
| 2. Nghiên cứu, phân tích | 03-05/2024 | Thống kê nhu cầu, thiết kế mô hình |
| 3. Xác lập quyền truy cập | 05-07/2024 | Phân quyền, thiết kế bảo mật |
| 4. Cài đặt, thiết kế giao diện | 07-09/2024 | Setup tools, UI/UX, database |
| 5. Cài đặt, kiểm thử, triển khai | 10-11/2024 | Development, testing, deploy |
| 6. Viết báo cáo, hướng dẫn | 12/2024 | Documentation, training |

## Sản Phẩm Đầu Ra
1. **Website QLKTX TDU** - Hoạt động đầy đủ chức năng
2. **Báo cáo thuyết minh** - Đầy đủ tính năng, ưu/nhược điểm, tài liệu HDSD
3. **Bộ tài liệu tập huấn** - Cho cán bộ QLKTX và sinh viên
4. **Bài báo khoa học** - Dự kiến công bố trên Tạp chí Trường ĐH Thành Đông

## Rủi Ro & Thách Thức
- Chuyển đổi từ quản lý giấy sang số (đổi mới quy trình)
- Đào tạo người dùng (BQL KTX, sinh viên)
- Bảo mật dữ liệu cá nhân, hợp đồng điện tử
- Hạ tầng mạng/wifi phủ sóng toàn KTX
- Tích hợp thanh toán online

## Liên Kết
- [[tech-stack]] - Công nghệ chi tiết
- [[sdlc-plan]] - Kế hoạch SDLC chi tiết
- [[actors-use-cases]] - Actor & Use Case chi tiết
- [[database-design]] - Thiết kế CSDL
- [[deployment-plan]] - Kế hoạch triển khai