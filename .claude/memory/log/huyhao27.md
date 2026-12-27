# Session log — huyhao27 (mới nhất trên cùng, giữ ≤ 15 mục)

## 2026-12-27 — theo bản demo HTML 27/12 (nhánh `feat/graybox-chapter1`, đã push, chưa PR)
- **Đã làm**: đưa thay đổi của demo mới vào game: bản đồ + vị trí Driftlife, Driftlife tìm đường, 3 việc dịch vụ ở Cảng, tranh Cảng/KEEL/Cinder, Ingrid + Linh trong trạm,
  thẻ qua ngày, chớp xa + mảnh trôi, E/Space bấm nút, toàn bộ âm thanh. Repo asset `main` có thêm `Audio/`, đã bump.
- **Verify**: EditMode 1345 đạt, 0 trượt, 7 bỏ qua; bot chơi hết chương 6/6 seed (ngoài Unity); xem trong Play Mode: trạm, nói chuyện, ngủ, vành đai ngày/đêm, KEEL, Cinder, boss 2 pha, Cảng; bản build Windows mở được tới menu, log sạch.
- **Tiếp theo**: nghe thử âm thanh, chơi tay 3 việc dịch vụ ở Cảng; PR vào `dev` khi sẵn sàng.
- **Vướng**: chưa thử 2 máy.

## 2026-12-25 — tranh và hiệu ứng của demo (nhánh `feat/graybox-chapter1`, đã push, chưa PR)
- **Đã làm**: 33 nơi có tranh (trạm, vành đai, Cinder), ánh sáng, bóng đổ, đèn mũ, bụi sáng, lỗ nhìn xuyên, cửa trượt; phần vẽ dùng chung ở `Gameplay/Shared/Stage`.
  Repo asset `main` có thêm `Paintings/` (173 MB, LFS), đã bump.
- **Verify**: EditMode 1099 đạt, 7 bỏ qua; xem trong Play Mode: trạm, vành đai, mọi phòng Cinder, boss 2 pha, Cảng. Chỗ nặng nhất ~61 fps (Editor, Release), ~41 (Debug).
- **Tiếp theo**: PR vào `dev` khi sẵn sàng; phần chưa đưa vào ở `plans/2026-12-25-graybox-chapter1.md` § Còn lại.
- **Vướng**: chưa thử 2 máy.

## 2026-12-25 — theo bản demo HTML mới (nhánh `feat/graybox-chapter1`, chưa push)
- **Đã làm**: đưa thay đổi của `The-Novent-Demo.html` vào game: tốc độ bay/kéo, súng bắn từng phát, ổ điện cửa D1, boss tránh trụ, zoom camera theo phòng,
  sắc thái + ánh sáng từng vùng, hiệu ứng, cửa trượt, Cài đặt 3 trang, Cách chơi, thẻ nhân vật, tạm dừng, chế độ nhấn-thay-giữ, 59 ảnh tạm.
- **Verify**: EditMode 1020/1020; bot chơi hết chương 6/6 seed (chạy ngoài Unity); chơi thử vành đai, chuyến đêm, cửa D1, trận boss.
- **Tiếp theo**: xem tay chế độ nhấn-thay-giữ, giảm chuyển động, Cảng; tranh phòng nhiều lớp (~39 MB) đưa vào repo asset rồi bump.
- **Vướng**: chưa thử 2 người. `LightSettings.RoomGain = 1.5` chỉ để bù khối xám tối, có tranh phòng thì về 1.

## 2026-12-25 — gray-box trọn chương 1 (nhánh `feat/graybox-chapter1`, chưa push)
- **Đã làm**: chơi đơn được từ menu tới hết chương 1 theo GDD v0.6; bot tự chơi (`Tests/Autoplay`) và `PlayDriver` để kiểm trong Play Mode;
  sửa lỗi chơi thử + review (kẹt màn giữ món khi hết Oxy, mất thông báo bỏ dở chuyến, HUD/bản đồ/Cảng che nhau).
