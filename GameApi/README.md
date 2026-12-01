# GameApi – ASM 1 / Lab 5 / Lab 7 (GAM106)

Game API ASP.NET Core: đăng ký, đăng nhập JWT, phân quyền Admin/Player, lớp nhân vật, lên cấp,
nạp xu qua đơn chờ duyệt. Kiến trúc: `Models`, `Data`, `DTOs`, `Services`, `Controllers`.

## 1. Công nghệ

| Thành phần | Phiên bản |
|-----------|-----------|
| .NET / ASP.NET Core | 9.0 (net9.0) |
| Entity Framework Core | 9.0.0 |
| Pomelo.EntityFrameworkCore.MySql | 9.0.0 |
| Microsoft.AspNetCore.Authentication.JwtBearer | 9.0.0 |
| Swashbuckle.AspNetCore | 6.6.2 |
| MySQL Server | 8.x / 9.x, cổng 3306 |

## 2. Cấu trúc

```
Models/       Account, Role, Character, CharacterClass, TopupPackage, TopupOrder, TopupStatus
Data/         AppDbContext (seed Roles/CharacterClasses/TopupPackages), AppDbContextFactory
DTOs/         Auth, Account, Class, Character, Topup, Admin
Services/     Auth, Account, Class, Character, Topup, Admin (không trả mã HTTP)
Controllers/  Auth, Classes, TopupPackages, Accounts, Characters, Topups, Admin
Migrations/   InitialCreate, AddCharacters, Lab7
```

Controller không truy cập `DbContext`; id tài khoản luôn lấy từ token (`ClaimTypes.NameIdentifier`).
Mọi thời gian lưu UTC; DTO dùng `DateTime.SpecifyKind(..., Utc)` để JSON có chữ `Z`.

## 3. Chạy project

1. Tạo database và tài khoản dùng trong `appsettings.json` (MySQL Workbench, đăng nhập bằng `root`):

```sql
CREATE DATABASE IF NOT EXISTS game_asm1
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

CREATE USER IF NOT EXISTS 'game_asm1'@'localhost' IDENTIFIED BY '123456';
GRANT ALL PRIVILEGES ON game_asm1.* TO 'game_asm1'@'localhost';
FLUSH PRIVILEGES;
```

Nếu vẫn báo `Access denied` khi chạy app, tạo thêm tài khoản cho host `127.0.0.1`
(`'game_asm1'@'127.0.0.1'`) hoặc đổi `User` trong `appsettings.json` thành `root`
với mật khẩu MySQL của bạn.

2. `appsettings.json` đã có sẵn chuỗi kết nối mẫu (user `game_asm1` / `123456`, database `game_asm1`) và `Jwt:Key` ≥ 32 ký tự. Nếu MySQL của bạn khác thì sửa lại:

```json
"ConnectionStrings": { "Default": "Server=127.0.0.1;Port=3306;Database=game_asm1;User=game_asm1;Password=123456;" },
"Jwt": { "Key": "GAM106-ASM1-Dev-Key-2026-0123456789abcdef-0123456789abcdef" }
```

Muốn không ghi mật khẩu vào file thì chạy `.\run-local.ps1` để truyền mật khẩu MySQL và khóa JWT qua biến môi trường (biến môi trường sẽ ghi đè `appsettings.json`).

3. Cài tool, tạo bảng và chạy:

```powershell
dotnet tool restore
dotnet restore
dotnet ef database update
dotnet run
```

Mở `http://localhost:5254/swagger`. Nút **Authorize** nhận token Bearer (dán token, không thêm chữ `Bearer`).
CORS cho FE Next.js tại `http://localhost:3000`.

### Tạo lại DB sạch (Lab 7)

```powershell
# trong thư mục GameApi; factory đọc appsettings.json, env ConnectionStrings__Default sẽ ghi đè
dotnet ef database drop --force
dotnet ef migrations add Lab7        # chỉ chạy nếu chưa có migration Lab7
dotnet ef database update
dotnet run
```

`Program.cs` tự gọi `db.Database.Migrate()` rồi `EnsureAdminAsync()` khi khởi động.

### Tài khoản admin mẫu

| Username | Password | Role |
|----------|----------|------|
| `admin` | `Admin@123` | Admin |

Lấy từ `SeedAdmin` trong `appsettings.json`. Nếu DB đã có tài khoản RoleId = 1 thì không tạo thêm.
Không có API tự đăng ký admin hay đổi vai trò.

## 4. 20 API

