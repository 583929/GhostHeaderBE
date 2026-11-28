# Ghost Header – Backend (Game API)

ASP.NET Core Web API của game **Ghost Header** (ASM 1 + Lab 5 môn GAM106). API hỗ trợ đăng ký, đăng nhập bằng cookie phiên (mã phiên được băm SHA-256 trong database) và quản lý nhân vật riêng của từng tài khoản, có **chọn lớp nhân vật** (Warrior / Mage / Archer) khi tạo.

Đây là project **backend độc lập**: có thư mục, gói phụ thuộc, cấu hình và README riêng. Chạy ở cổng **5254**, không cần web đi kèm (thử bằng Swagger). Web (project `ghost-header-frontend`, cổng 3000) chỉ nối với API này qua HTTP ở đúng một chỗ: mục `Cors:AllowedOrigins` bên dưới.

## Công nghệ

- .NET 10 / ASP.NET Core Web API
- Entity Framework Core 9, Pomelo MySQL provider, MySQL 8
- Xác thực bằng cookie `HttpOnly` + bảng `Sessions` (lưu SHA-256 của mã phiên)
- Swagger UI

## Cấu trúc thư mục

```text
Controllers/  Nhận HTTP request, lấy Id tài khoản từ phiên (cookie) và trả status code
Data/         AppDbContext và EF design-time factory
DTOs/         Request/response và validation (thông báo lỗi tiếng Việt)
Migrations/   Lịch sử schema do EF Core sinh (bảng Sessions thêm bằng lệnh ở mục Cài đặt)
Models/       Account, Character, Session (phiên đăng nhập), CharacterClasses (danh sách lớp được chọn)
Services/     Nghiệp vụ xác thực, nhân vật, tạo/băm mã phiên và đọc cookie phiên
tools/        smoke-api.mjs – script kiểm thử nhanh các ca Lab 5 (cần Node.js)
```

## Cài đặt và chạy

Cần **.NET 10 SDK** và **MySQL Server 8** đang chạy (nhớ mật khẩu root).

### 1. Tạo / cập nhật database

Làm một lần (và mỗi khi kéo code có migration mới). Trong thư mục project:

```powershell
$env:ConnectionStrings__Default = "Server=127.0.0.1;Port=3306;Database=game_asm1;User=root;Password=MAT_KHAU;"
dotnet tool restore
dotnet ef migrations add AddSessions
dotnet ef database update
```

- `migrations add AddSessions` thêm bảng `Sessions` (xem mục *Bảo mật bằng cookie*). Chỉ chạy lần đầu; nếu thư mục `Migrations` đã có file `AddSessions` thì bỏ dòng này.
- `database update` tạo database `game_asm1` nếu chưa có và áp mọi migration. Biến `$env:...` chỉ có hiệu lực trong cửa sổ PowerShell đang mở.

### 2. Chạy API

```powershell
.\run-local.ps1
```

Script hỏi mật khẩu MySQL root qua prompt ẩn; mật khẩu chỉ nằm trong environment của tiến trình API, không ghi vào appsettings hay Git.

- API: `http://localhost:5254` (cổng trong `Properties/launchSettings.json`)
- Swagger: `http://localhost:5254/swagger`

## Bảo mật bằng cookie

Backend dùng **cookie phiên** thay cho token để giữ đăng nhập. Mã phiên được **băm 1 chiều** nên database không chứa thứ gì dùng lại được.

1. **Đăng nhập đúng** (`POST /api/auth/login`): API sinh *mã phiên* ngẫu nhiên 32 byte (bộ sinh số an toàn), lưu vào bảng `Sessions` chỉ **bản băm SHA-256** của mã, rồi đặt mã gốc vào cookie `gh_session`. Body trả về chỉ có `{ username }`.
2. **Mỗi request**: trình duyệt tự gửi cookie. `SessionAuthenticationHandler` băm mã trong cookie, tìm bản băm trong `Sessions` (phải còn hạn), rồi dựng `User` với claim `NameIdentifier` (Id tài khoản) và `Name`. Không khớp → 401.
3. **Đăng xuất** (`POST /api/auth/logout`): xóa dòng trong `Sessions` và xóa cookie, nên mã cũ (kể cả bị chép đi) hết tác dụng ngay.
4. `GET /api/auth/me`: cho client biết mình là ai, vì JavaScript không đọc được cookie `HttpOnly`.