- **Verify**: EditMode 895/895; bot 6 seed đạt (trước các sửa UI cuối); chơi tay P1→P5 có dùng cheat; chưa thử 2 người.
- **Tiếp theo**: PR vào `dev`; nối mạng cho phần còn lại; GD duyệt cân bằng. Danh sách ở `plans/2026-12-25-graybox-chapter1.md` § Còn lại.
- **Vướng**: nhánh thay các module Inventory/Player/DayCycle cũ, teammate đang sửa chúng cần báo trước.

## 2026-11-29 — bảng task v6: bỏ tech/pattern không bắt buộc
- **Đã làm**: viết lại prompt mọi task code trên Sheet List Tasks — chỉ hành vi cần có + luật bắt buộc (module riêng, event qua Shared, host-authority,
  scene Dev + EditMode); bỏ tên class, Cinemachine/billboard, NetworkVariable, GameCI, AudioMixer, "4 hướng"; số hướng sprite để 1A-14 chốt.
- **Verify**: đọc lại Sheet hàng 16–18, 92–95, 181–183 (ID khớp nội dung); script quét từ cấm.
- **Tiếp theo**: 1A-01..1A-08; chốt số hướng sprite + camera có xoay không (Huy).

## 2026-11-29 — bảng task v5: module độc lập + prompt cho AI
- **Đã làm**: Sheet tab List Tasks v5 — 162 task; nhóm A/B = module tự chạy/tự test (chỉ Core + Gameplay.Shared), nhóm C = nối qua EventBus;
  cột mô tả viết thành prompt cho AI; bỏ cột giờ; bỏ tay cầm. Plan §5 cập nhật.
- **Verify**: đọc lại Sheet (đầu, giữa, cuối); script kiểm ID phụ thuộc.
- **Tiếp theo**: 1A-01..1A-08; Gameplay.Shared/Events + cập nhật rule architecture (1A-08) trước khi team bắt đầu module.

## 2026-11-29 — làm lại bảng task (Sheet tab List Tasks v4)
- **Đã làm**: 153 task ≤8 giờ, Sprint 1–4 (A làm ngay → B → C ráp/kiểm) + backlog tháng 1; cột Mô tả chi tiết, Điều kiện hoàn thành,
  Owner/Người làm, Priority, Giờ. Lịch tính lại từ 29/11 vì 26–28/11 chưa có commit code. Plan §5 giờ trỏ về Sheet.
- **Verify**: đọc lại Sheet (header, dòng đầu/cuối, ngày, giờ); script kiểm mọi ID phụ thuộc tồn tại.
- **Tiếp theo**: báo team ở check-in; làm 1A-01..1A-07.

## 2026-11-26 — kế hoạch khởi động MVP (nhánh `chore/mvp-kickoff-plan`)
- **Đã làm**: `plans/mvp-kickoff.md` v3 — chốt đề xuất NGO 2.x + Multiplayer Services (FishNet là đường lùi), kiến trúc asmdef theo feature
  + `IGameModule`/`IRequestChannel`, 7 phase (feature freeze 20/12, `mvp-1.0` 31/12), owner mảng vs người làm, 122 task Must/Should/Plan.
  Ghi Sheet GDD tab `List Tasks` (sheetId 900).
- **Verify**: đọc lại Sheet (header, ngày dd/mm/yyyy, số ngày, 123 dòng); chưa có code nên không compile.
- **Tiếp theo**: báo team ở check-in 28/11 (mạng ngay từ đầu ngược với họp 23/11); khi duyệt → đưa netcode + asmdef theo feature vào `knowledge.md`; làm P0-05, P0-01.
- **Vướng**: giả định ~6 ngày/tuần, 6–7 giờ/ngày chưa được team xác nhận.