| # | Phương thức + đường dẫn | Token | Kết quả |
|---|-------------------------|-------|---------|
| 1 | `POST /api/auth/register` | Không | 201 `{id, username, accountCode}`; trùng username 409 |
| 2 | `POST /api/auth/login` | Không | 200 `{token, username, role}`; sai 401 |
| 3 | `GET /api/classes` | Không | 200, 3 lớp sắp theo id |
| 4 | `GET /api/topup-packages` | Không | 200, gói active sắp theo giá, có `totalXu` |
| 5 | `GET /api/accounts/me` | Có | 200 `{id, username, role, accountCode, balance, createdAt}` |
| 6 | `PUT /api/accounts/me/password` | Có | 204; sai mật khẩu cũ 400 |
| 7 | `GET /api/characters` | Có | 200, nhân vật của chính mình, sắp theo id |
| 8 | `POST /api/characters` | Có | 201, level 1, chỉ số theo lớp; lớp sai 400 |
| 9 | `PUT /api/characters/{id}` | Có | 200, chỉ đổi tên; không phải của mình 404 |
| 10 | `DELETE /api/characters/{id}` | Có | 204; không phải của mình 404 |
| 11 | `POST /api/characters/{id}/level-up` | Có | 200, level + 1 và tính lại chỉ số; cấp 100 → 409 |
| 12 | `GET /api/topups` | Có | 200, đơn của mình, mới nhất trước |
| 13 | `POST /api/topups` | Có | 201 đơn Pending; gói sai 400; đang có Pending 409 |
| 14 | `PUT /api/topups/{id}/cancel` | Có | 200 Cancelled; không phải của mình 404; đã xử lý 409 |
| 15 | `GET /api/admin/topups?status=` | Admin | 200, Pending cũ nhất trước, còn lại mới nhất trước |
| 16 | `PUT /api/admin/topups/{id}/approve` | Admin | 200 Approved + cộng xu; đã xử lý 409 |
| 17 | `PUT /api/admin/topups/{id}/reject` | Admin | 200 Rejected + note; không cộng xu |
| 18 | `GET /api/admin/accounts` | Admin | 200, kèm `characterCount` |
| 19 | `GET /api/admin/characters` | Admin | 200, kèm `ownerUsername` |
| 20 | `DELETE /api/admin/characters/{id}` | Admin | 204; không có 404 |

Lỗi tự trả luôn có dạng `{ "message": "..." }`.

### Công thức chỉ số

```
Hp      = BaseHp      + (Level - 1) * HpPerLevel
Attack  = BaseAttack  + (Level - 1) * AttackPerLevel
Defense = BaseDefense + (Level - 1) * DefensePerLevel
```

| Lớp | Cấp 1 (HP/Công/Thủ) | Mỗi cấp |
|-----|---------------------|---------|
| Warrior | 150 / 12 / 10 | +20 / +3 / +3 |
| Mage | 90 / 18 / 4 | +10 / +5 / +1 |
| Archer | 110 / 15 / 6 | +14 / +4 / +2 |

### Duyệt đơn nạp an toàn

`approve` dùng transaction + `ExecuteUpdateAsync` có điều kiện `Status = Pending`, rồi cộng
`Balance = Balance + XuReceived` ngay trong câu UPDATE. Hai request song song chỉ một request
thắng; request còn lại nhận 409 và balance chỉ cộng một lần.

## 5. 22 ca kiểm thử Lab 7

| Mã | Thao tác | Mong đợi |
|----|----------|----------|
| TC-A01 | `GET /api/classes` không token | 200, 3 lớp đúng số liệu |
| TC-A02 | `GET /api/topup-packages` | 4 gói, Gói Bạc `totalXu = 525` |
| TC-A03 | Đăng ký A | 201, `accountCode` = `GA` + 6 ký tự |
| TC-A04 | Login A / login admin | role `Player` / `Admin` |
| TC-A05 | `GET /api/accounts/me` bằng token A | balance 0, accountCode khớp, createdAt có `Z` |
| TC-A06 | Đổi mật khẩu sai rồi đúng | 400 rồi 204; login mật khẩu mới 200 |
| TC-A07 | A tạo nhân vật `classId = 2` | 201 Mage cấp 1: 90/18/4 |
| TC-A08 | Tạo nhân vật `classId = 99` | 400 "Lớp nhân vật không tồn tại" |
| TC-A09 | Level-up nhân vật A | cấp 2: 100/23/5 |
| TC-A10 | B level-up nhân vật của A | 404; nhân vật A vẫn cấp 2 |
| TC-A11 | A đổi tên | 200, cấp và chỉ số giữ nguyên |
| TC-A12 | A tạo đơn `packageId = 2` | 201 Pending, 50000, 525 xu, transferContent = mã A |
| TC-A13 | A tạo thêm đơn khi đang Pending | 409 |
| TC-A14 | `GET /api/admin/topups` không token / token A | 401 / 403 |
| TC-A15 | Admin lọc `?status=Pending` | thấy đơn A kèm username, accountCode |
| TC-A16 | Admin duyệt đơn A | 200 Approved; balance A = 525 |
| TC-A17 | Duyệt lại | 409 "Đơn đã được xử lý trước đó"; balance vẫn 525 |
| TC-A18 | A tạo gói 1, admin reject | 200 Rejected; balance vẫn 525 |
| TC-A19 | A tạo đơn rồi hủy, hủy lại | 200 Cancelled, rồi 409 |
| TC-A20 | Admin GET accounts + characters | 200 |
| TC-A21 | Admin xóa nhân vật A | 204; A GET characters không còn |
| TC-A22 | Đặt Level = 100 trong DB rồi level-up | 409 "Nhân vật đã đạt cấp tối đa (100)" |
| Thêm | 2 request approve song song cùng đơn | chỉ 1 × 200, balance cộng 1 lần |

## 6. Lỗi thường gặp

| Triệu chứng | Cách sửa |
|-------------|----------|
| `Access denied for user 'root'@'localhost'` | Sửa connection string hoặc dùng `run-local.ps1` |
| `Unknown database 'game_asm1'` | Tạo database hoặc để `Migrate()` tự tạo |
| `Unknown column 'RoleId'` | Build lại project rồi chạy (migration mới chưa vào assembly) |
| Đã Authorize vẫn 401 | Dán đúng token, không thêm "Bearer"; `UseAuthentication()` trước `UseAuthorization()` |
| Admin API trả 403 | Token phải của tài khoản Role Admin, không phải Player |
| `IDX10720` khi đăng nhập | `Jwt:Key` ngắn hơn 32 ký tự |

Trước khi nộp: xóa `bin` và `obj`.