| Thuộc tính cookie | Giá trị | Tác dụng |
|---|---|---|
| `HttpOnly` | bật | JavaScript trong trang (kể cả khi bị chèn mã độc XSS) không đọc được cookie |
| `SameSite` | `Lax` | Trang web khác "site" không khiến trình duyệt gửi cookie kèm request POST/PUT/DELETE |
| `Secure` | bật khi API chạy HTTPS | Cookie không đi qua đường không mã hóa (localhost dùng http nên tự tắt) |
| `Path` | `/` | Áp dụng cho toàn API |
| Hạn | 1 ngày | Hết hạn thì API trả 401; phiên hết hạn của tài khoản được dọn mỗi lần đăng nhập |

Vì sao băm mà vẫn đăng nhập được: băm 1 chiều không giải ngược lại được, nên cookie giữ **mã gốc**, database giữ **bản băm**; mỗi request chỉ so *SHA-256(mã trong cookie)* với bản băm đã lưu. Database bị lộ thì kẻ xấu chỉ có bản băm, không dựng lại được cookie. Mã đã là 256 bit ngẫu nhiên nên SHA-256 là đủ, không cần salt hay thuật toán băm chậm (khác với mật khẩu do người dùng đặt, vẫn được băm bằng `PasswordHasher` có salt).

Lưu ý khi triển khai thật: chạy HTTPS để cookie có `Secure`; nếu web và API ở hai tên miền khác *site* thì cookie cần `SameSite=None; Secure`; nên thêm giới hạn số lần đăng nhập sai.

## API (sau Lab 5)

| # | Method | Endpoint | Cookie phiên | Kết quả đúng |
|---|---|---|---|---|
| 1 | POST | `/api/auth/register` | Không | 201 – `{ id, username }`. Trùng tên → 409 |
| 2 | POST | `/api/auth/login` | Không | 200 – `{ username }` + `Set-Cookie: gh_session` (HttpOnly). Sai → 401 |
| + | GET | `/api/auth/me` | Có | 200 – `{ id, username }`; 401 nếu chưa đăng nhập / hết hạn |
| + | POST | `/api/auth/logout` | Không | 204 – xóa phiên trong database và xóa cookie |
| 3 | GET | `/api/characters` | Có | 200 – mảng nhân vật **của mình**, sắp theo id; chưa có thì `[]` |
| 4 | POST | `/api/characters` | Có | 201 – nhân vật mới, Level 1, Hp 100 |
| 5 | PUT | `/api/characters/{id}` | Có | 200 – nhân vật sau khi sửa |
| 6 | DELETE | `/api/characters/{id}` | Có | **204** không có body. Sai Id / của người khác → 404 |
| + | GET | `/api/characters/{id}` | Có | 200 – chi tiết nhân vật của mình (từ ASM 1) |

Id tài khoản **luôn** lấy từ claim `NameIdentifier` của phiên (tra từ cookie), không nhận từ query hay body. Xem / sửa / xóa nhân vật của tài khoản khác đều trả 404 `{ "message": "Không tìm thấy nhân vật của bạn" }` để không lộ việc nhân vật có tồn tại.

### Tạo nhân vật có chọn lớp

```json
{
  "name": "Kiem Si Tran Hon",
  "class": "Warrior"
}
```

- `class` nhận `Warrior`, `Mage` hoặc `Archer` (không phân biệt hoa thường, lưu đúng dạng chuẩn).
- Không gửi `class` thì nhân vật nhận lớp mặc định `Adventurer` như ASM 1, nên Swagger / Unity cũ vẫn chạy.
- Lớp khác danh sách → 400. Tên 2–50 ký tự. Cột `Class` có sẵn (30 ký tự) nên **không cần migration**.

### CORS cho web

`Program.cs` tạo chính sách `fe`, đọc danh sách origin từ `appsettings.json`:

```json
"Cors": {
  "AllowedOrigins": [ "http://localhost:3000" ]
}
```

