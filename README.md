# PokeMaster – source gộp

Gộp từ `SourcePokeDaiChien`, `DemoPoke` và `SourcePokeDaiChien_-aMaHoa`, mỗi asset và mỗi dữ liệu chỉ lưu một bản.

## Chạy

Cần Node.js 20+, MongoDB (hoặc để server tự chạy bản nhúng) và Unity `6000.6.10f1` trở lên.

```bash
cd server
npm install
npm run dev          # http://localhost:5000
```

```bash
cd admin
npm install
npm run dev          # http://localhost:5173 (hoặc npm run build rồi mở http://localhost:5000)
```

- Trình xem tài nguyên 3D/ảnh/âm thanh: <http://localhost:5000/viewer/>
- Game: mở thư mục này bằng Unity Hub, chạy scene `Assets/Game/Scenes/ResearchLab.unity`.
- Cấu hình: chép `server/.env.example` thành `server/.env`. Để trống `MONGODB_URI` thì dùng `mongodb://127.0.0.1:27017/pokemon`.
- Kiểm tra catalog: `cd server && npm test`.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `Assets/Game`, `Assets/Editor`, `Assets/Resources` | Game client (code, scene, dữ liệu đóng gói trong game) |
| `Assets/Models`, `Textures`, `Materials`, `Effects`, `Audio`, `UI`, `Prefabs`, `Scripts`, `Scenes` | Thư viện asset đã chuyển đổi và 4 scene trưng bày |
| `Assets/Data/Database` | Phần chi tiết của database (xem dưới) |
| `server` | Game server + API + trình xem |
| `admin` | Web admin (React) |
| `web-viewer` | Trang xem tài nguyên, đọc thẳng từ `Assets/` |
| `RawAssets/UE3` | Gói gốc Unreal 3 (`.upk`, `.tfc`, `.psk`, `.psa`), Unity không import |
| `Tools` | Script trích xuất asset. Nhiều script vẫn ghi cứng đường dẫn máy cũ |

## Database

1. **Catalog (chỉ đọc)** gồm hai nửa không lặp nhau, nối theo khoá khai báo trong `Assets/Data/Database/schema.json`:
   - `Assets/Resources/**/*.json`: bản gọn mà game đọc.
   - `Assets/Data/Database/*.json`: các trường và bản ghi mà bản gọn không có. Trường có đuôi `Source` là giá trị gốc khác với giá trị game đang dùng.

   API: `/api/catalog`, `/api/catalog/<bảng>?q=&offset=&limit=`, `/api/catalog/<bảng>/<khoá>`.
2. **MongoDB (dữ liệu sống)**: người chơi, sự kiện, thư, thông báo, shop... Collection nào rỗng thì server tự nạp từ `server/data/live_seed.json` (xuất từ MongoDB cũ, giữ nguyên `_id`) và từ catalog.

## Asset trùng đã bỏ

`Assets/Data/Catalog/asset_aliases.json` ghi `đường dẫn đã bỏ -> file đang giữ`. Các material đã được trỏ sang GUID của file đang giữ.

Prefab 3D của thư viện tạo bằng menu Unity **Pokedaichien → 1. Build All...** (lâu, không cần để chơi game).
