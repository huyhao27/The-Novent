## 2026-12-22 — Đồng bộ bộ AI với kiến trúc hiện tại
- **Đã làm** — Skill, rule, `CLAUDE.md` và `knowledge.md` còn mô tả kiến trúc trước 01/12 (netcode chưa chọn, một `Novent.Gameplay`, service đăng ký ở `GameBootstrap`). Đã sửa theo code: asmdef theo feature, `IGameModule`, `IRequestChannel`, `WorldSavingEvent`. Sửa thêm bốn lỗi vừa: ép dùng subagent, `git add` cả thư mục, trần độ dài bằng số, cấm văn phong không lý do. Nhánh `fix/ai-kit-sync-architecture`.
- **Verify** — `check_kit.py` trả `OK`, đã đối chiếu diff với code. Chưa compile các mẫu trong `templates.md`.
- **Tiếp theo** — Nhóm chốt quy ước nhánh: bộ AI ghi `main`, remote mặc định là `dev`. Hào xem lại entry kiến trúc trong `knowledge.md`.

## 2026-12-22 — Kiểm tra lại setup workflow
- **Đã làm** — Rà setup theo `.claude/README.md` và `README.md` trên nhánh `chore/setup-check-quangvinh`. Máy đã có đủ công cụ và merge driver, không phải cài thêm.
- **Verify** — `check_kit.py` trả `OK`, `unity projects verify` 0 lỗi 0 cảnh báo. Chưa compile, chưa chạy test.
- **Tiếp theo** — Trước khi làm việc trong Unity, mở Editor rồi Start Server ở `Window > MCP for Unity`.

## 2026-12-03 — Sửa ba nhận xét về snapshot inventory
- **Đã làm** — Snapshot vượt sức chứa, túi có capacity không dương hoặc stack sai catalog đều bị từ chối trước khi đổi trạng thái. Luồng mở world vẫn đọc dữ liệu kho cũ.
- **Verify** — Unity 6000.3.15f1 qua UnityMCP, Console 0 lỗi và EditMode 278/278, gồm kiểm tra khôi phục kho có ID cũ.
- **Tiếp theo** — Khi nối Net adapter, xử lý item kho cũ không còn trong catalog trước khi gửi snapshot và kiểm tra hai người chơi cùng người vào muộn.

## 2026-12-03 — Review inventory 1A-15 đến 1A-17
- **Đã làm** — Host khóa chuyển túi ↔ kho khi chuyến đang diễn ra. Snapshot tự tính Khối. Sync lặp không phát sự kiện và khi peer rời có thông báo để làm mới túi.
- **Verify** — Unity 6000.3.15f1 qua UnityMCP, Console 0 lỗi và EditMode 266/266. Chưa kiểm tra đồng bộ host/client vì inventory chưa có Net adapter.
- **Tiếp theo** — Nối Net adapter cho túi, kho và đai qua `ISyncedInventory` / `ISyncedToolBelt`. Kiểm tra live sync và snapshot khi join muộn với hai người chơi.
- **Vướng** — `PlayerLeft` hiện dọn túi của phiên. Khi nối reconnect/pull-back, xử lý giữ chỗ 15 giây và giữ món ghim trước khi dọn túi theo GDD II.8.4.

## 2026-12-03 — Setup workflow The Novent
- **Đã làm** — Đọc bộ skill dự án và kiểm tra setup theo hai README.
- **Verify** — `python .claude/tools/check_kit.py` trả `OK`. Submodule asset khớp commit của repo.
- **Tiếp theo** — Hoàn tất Start Server trong Unity và duyệt UnityMCP trong Claude Code, rồi kiểm tra `/mcp`.