## 2026-11-25 — chuẩn AI chung + kiến trúc lite (nhánh `chore/ai-standard`)
- **Đã làm**: `.claude/` thành thư mục thật trong repo game (bỏ junction); thêm `rules/` theo path, hook `session_start`/`guard`,
  router mới (bỏ qua tin máy, mỗi skill 1 lần/session), agent explorer/reviewer, skill `novent-architecture` + `novent-test`,
  `tools/check_kit.py`, `.mcp.json`, `.claude/README.md`. Core scaffold `Assets/_Project/Scripts/{Core,UI,Boot}` + 38 EditMode test.
- **Verify**: compile 0 lỗi (MCP), `run_tests` EditMode 38/38 pass (sau khi sửa 15 điểm review), `unity projects verify` ok, `check_kit.py` OK.
- **Vướng**: session "Novent MVP planning notes" dừng giữa chừng khi định ghi `memory/meetings.md` — file chưa được tạo.
- **Tiếp theo**: merge `chore/ai-standard` → main và báo team cài theo `.claude/README.md`; team chốt netcode (đề xuất NGO 2.x +
  Multiplayer Services); tạo scene MainMenu/Station/Expedition; prototype bay 8 hướng + Hãm.

## 2026-11-25 — tạo Unity project
- **Đã làm**: project Unity 6000.3.15f1 URP ở gốc repo (batchmode, template Universal 3D), submodule
  `the-novent-assets` → `Assets/NoventAssets` (repo asset commit `a650f06`), LFS + YAML merge, README setup
  (repo game `c092aaa`). Cài `agent-desktop`, update Unity CLI 1.0.1. Thêm skill `novent-desktop`.
- **Verify**: batchmode 0 lỗi compile; `unity projects verify` ok; clone `--recurse-submodules` mới chạy đúng.
- **Sau đó**: cài MCP for Unity v10.3.0, mở Editor bằng `unity open`, bấm OK hộp URP upgrade (agent-desktop) +
  Start Server (Windows-MCP, vì Unity không lộ UIA). `UnityMCP` Connected, `read_console` 0 lỗi. Commit `640c498`.
- **Chưa làm**: Cinemachine, netcode.
- **Tiếp theo**: chốt netcode; tạo `Assets/_Project` + scene Boot; prototype bay 8 hướng + Hãm.

## 2026-11-23 — session local tại D:/DATN
- **Đã làm**: cài kit (`D:\AI-Agent-Memory-Promax`, install.ps1 + init-game). `D:/DATN` thành clone của The-Novent;
  đẩy 3 tài liệu vào `Docs/` (commit `b05b035`). Đọc GDD v0.5 → điền project-overview.md, story.md, knowledge.md.
- **Phát hiện**: game là 2.5D co-op online 1–4, team 6 người (không phải làm một mình); tab v0.1 là concept đã bỏ.
- **Tiếp theo**: (1) đọc `huycv18/DATN-SP27` (`ky-thuat.md`); (2) team chốt Unity version + netcode + mốc;
  (3) tạo Unity project + LFS; (4) prototype bay 8 hướng + Hãm có đồng bộ mạng.

## 2026-11-23 — session khởi tạo (Claude Code cloud)
- **Đã làm**: đọc repo `The-Novent` (mới có README "DATN SP27" + Unity `.gitignore`, chưa có
  Unity project, chưa có tài liệu). Tạo nhánh kit `game/the-novent`: bộ skill `novent-*` (bỏ
  SDK/tracking/ads/backport của bộ skill gốc), hook router riêng, CLAUDE.md, memory khung.
- **Chưa làm được**: đọc tài liệu đồ án — chúng nằm ở `D:/DATN` trên máy bạn, session cloud
  không truy cập được.
- **Tiếp theo**: (1) bạn đẩy tài liệu lên repo (`Docs/`) hoặc mở Claude Code tại `D:/DATN`;
  (2) đọc tài liệu → điền `project-overview.md` + `story.md`; (3) chốt các quyết định ở
  `knowledge.md` § "Chờ chốt"; (4) tạo Unity project + `.gitattributes` LFS.
