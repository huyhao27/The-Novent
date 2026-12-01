# AGENTS.md — The Novent (Codex và agent khác)

Nguồn chính là `.claude/CLAUDE.md` và `.claude/rules/*.md` — đọc chúng trước khi sửa gì. File này chỉ tóm tắt.

- Game Unity **6000.3.15f1**, URP, Input System only, co-op 1–4 người (host giữ thế giới). Netcode: NGO 2.x (version ghim trong
  `.claude/memory/knowledge.md`). Trả lời bằng tiếng Việt; code, tên file, comment bằng tiếng Anh.
- **Git flow**: code → nhánh `feat/<việc>` hoặc `fix/<việc>` tạo từ `dev` → PR vào `dev` → `dev` lên `main` khi build ổn.
  Không commit thẳng `dev`/`main`. Thay đổi không phải code (memory, docs, CLAUDE.md, AGENTS.md) commit thẳng `main`.
  Không thêm dòng ghi công AI vào commit/PR.
- **Code ở đâu**: `Assets/_Project/Scripts/<Module>/`, mỗi module một asmdef `Novent.Gameplay.<Module>` chỉ tham chiếu
  `Novent.Core` + `Novent.Gameplay.Shared`; module nói chuyện qua event trong `Gameplay/Shared/Events/` hoặc interface trong
  `Gameplay.Shared`. Chi tiết: `.claude/rules/architecture.md`.
- **Co-op**: state chung chỉ host đổi, qua `IRequestChannel` (`.claude/rules/coop.md`). Kiểu netcode chỉ ở `Novent.Net`.
- **Style C#**: `.claude/rules/csharp.md`. Test EditMode cho logic mới: `.claude/rules/tests.md`.
- **Không sửa**: YAML `.unity/.prefab/.asset/.meta` bằng tay, `Packages/` (trừ khi task yêu cầu cài gói), `Library/`,
  pack bên thứ ba, `Assets/NoventAssets/` (submodule art).
- **Xong** = compile 0 lỗi trong Unity + EditMode test pass + chạy được trong scene `Scenes/Dev/` của module. Chưa chạy = nói rõ chưa verify.
- Task và tiến độ: Google Sheet GDD, tab List Tasks. Quyết định cả team: `.claude/memory/knowledge.md`.
