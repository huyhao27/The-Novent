# Gray-box chương 1 (P1 → P5)

## Goal
Chơi trọn chương 1 (một người, sẵn hợp đồng co-op) trong Unity bằng gray-box đúng tỉ lệ: menu → trạm → chuyến bay →
sửa trạm → Cinder → Cảng → Scrapmaw → động cơ. Số liệu từ GDD v0.6 + bộ CSV `chuong-1` của demo HTML.

## Milestone
Vòng chơi MVP. Cảm giác chơi và visual: nhóm feedback sau; plan này chỉ chốt logic, cấu trúc và chỗ thay art.

## Reuse check
Dùng lại: Core (Services, EventBus, SaveService, RequestChannel, ModuleCatalog, PoolService), Flow, Worlds, UI/Panel*, Net launcher.
Viết lại (dựa GDD v0.5, sai hệ đơn vị): Inventory (Khối → kg), DayCycle (5 pha cũ → Sáng/Chiều/Tối/Ngủ), Player, Cameras, World (chunk prefab → map ghép từ dữ liệu).

## Kiến trúc
- **Mô phỏng tách hình**: luật chơi là C# thuần, chạy bước cố định 50 Hz qua `ISimulation`; MonoBehaviour chỉ vẽ lại trạng thái.
- **Module độc lập**: mỗi `Gameplay/<Feature>` chỉ biết `Gameplay/Shared`. Tắt module trong `ModuleCatalog` thì phần còn lại vẫn chạy.
- **Dữ liệu**: `Assets/_Project/Content/Tables/*.csv` là nguồn duy nhất cho số cân bằng, đọc thành định nghĩa có kiểu qua `IContentDatabase`;
  chữ hiển thị ở `Content/Text/*.csv` theo khóa; số cảm giác tay ở ScriptableObject `Configs/<Feature>`.
- **Thay art**: mọi thứ nhìn thấy lấy từ `VisualCatalog` (id → prefab). Thay sprite 2D bằng model 3D là đổi prefab, không đụng code.
- **Tương tác chung**: phím E/F/G ở trạm, chuyến bay và cảng đi qua một `IInteractionProvider`; thêm vật tương tác = thêm provider.

## Co-op
Chung, host giữ: ngày/pha, kho, Tally, khoang, mốc, thiết bị, map, node, sinh vật, hazard, phiên bán. Riêng từng người: vị trí, Oxy, Cargo, ô trang bị.
Mọi thay đổi trạng thái chung đi qua `IRequestChannel`. Adapter Net cho hệ mới chưa làm ở plan này (chỉ giữ DayCycleNet).

## Steps
1. Hợp đồng `Gameplay/Shared`, bảng dữ liệu, harness biên dịch ngoài Unity. → compile sạch.
2. Module logic: Content, Simulation, Input, Interaction, Map, Player, Gear, Creatures, Hazards, Storage, Equipment, Station, Workshop, Story, Shop, DayCycle, Expedition, Trade. → test từng module.
3. Visual: ảnh demo → PNG, catalog, view từng module, camera (45,45).
4. Scene MainMenu, Station (đi bộ), Expedition, Port + panel UI.
5. Bot chơi hết chương ở EditMode; chơi thật từng phase trong Editor; review.

## Verification
EditMode tests xanh; bot đi từ C1.1 tới C1.9; Play Mode từ MainMenu không có error Console; save → thoát → tiếp tục đúng ngày/pha.

## Risks
Đụng code đồng đội (Player/Inventory/Cameras/World): xóa trên nhánh này, báo trong PR. Lùi: revert nhánh.