- Chỉ cho đúng origin của web, mọi header và mọi method, và **cho phép gửi cookie** (`AllowCredentials`, bắt buộc để trình duyệt gửi/nhận cookie phiên; vì vậy origin phải ghi đúng, không dùng `*`).
- `app.UseCors("fe")` đứng **trước** `UseAuthentication` / `UseAuthorization`.
- Ghi `"*"` sẽ bị chặn ngay khi khởi động; dấu `/` thừa ở cuối origin được tự bỏ.
- Đổi cổng web thì thêm origin mới vào đây và chạy lại BE.

## Kiểm thử

Swagger: gọi `/api/auth/login` trước (trình duyệt tự giữ cookie), rồi làm các ca TC-A01 … TC-A07 trong tài liệu Lab 5 + 6.

Tự động (BE đang chạy, máy có Node.js 18+):

```powershell
node tools/smoke-api.mjs
```

Script tạo 2 tài khoản mới rồi chạy 19 ca: TC-A01 → TC-A07, chọn lớp, validation tên / PUT, preflight CORS từ `http://localhost:3000` (được phép) và `http://127.0.0.1:3000` (bị chặn – giải thích TC-B13).

`GameApi.http` có sẵn các request mẫu (đăng ký, đăng nhập, xem / tạo / sửa / xóa, preflight CORS) để chạy trong Visual Studio hoặc VS Code (REST Client).

## Thay đổi so với bản ASM 1

- `GET /api/characters` dùng `GetMineAsync` (lọc theo tài khoản, sắp theo id, dùng lại hàm `ToResponse`).
- Thêm `DELETE /api/characters/{id}` (`DeleteAsync` trả true/false; controller trả 204 hoặc 404).
- Thêm CORS (chính sách `fe`).
- Tạo nhân vật nhận `class` (Warrior / Mage / Archer) – `Models/CharacterClasses.cs` + attribute `PlayableClass`.
- **Sửa validation:** `CreateCharacterRequest` / `UpdateCharacterRequest` trước là record có `[property: StringLength(...)]`. Với record, ASP.NET MVC chỉ đọc attribute đặt trên tham số constructor nên các ràng buộc này bị bỏ qua (tên 1 ký tự vẫn được tạo, PUT thiếu `level` gây lỗi 500). Hai DTO đã đổi sang class có thuộc tính, giống `AuthDtos`.
- Thông báo lỗi validation bằng tiếng Việt (web hiển thị câu đầu tiên).
- `ProducesResponseType` đủ 200/201/204/400/401/404 để Swagger hiển thị đúng.

## HTTP status thường gặp

- `200 OK`, `201 Created`, `204 No Content` (xóa thành công).
- `400 Bad Request`: dữ liệu sai, có `errors` theo từng trường.
- `401 Unauthorized`: thiếu / sai / hết hạn cookie phiên (body rỗng), hoặc đăng nhập sai (có `message`).
- `404 Not Found`: nhân vật không tồn tại hoặc không thuộc tài khoản hiện tại.
- `409 Conflict`: tên đăng nhập đã tồn tại.

## Lỗi thường gặp

- **MySQL `Access denied` / `using password: NO`:** chạy bằng `.\run-local.ps1` và nhập mật khẩu tại prompt ẩn.
- **`Table ... Sessions doesn't exist`:** chưa thêm bảng `Sessions`; chạy `dotnet ef migrations add AddSessions` rồi `dotnet ef database update` (xem README gốc).
- **Đăng nhập xong vẫn bị đẩy về trang đăng nhập:** mở web bằng `http://localhost:3000` (không dùng `127.0.0.1`) để cookie được gửi kèm; kiểm tra `Cors:AllowedOrigins` đúng origin.
- **Thử trên Swagger:** gọi `/api/auth/login` trước, trình duyệt tự giữ cookie nên các API còn lại gọi được luôn (không còn nút Authorize).
- **Web báo bị CORS chặn:** origin trong `Cors:AllowedOrigins` phải đúng `http://localhost:3000` (không `/` cuối), mở web bằng `localhost` chứ không phải `127.0.0.1`, rồi chạy lại BE.
- **DELETE trả 405:** build và chạy lại BE để có action `HttpDelete`.
- **Migration pending:** không xóa database; áp migration bằng `dotnet tool run dotnet-ef database update`.
