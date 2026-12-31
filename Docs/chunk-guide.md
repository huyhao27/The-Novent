# Hướng dẫn lắp mảnh map (chunk)

Dành cho người lắp mảnh trong Unity (GD). Luật lấy từ GDD mục II.3 (Map, Spawn Points and Density).
Code: `Assets/_Project/Scripts/Gameplay/World/` (`MapChunk`, `ChunkSpawnSlot`, `ChunkLayout`).
Mảnh mẫu: `Assets/_Project/Prefabs/World/Chunks/Chunk_Sample_Open.prefab`, mở trong scene
`Assets/_Project/Scenes/Dev/World_Test.unity`.

## Kích thước và hướng

| Thứ | Giá trị | Nguồn |
|---|---|---|
| Mảnh | rộng **40 u** (trục X) × sâu **24 u** (trục Z), mặt phẳng Y = 0 | GDD II.3 |
| Gốc mảnh | góc **tây-nam** (X = 0, Z = 0); mảnh chạy tới X = 40, Z = 24 | quy ước code |
| Cổng | rộng **8 u**, nằm **giữa** mỗi cạnh, mỗi cạnh mở hoặc đóng | GDD II.3 |
| Hướng | North = +Z (lên màn hình), East = +X, South = −Z, West = −X | |

Hai mảnh cạnh nhau chỉ thông khi cạnh chạm nhau của cả hai đều mở. Biên trên/dưới của dải là tường dày (máy sinh map lo).

## Lắp một mảnh mới (5 bước)

1. **Tạo gốc**: trong scene `World_Test`, `GameObject > Create Empty`, đặt tên `Chunk_<loại>_<số>`
   (vd `Chunk_Open_02`), Position **(0, 0, 0)**, Rotation 0, Scale 1.
2. **Thêm `MapChunk`** (Add Component → Map Chunk) và điền:
   - **Chunk Id**: id không dấu, không đổi sau khi đã dùng, vd `outer_open_02`.
   - **Kind**: loại mảnh (bảng dưới).
   - **North/East/South/West Open**: bỏ tick cạnh muốn đóng.
   - **Outer Half Only**: tick nếu mảnh chỉ được nằm ở nửa ngoài dải (mảnh Reward luôn tính là có).
   Scene view hiện ngay khung 40×24, cổng xanh (mở) / đỏ (đóng).
3. **Dựng hình** bên trong khung: con của gốc, toạ độ X 0–40, Z 0–24. Sàn mẫu: Plane, Position (20, 0, 12),
   Scale (4, 1, 2.4). Giữ lối đi tới các cổng mở; đường chính rộng ≥ 6 u, khe hở ≥ 3 u (GDD).
4. **Thêm khe sinh**: chuột phải component `MapChunk` → **Add spawn slot** (hoặc tạo con rỗng + Add Component →
   Chunk Spawn Slot). Kéo tới chỗ muốn, chọn **Kind** và **Weight** (> 0; số càng lớn càng hay được bật).
   Scene view vẽ chấm màu + nhãn `Kind ×weight`.
5. **Kiểm**: chuột phải `MapChunk` → **Validate chunk**. Console báo "chunk is valid" hoặc liệt kê lỗi;
   khung trong Scene view chuyển **đỏ** khi mảnh đang sai luật. Đúng rồi thì kéo gốc vào
   `Assets/_Project/Prefabs/World/Chunks/` để thành prefab, xoá bản trong scene.

## Loại mảnh (GDD II.3)

| Kind | Vai | Cổng mở tối thiểu | Khe tài nguyên | Khe Driftlife | Khe hazard | Khe beacon | Tỉ lệ trong kho |
|---|---|---|---|---|---|---|---|
| Open | Khai thác, chỗ thở | 3 | 8 | 2 | 0–1 | 1 | 30% |
| Corridor | Nối, hẹp, có hazard | 2, **đối diện nhau** | 3 | 1 | 1–2 | 0 | 20% |
| Nest | Driftlife tập trung | 2 | 4 | 4 | 0–1 | 0 | 20% |
| Wreck | Xác lớn có túi khai thác, che tầm nhìn | 2 | 10 | 1 | 1 | 1 | 20% |
| Reward | Hàng hiếm, rủi ro cao, chỉ nửa ngoài | 1 | 6 (có khe hàng hiếm) | 2 | 2 | 0 | 10% |

Validate chỉ chặn lỗi làm máy sinh map hỏng (thiếu cổng, khe ngoài khung, trọng số ≤ 0, khe hàng hiếm ngoài mảnh Reward,
thiếu id). Số khe theo bảng là mục tiêu thiết kế — tự đối chiếu, code không ép.

## Loại khe sinh

| Kind | Dùng cho | Màu trong Scene view |
|---|---|---|
| Resource | Điểm khai thác thường | vàng |
| RareResource | Điểm khai thác hàng hiếm — chỉ mảnh Reward | hồng |
| Driftlife | Chỗ sinh Driftlife (đơn, đàn, tổ do máy sinh chọn) | xanh dương |
| Hazard | Mối nguy | đỏ |
| Beacon | Recall Beacon | trắng |
| BranchEntrance | Lối vào map nhánh | xanh lá |

## Lưu ý

- Không đổi tên hay xoá file `.cs` trong `Gameplay/World` — mọi prefab mảnh mất component.
- Không đổi **Chunk Id** của mảnh đã có trong build; save và seed tham chiếu bằng id.
- Không lắp trong scene `Expedition` khi người khác đang sửa scene đó — lắp trong `World_Test` rồi lưu prefab.
- Mỗi người sửa prefab mảnh của mình; hai người cùng sửa một prefab là conflict YAML khó gỡ.
