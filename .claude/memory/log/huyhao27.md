# Session log — huyhao27 (mới nhất trên cùng, giữ ≤ 15 mục)

## 2026-12-01 (chiều) — Sprint 1B + Sprint 2A của Platform
- **Đã làm**: PR xếp chồng sau #9 — #11 Net IP (1B-01), #12 Worlds lưu/mở (1B-05), #13 Flow scene (1B-04), #14 Relay (1B-02),
  #15 DayCycle (2A-01), #16 đồng bộ ngày + tự lưu (2A-02), #17 .bak + profile/settings (2A-03), #18 format mảnh map + `Docs/chunk-guide.md` (2A-05),
  #19 DevTools F1 + overlay (2A-04). Hai lượt reviewer, đã sửa hết mục "nên sửa".
- **Verify**: 206/206 EditMode; 2 instance thật (Editor host + bản build `-novent-join`): join IP, seed, theo scene, người vào sau nhận ngày, cheat qua mạng; build release không có DevTools.
- **Tiếp theo**: Hào review + merge theo thứ tự PR; 1A-04 (cloud project) để thử Relay thật; 1B-03 (Vũ) mở khoá request client→host → mới thử được cheat/vote từ client; 3A-01..03.
- **Vướng/bẫy**: NetworkManager tạo lúc chạy không tự biết prefab mạng → phải nạp `DefaultNetworkPrefabs` (đã sửa). Build làm đổi `Assets/Settings/*` + `ProjectSettings.asset` — đừng commit.

## 2026-12-01 — hợp đồng Platform 1A (session, request, module) + netcode
- **Đã làm**:
  - PR #6 (1A-07 ISessionLauncher + FakeSessionLauncher), #7 (1A-06 RequestChannel + Forwarder), #9 (1A-05 IGameModule/ModuleCatalog) — PR chồng nhau, merge theo thứ tự.
  - PR #8 (1A-03: NGO 2.14.0 / MPS 2.5.0 / MPPM 2.0.2, knowledge chốt netcode + giữ glTFast); PR #10 (README Shared/Events).
  - Lên main: rule + skill architecture theo luật module (1A-08), CLAUDE.md git flow + AGENTS.md (1A-02).
  - 1A-01: tạo nhánh `config`, đặt `dev` làm mặc định.
- **Verify**: MCP compile 0 lỗi, EditMode 114/114 (đỉnh #9), 75/75 (#8), play mode sạch. Đã chạy reviewer và sửa theo review.
- **Tiếp theo**: merge #6→#7→#9, #8, #10 → 1B-01 (Net offline + IP), 1B-05 (Save thế giới), 1B-04 (Flow). 1A-04 (Unity Cloud + Relay) làm tay.
- **Vướng**: đổi nhánh khác gói khi Editor mở làm hỏng cache compile (đã ghi bẫy trong knowledge, PR #8).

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
