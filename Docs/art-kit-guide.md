# Bộ art miễn phí dựng sẵn (nhánh `feat/free-art-kit`)

Dùng để thay gray box của chương 1 trong lúc chờ art chính thức. File gốc nằm ở repo asset
(`Assets/NoventAssets/ThirdParty/`, nguồn và giấy phép trong `THIRD_PARTY.md`). Prefab nằm ở
`Assets/_Project/Prefabs/ArtKit/`. Chỉ có hình, collider và animation: chưa có code gameplay hay mạng.

Xem trước: scene `Assets/_Project/Scenes/Dev/ArtKit_Preview.unity`.

## Lấy về

```
git submodule update --init
git lfs pull
git -C Assets/NoventAssets lfs pull
```

## Thay gray box

Giữ nguyên prefab gameplay đang chạy (script, collider, NetworkObject). Tắt `MeshRenderer` của khối cũ, rồi kéo
prefab ArtKit vào làm con. Prefab ArtKit có sẵn `BoxCollider`: xoá đi nếu prefab cha đã có collider.

| Gray box | Prefab trong `ArtKit/` |
|---|---|
| Người chơi | `Characters/PF_Chr_Viet`, `PF_Chr_Niamh` (cao 1 u, gốc ở chân) |
| Niamh không mũ | `Characters/PF_Chr_NiamhNoHelmet` |
| Phòng trạm | `Rooms/PF_Room_KH01_Cryo` … `KH13_Engine` |
| Cả trạm | `Rooms/PF_Station_EmberBlockout` |
| Tường, sàn, cửa, máy, thùng | `Station/PF_Station_*` (một ô 2 × 2 u, tường cao 2 u) |
| Thiên thạch, quặng, tàu, bình Oxy, thùng | `Environment/PF_Env_*` |
| Driftlife | `Driftlife/PF_Drift_Small`, `Flying`, `Large` |
| Hiệu ứng | `Vfx/PF_Vfx_*` |
| UI | `UI/PF_UI_*` là mảnh ghép, `UI/PF_Screen_*` là cả màn (canvas tham chiếu 1920 × 1080) |

## Animator

`Speed` (0 đứng, 0.5 đi, 1 chạy), `Dead` (bool), trigger `Hit`, `Attack`. Người chơi có thêm trigger `Wave`, `Interact`
và bool `Flying` (đang dùng tạm dáng đứng, vì bộ miễn phí không có animation bay).

## Nối UI

`PF_Screen_*` chưa gắn `Panel`. Gắn script `Panel` của màn vào gốc prefab, trỏ tới các con theo tên
(`Oxygen`, `Cargo`, `ToolBelt`, `Rows`, `Grid`, `Close`…), rồi thêm vào `PanelRegistry`. Chữ và số trong prefab là mẫu.

## Thay bằng art chính thức

Đổi sprite/material/model bên trong prefab ArtKit; prefab gameplay không phải sửa. Không sửa file trong `ThirdParty/`.