## Tiến độ (cập nhật sau mỗi mốc; session mới đọc mục này trước)
Luật chạy: usage phiên 5 giờ đạt 90 % thì agent ghi tiến độ rồi dừng, đợi reset, tự làm tiếp. Không dừng chờ user cho tới khi xong P5.
- [x] Contract Shared, bảng dữ liệu, 11 module luật chơi, art tạm, map (commit tới `61f6491`). Test ngoài Unity đạt.
- [x] UI: 29 panel, dựng bằng menu `Novent/UI/Rebuild Prefabs` (sửa giao diện ở `Scripts/Editor/UI/*Builder.cs`, không sửa tay prefab).
- [x] Cảnh chuyến bay, trạm, cảng: scene đã dựng bằng menu, Play thẳng từng scene không lỗi Console, bay bằng phím được (25/12 02:12).
- [x] Trong Unity: art + `VisualCatalog` + `ContentLibrary` + `ModuleCatalog` đã tạo; 737/737 EditMode test đạt.
- [x] Bot tự chơi hết chương 1 trên 6 seed: 4–5 ngày, 8–9 chuyến, không lỗi luật chặn đường. Ở assembly riêng `Novent.Tests.Autoplay` vì chạy cả chương làm Editor treo nhiều phút.
- [x] `Novent/Scenes/Rebuild All` dựng cả 4 scene, gồm MainMenu.
- [x] `Novent.Editor.Play.PlayDriver` (Editor): tự đi, bay, đào, bấm nút trong Play Mode để kiểm thử.
- [x] Cây cầu ống ở mép sàn trạm: không còn thấy bị cắt trong các ảnh chụp 25/12.
- [x] Chơi thử P1 → P5 trong Play Mode (có dùng cheat vật liệu/mốc để đi nhanh): menu, tạo/chơi tiếp thế giới, bay, đào, bắt Driftlife, Cinder, kéo Ingrid, Xưởng, Shop, Cảng (đơn hướng dẫn), Scrapmaw, chuyến đêm, động cơ, hết chương.
- [x] `novent-reviewer` đọc Core + Gameplay và UI + view; lỗi chơi đơn đã sửa. EditMode 895/895 (25/12 03:32). Bản build Windows dựng được, mở lên không có exception (chưa chơi trong bản build).

### Còn lại (không chặn chơi đơn)
- **Co-op chưa xong**: mạng mới đồng bộ ngày/pha. Trước khi chơi 2 người phải sửa: `EquipmentService` chỉ lưu đồ của host; `TripMap` CacheUsedEvent chỉ ở host;
  `BottleInteraction` hồi Oxy trước khi host nhận; `CreatureSystem` host tin số client gửi; `ExpeditionService` không xoá chuyến khi rời phiên; `TripLoot` một lựa chọn giữ món cho cả nhóm.
- Chưa làm: mảnh vỡ H01 không làm đau Driftlife; chế độ trình diễn của demo; súng giật khi bắn; người chơi khác không nghe tiếng chế/mua/sửa phòng.
- Theo demo HTML 27/12 (đã vào game): bản đồ vành đai mới (LayoutVersion 24), Driftlife rải theo đường bay + tìm đường + choáng khi đâm tường, 3 việc dịch vụ ở Cảng
  (nạp, vá vỏ, chẩn đoán), Ingrid/Linh đi lại và nói chuyện, thẻ qua ngày, chớp xa + mảnh trôi, ảnh lõi boss, E/Space bấm nút, âm thanh.
- Tranh ở `Assets/NoventAssets/Paintings` (900 PNG). Đổi tranh: sửa PNG/`paintings.json` rồi chạy menu `Novent/Art/Rebuild Painted Places`;
  xuất lại từ demo: `python Tools/Art/export_paintings.py <demo đã giải nén> <thư mục ra>`. Phòng có tranh thì ảnh cũ `C3_*`…`C7_*` tự ẩn.
- Âm thanh ở `Assets/NoventAssets/Audio` (WAV, LFS), xuất từ demo bằng `Tools/Audio/export-audio.mjs`; đổi tiếng: thay WAV cùng tên rồi dựng lại Sound Catalog.
- `BeltGapData.cs` đo từ tranh vành đai: đổi tranh vành đai thì phải đo lại.
- Camera từng nhận vị trí NaN một lần khi chạy tốc độ 12x, không tái hiện được; `GameCamera.Place` giờ ghi rõ giá trị hỏng.
- **GD xem cân bằng** (số do bot đo, chưa đổi): chuyến ~2,3 phút (mục tiêu 4–6); túi đầy trước khi thiếu Oxy nên không cần Oxygen Cache; Scrapmaw chết sau 32–36 giây với súng (mục tiêu 1–2 phút);
  một phiên cảng kiếm ~950–1835 Tally; buồng ngủ đông phải nằm trong 3 u quanh B1 mới tính là kéo về, gọi về sớm là mất công kéo.
Đã chốt: map coi khe < 1e-6 u là chạm nhau (lệch nhẹ so với demo, đổi lấy map giống nhau trên mọi máy).
