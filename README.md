<p align="center">
  <a href="https://github.com/nguyenhung1912/time-banking" target="_blank" rel="noopener noreferrer">
    <img src="wwwroot/img/logo.svg" alt="Time Banking Logo" width="160" />
  </a>
</p>

<h1 align="center">Time Banking System</h1>

<p align="center">
  Một nền tảng tương trợ cộng đồng hiện đại, trao đổi kỹ năng và dịch vụ trực tuyến bằng đơn vị thời gian (Time-as-a-Currency).
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=.net&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/SQL%20Server-2022-CC2927?style=for-the-badge&logo=microsoft-sql-server&logoColor=white" alt="SQL Server" />
  <img src="https://img.shields.io/badge/Tailwind%20CSS-v3.4-38B2AC?style=for-the-badge&logo=tailwind-css&logoColor=white" alt="Tailwind CSS" />
  <img src="https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge" alt="License MIT" />
  <img src="https://img.shields.io/badge/PRs-welcome-brightgreen.svg?style=for-the-badge" alt="PRs Welcome" />
</p>

---

## 📖 Mục lục

- [✨ Điểm nổi bật](#-điểm-nổi-bật)
- [⚙️ Luồng hoạt động hệ thống (Escrow Workflow)](#-luồng-hoạt-động-hệ-thống-escrow-workflow)
- [🏗️ Kiến trúc & Cấu trúc thư mục](#-kiến-trúc--cấu-trúc-thư-mục)
- [🛠️ Hướng dẫn cài đặt & chạy thử](#%EF%B8%8F-hướng-dẫn-cài-đặt--chạy-thử)
- [🎛️ Cấu hình môi trường (`appsettings.json`)](#%EF%B8%8F-cấu-hình-môi-trường-appsettingsjson)
- [🛡️ Quản trị & Bảo mật](#%EF%B8%8F-quản-trị--bảo-mật)
- [💡 Hướng dẫn nâng cấp quyền Admin](#-hướng-dẫn-nâng-cấp-quyền-admin)
- [📝 Bản quyền](#-bản-quyền)

---

## ✨ Điểm nổi bật

| Tính năng                     | Chi tiết kỹ thuật                                              | Giá trị mang lại                                                               |
| :---------------------------- | :------------------------------------------------------------- | :----------------------------------------------------------------------------- |
| **Identity & Google Auth**    | Tích hợp ASP.NET Core Identity & Google OAuth 2.0              | Tối ưu hóa trải nghiệm đăng nhập nhanh, tăng tính bảo mật tài khoản.           |
| **Giao dịch Ký quỹ (Escrow)** | Đóng băng giờ khi tạo yêu cầu, tự động hoàn tiền/chuyển tiền   | Đảm bảo tính minh bạch, tránh tình trạng "bùng" giờ hoặc gian lận giao dịch.   |
| **Optimistic Concurrency**    | EF Core `RowVersion` (Timestamp) & Concurrency Token           | Ngăn chặn hiện tượng Race Condition khi hai người dùng cùng thao tác ví giờ.   |
| **Validation chặt chẽ**       | FluentValidation tích hợp trực tiếp vào Razor Pages pipeline   | Đảm bảo dữ liệu đầu vào luôn đúng chuẩn và sạch trước khi xử lý logic.         |
| **Bộ lọc thông minh**         | Kết hợp tìm kiếm từ khóa, danh mục và lọc trạng thái linh hoạt | Giúp thành viên dễ dàng tìm thấy dịch vụ phù hợp trong khu vực.                |
| **Tối ưu hóa tài nguyên**     | Avatar của người dùng được upload và quản lý qua Cloudinary    | Giảm tải dung lượng lưu trữ cho máy chủ ứng dụng, tối ưu hóa tốc độ tải trang. |

---

## ⚙️ Luồng hoạt động hệ thống (Escrow Workflow)

Dưới đây là sơ đồ quy trình hoạt động của một giao dịch dịch vụ từ lúc tạo yêu cầu cho tới lúc hoàn tất thanh toán giờ:

```mermaid
sequenceDiagram
    autonumber
    actor Creator as Người cần giúp (Creator)
    participant DB as Hệ thống & Database
    actor Helper as Người trợ giúp (Helper)

    Note over Creator: Có 10h Khả dụng
    Creator->>DB: Đăng yêu cầu mới (Cần 2 giờ)
    activate DB
    DB->>DB: Thực hiện EscrowHold (Tạm giữ)<br/>- Khả dụng: 10h - 2h = 8h<br/>- Đóng băng: 0h + 2h = 2h
    DB-->>Creator: Yêu cầu chuyển sang trạng thái [Open]
    deactivate DB

    Helper->>DB: Nhận hỗ trợ yêu cầu này
    activate DB
    DB-->>Helper: Gán HelperId & Đổi trạng thái sang [In Progress]
    deactivate DB

    Note over Helper, Creator: Hai bên phối hợp thực hiện công việc

    alt Quy trình diễn ra bình thường (Hoàn thành)
        Helper->>DB: Báo cáo hoàn thành công việc
        Creator->>DB: Xác nhận nghiệm thu dịch vụ
        activate DB
        DB->>DB: Thực hiện PaymentTransfer<br/>- Creator Đóng băng: 2h - 2h = 0h<br/>- Helper Khả dụng: + 2h
        DB-->>Creator: Yêu cầu chuyển sang [Completed]
        DB-->>Helper: Chuyển khoản thành công 2h
        deactivate DB
    else Yêu cầu bị hủy (Canceled)
        Creator->>DB: Hủy yêu cầu (Hoặc Admin gỡ bài)
        activate DB
        DB->>DB: Thực hiện EscrowRefund (Hoàn trả)<br/>- Creator Khả dụng: 8h + 2h = 10h<br/>- Creator Đóng băng: 2h - 2h = 0h
        DB-->>Creator: Hoàn trả 2 giờ vào tài khoản khả dụng
        deactivate DB
    end
```

---

## 🏗️ Kiến trúc & Cấu trúc thư mục

Hệ thống được thiết kế theo mô hình kiến trúc phân lớp sạch (Clean & Modular Razor Pages Structure) nhằm đảm bảo dễ dàng mở rộng:

```text
time-banking/
├── Data/                 # Cấu hình EF Core DbContext & Migrations
│   └── AppDbContext.cs   # Thiết lập khóa ngoại, quy tắc cascade, Precision và Index
├── Models/               # Lớp thực thể dữ liệu & nghiệp vụ chính
│   ├── Entities/         # AppUser, ServiceRequest, TransactionHistory, Category, Rating
│   ├── Dtos/             # Các lớp định nghĩa tham số tìm kiếm và phân trang
│   └── Enums/            # RequestStatus (Open, InProgress...) & TransactionType
├── Services/             # Chứa logic nghiệp vụ cốt lõi (Core Business Logic)
│   ├── Admin/            # AdminDashboardService, CategoryService
│   ├── Ratings/          # RatingService
│   ├── Requests/         # RequestService
│   ├── Storage/          # CloudinaryAvatarStorageService (Xử lý tải ảnh lên Cloud)
│   ├── Transactions/     # TransactionService (Quản lý luồng đóng băng/hoàn/chuyển giờ)
│   └── Users/            # UserService (Lấy thông tin và thống kê thành viên)
├── Validation/           # Chứa các Validator đầu vào (FluentValidation)
├── Helpers/              # Chứa các lớp tiện ích và Middleware (như BanCheckMiddleware)
├── Pages/                # Lớp giao diện người dùng (Razor Pages)
│   ├── Account/          # Quản lý tài khoản (Đăng nhập, Đăng ký, Hồ sơ cá nhân)
│   ├── Admin/            # Giao diện dành riêng cho quản trị viên hệ thống
│   ├── Requests/         # Tạo, chi tiết, quản lý danh sách và đánh giá dịch vụ
│   └── Shared/           # Các layout dùng chung, partial view và thanh điều hướng
└── wwwroot/              # Tài nguyên tĩnh của hệ thống (CSS, JS, Hình ảnh, Thư viện)
```

---

## 🛠️ Hướng dẫn cài đặt & chạy thử

### 1. Yêu cầu tiên quyết

- Cài đặt **.NET 10.0 SDK** ([Tải về tại đây](https://dotnet.microsoft.com/download/dotnet/10.0))
- Cài đặt máy chủ **Microsoft SQL Server** (LocalDB hoặc Express Edition)
- Cài đặt **Node.js** và công cụ quản lý gói **pnpm** (hoặc npm)

### 2. Các bước thiết lập ban đầu

**Bước 1: Tải mã nguồn dự án**

```bash
git clone https://github.com/nguyenhung1912/time-banking.git
cd time-banking
```

**Bước 2: Cài đặt và biên dịch Tailwind CSS**
Dự án sử dụng Tailwind CSS v3 để xử lý phong cách giao diện. Bạn cần cài đặt thư viện và biên dịch CSS tĩnh:

```bash
# Cài đặt các thư viện cần thiết
pnpm install

# Biên dịch CSS sang file site.css tĩnh
pnpm run build:css

# Hoặc bật chế độ lắng nghe thay đổi khi lập trình (Watch mode)
pnpm run watch:css
```

**Bước 3: Khởi tạo cơ sở dữ liệu**
Chạy EF Migration để sinh cấu trúc bảng tự động trên SQL Server:

```bash
dotnet ef database update
```

_(Nếu chưa cài đặt EF Core CLI toàn cục, hãy chạy lệnh: `dotnet tool install --global dotnet-ef`)_

---

## 🎛️ Cấu hình môi trường (`appsettings.json`)

Tạo hoặc chỉnh sửa file `appsettings.Development.json` trong thư mục gốc của bạn để cấu hình các dịch vụ liên kết bên ngoài:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  },
  "Cloudinary": {
    "CloudName": "YOUR_CLOUDINARY_CLOUD_NAME",
    "ApiKey": "YOUR_CLOUDINARY_API_KEY",
    "ApiSecret": "YOUR_CLOUDINARY_API_SECRET",
    "AvatarFolder": "time-banking/avatars"
  },
  "Authentication": {
    "Google": {
      "ClientId": "YOUR_GOOGLE_CLIENT_ID",
      "ClientSecret": "YOUR_GOOGLE_CLIENT_SECRET"
    }
  }
}
```

> [!IMPORTANT]
>
> - Hãy đảm bảo máy chủ SQL Express đang hoạt động và chuỗi kết nối chính xác.
> - Điền đầy đủ API key của Cloudinary để người dùng có thể tải lên ảnh đại diện mà không gặp lỗi hệ thống.

---

## 🛡️ Quản trị & Bảo mật

- **Ngăn chặn tài khoản bị khóa (Banned Check)**: Dự án tích hợp `BanCheckMiddleware`. Middleware này sẽ tự động chặn các request của người dùng có thuộc tính `IsBanned = true` tại mọi thời điểm, buộc đăng xuất ngay lập tức và chuyển hướng về trang báo lỗi.
- **Xác thực tự động chống giả mạo request (CSRF)**: Tất cả Razor Pages đều được bảo vệ tự động bằng filter `AutoValidateAntiforgeryTokenAttribute` cấu hình trong `Program.cs`.
- **Giao dịch An toàn**: Mọi biến động số dư giờ đều được bọc trong database transaction và xác thực chéo giữa số dư thực tế và ví đóng băng của các bên liên quan.

---

## 💡 Hướng dẫn nâng cấp quyền Admin

Khi ứng dụng chạy lần đầu tiên, hệ thống sẽ tự động khởi tạo 2 vai trò mặc định trong DB là `Admin` và `Member`.

Để gán quyền Admin cho tài khoản của bạn:

1. Đăng ký một tài khoản thành viên thông qua giao diện trang Web.
2. Mở công cụ quản lý cơ sở dữ liệu (ví dụ: SSMS hoặc Azure Data Studio).
3. Truy vấn bảng `AspNetUsers` để lấy `Id` của tài khoản bạn mới tạo.
4. Truy vấn bảng `AspNetRoles` để lấy `Id` của vai trò có `Name = 'Admin'`.
5. Thêm một dòng mới vào bảng liên kết `AspNetUserRoles` với thông tin `UserId` và `RoleId` tương ứng để nâng cấp quyền.
6. Đăng xuất và đăng nhập lại trên trang Web để cập nhật cookie quyền hạn mới.

---

## 📝 Bản quyền

Phát hành dưới giấy phép **MIT License**. Bạn có toàn quyền sử dụng, sao chép và sửa đổi mã nguồn dự án này cho mục đích học tập hoặc thương mại.
