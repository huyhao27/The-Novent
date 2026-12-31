# Session log - ahy18 (mới nhất trên cùng, giữ ≤ 15 mục)

## 2026-12-31 - setup lại máy (nhánh `chore/setup-ahy18`)
- **Đã làm**: gộp `dev` mới nhất (`7fff2e2`) vào nhánh, xung đột một dòng ngày ở `INDEX.md`. Cấu hình UnityYAMLMerge, `core.longpaths true`. Unity 6000.3.15f1 đang cài qua Hub.
- **Verify**: `check_kit.py` OK, submodule khớp commit của repo. Chưa mở Editor, chưa compile, chưa chạy test.
- **Bẫy**: lệnh `merge -p %O %B %A %A` trong README không gộp được (`Couldn't locate merge tool to handle extension`), vì git đưa file tạm không có đuôi. Dùng `merge -h -p --force %O %B %A %A`: thử trên repo nháp, khác dòng thì tự gộp, xung đột thật thì git dừng.
- **Tiếp theo**: Editor cài xong thì mở project, chạy EditMode test, Start Server MCP for Unity, kiểm `/mcp`.

## 2026-11-27 - setup máy theo README (nhánh `chore/setup-ahy18`)
- **Đã làm**: `git lfs install`, init submodule `Assets/NoventAssets` (`a650f06`, khớp `origin/main`), cấu hình UnityYAMLMerge, `unity projects add .`.
- **Verify**: `check_kit.py` OK; `unity projects verify` 0 lỗi/147 file; batchmode import lần đầu + EditMode 38/38 pass (266 giây).
- **Phát sinh**: import lần đầu, Unity tự nâng `Mobile_RPAsset.asset` từ k_AssetVersion 12 lên 13 (thêm `m_ReflectionProbeAtlas`), commit ở nhánh này để máy khác khỏi sinh diff lại. Sửa `project-overview.md`: Huy là GD, không phải Lead.
- **Tiếp theo**: mở Editor, Start Server MCP for Unity, kiểm `/mcp`; mở PR nhánh này.
- **Vướng**: chưa chạy PlayMode test, chưa mở Editor có giao diện.
