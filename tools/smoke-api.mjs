// Kiểm thử nhanh Game API sau Lab 5 (các ca TC-A01 … TC-A07 + CORS + chọn lớp + validation)
// và phiên đăng nhập bằng cookie HttpOnly (mã phiên chỉ nằm trong cookie, database lưu bản băm).
// Cần Node.js 18+ (đã cài cho phần web). BE phải đang chạy.
//
//   node tools/smoke-api.mjs                      (mặc định http://localhost:5254)
//   node tools/smoke-api.mjs http://localhost:5080
//
// Script tự tạo 2 tài khoản mới có hậu tố ngẫu nhiên nên chạy lại nhiều lần không bị trùng.

const BASE = (process.argv[2] ?? "http://localhost:5254").replace(/\/+$/, "");
const WEB_ORIGIN = "http://localhost:3000";
const suffix = Date.now().toString(36).slice(-6);
const PASSWORD = "matkhau123";

let passed = 0;
let failed = 0;

function report(id, name, ok, detail = "") {
  if (ok) passed++;
  else failed++;
  console.log(`${ok ? "PASS" : "FAIL"}  ${id.padEnd(7)} ${name}${ok || !detail ? "" : `\n        → ${detail}`}`);
}

async function call(path, { method = "GET", cookie, body, headers = {} } = {}) {
  const response = await fetch(BASE + path, {
    method,
    headers: {
      ...(body !== undefined ? { "Content-Type": "application/json" } : {}),
      ...(cookie ? { Cookie: cookie } : {}),
      ...headers,
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = text;
  }
  // Node không có "kho cookie" như trình duyệt: tự lấy cặp gh_session=... từ Set-Cookie để gửi lại ở request sau.
  const setCookies = response.headers.getSetCookie?.() ?? [];
  const sessionCookie = setCookies.find((line) => line.startsWith("gh_session="));
  return { status: response.status, data, text, headers: response.headers, setCookie: sessionCookie, cookie: sessionCookie?.split(";")[0] };
}

async function main() {
  try {
    await fetch(BASE + "/swagger/index.html");
  } catch {
    console.error(`Không kết nối được ${BASE}. Hãy chạy BE trước (.\\run-local.ps1).`);
    process.exit(2);
  }

  const userA = `smoke_a_${suffix}`;
  const userB = `smoke_b_${suffix}`;

  let r = await call("/api/characters");
  report("TC-A01", "GET /api/characters không có cookie → 401", r.status === 401, `status ${r.status}`);

  r = await call("/api/auth/register", { method: "POST", body: { username: userA, password: PASSWORD } });
  report("AUTH", "Đăng ký tài khoản A → 201 + id, username", r.status === 201 && r.data?.username === userA, `status ${r.status} ${r.text}`);
  await call("/api/auth/register", { method: "POST", body: { username: userB, password: PASSWORD } });
  r = await call("/api/auth/register", { method: "POST", body: { username: userA, password: PASSWORD } });
  report("AUTH", "Đăng ký trùng tên → 409 'Tên đăng nhập đã tồn tại'", r.status === 409 && r.data?.message === "Tên đăng nhập đã tồn tại", `status ${r.status} ${r.text}`);
  r = await call("/api/auth/login", { method: "POST", body: { username: userA, password: "sai-mat-khau" } });
  report("AUTH", "Đăng nhập sai → 401 có message", r.status === 401 && Boolean(r.data?.message), `status ${r.status} ${r.text}`);

  const loginA = await call("/api/auth/login", { method: "POST", body: { username: userA, password: PASSWORD } });
  const loginB = await call("/api/auth/login", { method: "POST", body: { username: userB, password: PASSWORD } });
  const cookieA = loginA.cookie;
  const cookieB = loginB.cookie;
  report("AUTH", "Đăng nhập A và B → có cookie gh_session", Boolean(cookieA && cookieB), "không thấy Set-Cookie gh_session");
  if (!cookieA || !cookieB) return;

  const flags = (loginA.setCookie ?? "").toLowerCase();
  report("COOKIE", "Cookie có HttpOnly + SameSite=Lax + Path=/ và có hạn", flags.includes("httponly") && flags.includes("samesite=lax") && flags.includes("path=/") && flags.includes("expires="), loginA.setCookie);
  report("COOKIE", "Body đăng nhập chỉ có { username }, không lộ token / mã phiên", loginA.data?.username === userA && !("token" in (loginA.data ?? {})) && !loginA.text.includes(cookieA.split("=")[1]), loginA.text);
  report("COOKIE", "Mã phiên là chuỗi ngẫu nhiên dài (≥ 43 ký tự), hai lần đăng nhập khác nhau", cookieA.split("=")[1].length >= 43 && cookieA !== cookieB, cookieA);

  r = await call("/api/auth/me", { cookie: cookieA });
  report("COOKIE", "GET /api/auth/me với cookie A → 200 đúng username A", r.status === 200 && r.data?.username === userA, `status ${r.status} ${r.text}`);
  r = await call("/api/auth/me", { cookie: "gh_session=cookie-gia-mao-khong-ton-tai" });
  report("COOKIE", "Cookie giả → 401 (băm ra không khớp bản nào trong database)", r.status === 401, `status ${r.status}`);

  const warrior = await call("/api/characters", { method: "POST", cookie: cookieA, body: { name: "Kiem Si Tran Hon", class: "Warrior" } });
  report(
    "CLASS",
    "Tạo nhân vật lớp Warrior → 201, Level 1, Hp 100, class Warrior",
    warrior.status === 201 && warrior.data?.class === "Warrior" && warrior.data?.level === 1 && warrior.data?.hp === 100,
    `status ${warrior.status} ${warrior.text}`,
  );
  const mage = await call("/api/characters", { method: "POST", cookie: cookieA, body: { name: "Thay Bua", class: "mage" } });
  report("CLASS", "Gửi 'mage' (chữ thường) → lưu thành 'Mage'", mage.status === 201 && mage.data?.class === "Mage", `status ${mage.status} ${mage.text}`);

  r = await call("/api/characters", { method: "POST", cookie: cookieA, body: { name: "Ninja Lac", class: "Ninja" } });
  report("CLASS", "Lớp không hợp lệ 'Ninja' → 400", r.status === 400 && Boolean(r.data?.errors?.Class), `status ${r.status} ${r.text}`);
  r = await call("/api/characters", { method: "POST", cookie: cookieA, body: { name: "A", class: "Archer" } });
  report("VALID", "Tên 1 ký tự → 400 (StringLength 2–50 có hiệu lực)", r.status === 400 && Boolean(r.data?.errors?.Name), `status ${r.status} ${r.text}`);
  r = await call("/api/characters", { method: "POST", cookie: cookieA, body: { name: "Nha Tham Hiem" } });
  report("ASM1", "Không gửi class → 201, lớp mặc định Adventurer (giữ hành vi ASM 1)", r.status === 201 && r.data?.class === "Adventurer", `status ${r.status} ${r.text}`);
  if (r.data?.id) await call(`/api/characters/${r.data.id}`, { method: "DELETE", cookie: cookieA });

  r = await call("/api/characters", { cookie: cookieA });
  const idsA = Array.isArray(r.data) ? r.data.map((c) => c.id) : [];
  report("TC-A02", "GET bằng cookie A (A có 2 nhân vật) → 200, đúng 2 phần tử, sắp theo id", r.status === 200 && idsA.length === 2 && idsA[0] < idsA[1], `status ${r.status} ${r.text}`);

  r = await call("/api/characters", { cookie: cookieB });
  report("TC-A03", "GET bằng cookie B → 200, không có nhân vật nào của A", r.status === 200 && Array.isArray(r.data) && !r.data.some((c) => idsA.includes(c.id)), `status ${r.status} ${r.text}`);

  const target = warrior.data?.id;
  r = await call(`/api/characters/${target}`, { method: "DELETE", cookie: cookieB });
  const stillThere = (await call("/api/characters", { cookie: cookieA })).data?.some((c) => c.id === target);
  report("TC-A04", "DELETE nhân vật của A bằng cookie B → 404 'Không tìm thấy nhân vật của bạn', nhân vật vẫn còn", r.status === 404 && r.data?.message === "Không tìm thấy nhân vật của bạn" && stillThere, `status ${r.status} ${r.text}`);

  r = await call(`/api/characters/${target}`, { method: "DELETE", cookie: cookieA });
  report("TC-A05", "DELETE nhân vật của A bằng cookie A → 204, không có body", r.status === 204 && r.text === "", `status ${r.status} body '${r.text}'`);

  r = await call(`/api/characters/${target}`, { method: "DELETE", cookie: cookieA });
  report("TC-A06", "DELETE lại cùng Id → 404", r.status === 404, `status ${r.status}`);

  r = await call("/api/characters", { cookie: cookieA });
  report("TC-A07", "GET bằng cookie A sau khi xóa → không còn Id vừa xóa", r.status === 200 && !r.data.some((c) => c.id === target), `status ${r.status} ${r.text}`);

  r = await call(`/api/characters/${mage.data?.id}`, { method: "PUT", cookie: cookieA, body: { name: "Thay Bua", class: "Mage", hp: 120 } });
  report("VALID", "PUT thiếu level → 400 (không còn lỗi 500)", r.status === 400 && Boolean(r.data?.errors?.Level), `status ${r.status} ${r.text}`);

  r = await call("/api/characters", {
    method: "OPTIONS",
    headers: { Origin: WEB_ORIGIN, "Access-Control-Request-Method": "DELETE", "Access-Control-Request-Headers": "content-type" },
  });
  report("CORS", `Preflight từ ${WEB_ORIGIN} → Allow-Origin đúng origin và Allow-Credentials: true (để gửi cookie)`, r.headers.get("access-control-allow-origin") === WEB_ORIGIN && r.headers.get("access-control-allow-credentials") === "true", `status ${r.status}, ACAO=${r.headers.get("access-control-allow-origin")}, ACAC=${r.headers.get("access-control-allow-credentials")}`);

  r = await call("/api/characters", {
    method: "OPTIONS",
    headers: { Origin: "http://127.0.0.1:3000", "Access-Control-Request-Method": "GET", "Access-Control-Request-Headers": "content-type" },
  });
  report("CORS", "Preflight từ http://127.0.0.1:3000 → không được cho phép (giải thích TC-B13)", !r.headers.get("access-control-allow-origin"), `ACAO=${r.headers.get("access-control-allow-origin")}`);

  if (mage.data?.id) await call(`/api/characters/${mage.data.id}`, { method: "DELETE", cookie: cookieA });

  // Đăng xuất: phiên bị xóa khỏi database nên chính cái cookie cũ (kể cả bị chép đi) hết tác dụng.
  r = await call("/api/auth/logout", { method: "POST", cookie: cookieB });
  const clears = (r.setCookie ?? "").toLowerCase();
  report("COOKIE", "POST /api/auth/logout → 204 và Set-Cookie xóa gh_session", r.status === 204 && clears.includes("gh_session=;"), `status ${r.status} ${r.setCookie}`);
  r = await call("/api/characters", { cookie: cookieB });
  report("COOKIE", "Dùng lại cookie B sau khi đăng xuất → 401 (phiên đã bị xóa trong database)", r.status === 401, `status ${r.status}`);
  r = await call("/api/characters", { cookie: cookieA });
  report("COOKIE", "Phiên của A không bị ảnh hưởng khi B đăng xuất → 200", r.status === 200, `status ${r.status}`);
}

await main();
console.log(`\n${passed}/${passed + failed} ca đạt`);
process.exit(failed ? 1 : 0);
