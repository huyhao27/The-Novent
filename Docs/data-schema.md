# Schema dữ liệu JSON

| | |
|---|---|
| Task | 1A-14 (Hoàng) |
| Nguồn | `ky-thuat.md` mục 2.1 (repo `huycv18/DATN-SP27`, bản 2026-11-20). Tên trường và giá trị đối chiếu với `vat-pham.md`, `combat-driftlife.md`, `tram-va-cang.md` và các tab ITEM LIST, Recipe, Enemy, Upgrade, Customer của Sheet v0.5 |
| Phạm vi | 6 loại: Item, Recipe, Driftlife, Upgrade, Bay (khoang), Ship (loại tàu). Các loại khác của `ky-thuat.md` 2.1 (SalvageNode, Tool, Boss, Zone, Hazard…) thêm sau theo cùng luật |
| Trạng thái | Chờ Huy xác nhận viết được JSON theo file này |

## 1. Luật chung

1. **Mỗi loại một file**, đặt ở `Assets/_Project/Data/Json/`: `items.json`, `item-groups.json`, `recipes.json`,
   `driftlife.json`, `upgrades.json`, `bays.json`, `ships.json`.
2. **Gốc file là object, không phải mảng**: `{ "schemaVersion": 1, "items": [ … ] }`. Lý do: game đọc bằng
   `JsonUtility` có sẵn của Unity (không thêm package), mà `JsonUtility` không đọc được mảng ở gốc.
3. **`id` là chuỗi ổn định** đúng như GDD (`RES-101`, `RCP-101`, `DL-G05`, `UPG-OXY-1`, `KH05`, `TA01`). Đổi tên hiển
   thị không đổi `id`. Tham chiếu sang bảng khác luôn bằng `id`, không bằng tên hay số thứ tự dòng.
4. **Khóa JSON là tiếng Anh camelCase, ASCII không dấu.** Code của repo viết bằng tiếng Anh nên tên trường C# trùng
   khóa JSON. Bảng ở mục 3 có cột tên trường tương ứng trong `ky-thuat.md` (tiếng Việt không dấu) để đối chiếu.
5. **Mọi trường đều phải có mặt**, kể cả khi không dùng. Khi không dùng thì để giá trị trống theo kiểu: chuỗi `""`,
   số `0`, mảng `[]`. `JsonUtility` không phân biệt "thiếu" với "bằng 0", nên số có nghĩa đặc biệt ghi rõ ở từng bảng
   (ví dụ `-1` là miễn).
6. **Enum ghi bằng chuỗi** đúng một giá trị trong danh sách ở mục 2, phân biệt hoa thường. Không ghi số.
7. **Số thập phân dùng dấu chấm**: GDD viết `1,5` thì JSON ghi `1.5`. Không ghi đơn vị trong số (`"60 giây"` là sai,
   ghi `60`). Đơn vị: giây, u, u/s, Tally, Oxy.
8. **Tỉ lệ ghi từ 0 đến 1**: 60% ghi `0.6`.
9. **Nhãn phạm vi**: mọi bản ghi có `scope` là `"MVP"` hoặc `"PostMVP"`. Bản `PostMVP` vẫn được ghi để giữ ID, game
   bỏ qua khi build MVP.
10. **Mỗi lần đổi cấu trúc** (thêm, bớt, đổi tên trường) thì tăng `schemaVersion` và sửa file này trong cùng PR.
    Thêm bản ghi hay sửa số thì không cần.

## 2. Kiểu dùng chung

### 2.1 Enum

| Enum | Giá trị | Theo GDD |
|---|---|---|
| `Scope` | `MVP`, `PostMVP` | Nhãn MVP, Sau MVP |
| `Zone` | `Outer`, `Inner`, `Center`, `None` | Vành đai ngoài, Vành đai trong, Vùng trung tâm, không thuộc dải |
| `ItemGroup` | `Scrap`, `Mineral`, `Part`, `Ice`, `Sample`, `LiveSample`, `Biopsy`, `Consumable`, `Material`, `FarmProduct`, `Feed`, `Cargo`, `EnginePart`, `Blueprint`, `QuestItem`, `Clue`, `Towable` | Phế liệu, Khoáng, Linh kiện, Băng, Mẫu, Mẫu sống, Mẫu sinh thiết, Vật tiêu hao, Vật liệu chế, Sản phẩm nuôi, Thức ăn nuôi, Kiện, Linh kiện lõi, Bản thiết kế, Vật nhiệm vụ, Vật manh mối, Vật kéo |
| `Rarity` | `Common`, `Uncommon`, `Rare`, `Special` | Thường, Ít gặp, Hiếm, Đặc biệt |
| `Carry` | `Bag`, `Cage`, `Tow`, `None` | Vào túi, vào Lồng mẫu, kéo theo, không mang ra ngoài (kho, sổ tay) |
| `CargoSize` | `Small`, `Medium`, `Large`, `None` | Cỡ kiện CGO (`None` cho vật không phải kiện) |
| `Size` | `S`, `M`, `L` | Cỡ Driftlife |
| `Behavior` | `Passive`, `Flee`, `Ambush`, `Swarm`, `Territorial`, `Predator`, `NestGuard` | Hiền, Chạy trốn, Phục kích, Đi bầy, Giữ lãnh thổ, Săn mồi, Đẻ bầy giữ tổ (`combat-driftlife.md` 3.4b) |
| `SpawnKind` | `Single`, `Swarm`, `Nest` | Đơn, đàn, tổ |
| `Capture` | `None`, `Net`, `Tranq`, `BiopsyOnly` | Không bắt được, Súng lưới, Súng gây mê, chỉ sinh thiết |
| `AttackShape` | `Cone`, `Dash`, `Circle`, `Contact`, `Pull`, `Spawn` | Nón, lao thẳng, tròn quanh thân, chạm thân, hút hoặc nuốt, đẻ con |
| `UpgradeFamily` | `OXY`, `BAG`, `THR`, `ENV`, `RACK`, `MIN`, `HAR`, `NET` | Họ trong ID `UPG-<họ>-<bậc>` |
| `UpgradeKind` | `Suit`, `Tool` | Bộ đồ, dụng cụ |

### 2.2 Object dùng chung

**`ItemAmount`**: một lượng vật phẩm.

| Khóa | Kiểu | Ý nghĩa |
|---|---|---|
| `itemId` | string | ID vật phẩm. Trống khi dùng `groupId` |
| `groupId` | string | ID nhóm vật phẩm (`item-groups.json`), nghĩa là "một trong các món của nhóm". Trống khi dùng `itemId` |
| `count` | int | Số lượng, từ 1 |

**`Unlock`**: điều kiện mở. Mọi điều kiện có giá trị phải cùng đúng. Trường không dùng để trống.

| Khóa | Kiểu | Ý nghĩa |
|---|---|---|
| `chapter` | int | Chương sớm nhất, `0` là không yêu cầu |
| `rescueId` | string | Người vớt phải đã cứu (`RS-1` Kỹ sư, `RS-2` Thông dịch viên…) |
| `blueprintId` | string | Bản thiết kế phải có (`BPR-…`) |
| `storyBeat` | string | Mốc truyện đã qua (`C1.8`) |
| `portRank` | int | Hạng cảng tối thiểu, `0` là không yêu cầu |

## 3. Các loại

### 3.1 Item — `items.json`, khóa mảng `items`

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `RES-101`, `CON-101`, `CGO-109`… | id |
| `nameVi`, `nameEn` | string | Tên hiển thị | tenVi, tenEn |
| `group` | ItemGroup | Nhóm | nhom |
| `rarity` | Rarity | Độ hiếm | doHiem |
| `carry` | Carry | Mang thế nào | cachMang |
| `volume` | float | Khối chiếm trong túi. `0` khi `carry` không phải `Bag` | khoi |
| `refValue` | float | GTĐ (giá trị tham chiếu để cân bằng) | gtd |
| `zone` | Zone | Dải | dai |
| `priceTally` | int | Giá bán Tally. `0` là không bán, hoặc giá theo loài (xem dưới) | giaTally |
| `pricePerSpecies` | bool | `true` cho lồng sống CGO-121, 221, 321: giá tính theo loài bên trong lúc chơi | giaTheoLoai |
| `cargoSize` | CargoSize | Chỉ kiện CGO | coKien |
| `needsPrecraft` | bool | Chỉ kiện CGO: cần chế trước ở Xưởng mới đóng được | canChe |
| `packSeconds` | float | Chỉ kiện CGO: thời gian đóng | giayDong |
| `effectStat` | string | Chỉ vật tiêu hao dùng trong chuyến: chỉ số bị đổi, ví dụ `oxy` | hieuUng |
| `effectValue` | float | Lượng đổi, ví dụ `40` | hieuUng |
| `useSeconds` | float | Thời gian dùng | giayDung |
| `maxPerTrip` | int | Tối đa mỗi chuyến, `0` là không giới hạn | toiDaMoiChuyen |
| `scope` | Scope | | nhan |

Nhóm vật phẩm cho công thức kiểu "một trong SMP-212 tới 215": `item-groups.json`, khóa mảng `itemGroups`, mỗi bản ghi
`{ "id": "GRP-…", "members": ["SMP-212", "SMP-213"] }`. ID nhóm do Huy đặt, tiền tố `GRP-`.

### 3.2 Recipe — `recipes.json`, khóa mảng `recipes`

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `RCP-101` | id |
| `nameVi` | string | Tên công thức | |
| `bayId` | string | Khoang chế, ID trong `bays.json` (`KH05` Xưởng) | noiChe |
| `inputs` | ItemAmount[] | Đầu vào | dauVao |
| `output` | ItemAmount | Đầu ra | dauRa |
| `seconds` | float | Thời gian chế. `-1` là qua đêm | giay |
| `unlock` | Unlock | Mở bằng | moBang |
| `scope` | Scope | | |

### 3.3 Driftlife — `driftlife.json`, khóa mảng `driftlife`

Chỉ Driftlife. Lính The Wardens (`WD-…`) và boss (`BS-…`) là file riêng, làm sau.

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `DL-G05` | id |
| `name` | string | Tên loài (`Arc Eel`) | ten |
| `zone` | Zone | Dải | dai |
| `size` | Size | Cỡ | co |
| `behavior` | Behavior | Kiểu hành vi | kieuHanhVi |
| `health` | int | Sinh lực ở bậc dụng cụ 1, chơi một mình. `-1` là không hạ được | sinhLuc |
| `stunThreshold` | int | Ngưỡng choáng. `-1` là miễn | nguongChoang |
| `sleepThreshold` | int | Ngưỡng mê. `-1` là miễn | nguongMe |
| `immunities` | string[] | Miễn thêm, ví dụ `["Damage"]`, `["FrontReflect"]` | mien |
| `detectRange` | float | Vùng phát hiện (u). `0` là không phát hiện | vungPhatHien |
| `speed` | float | Tốc độ thường (u/s) | tocDo |
| `chaseSpeed` | float | Tốc độ khi đuổi hoặc chạy (u/s) | tocDoDuoi |
| `giveUpRange` | float | Khoảng bỏ đuổi (u). `0` là không đuổi | khoangBoDuoi |
| `spawnKind` | SpawnKind | Kiểu sinh | kieuSinh |
| `groupMin`, `groupMax` | int | Số con mỗi điểm sinh | soConMoiDiem |
| `capture` | Capture | Cách bắt sống | batSong |
| `farmable` | bool | Nuôi được | nuoi |
| `drops` | Drop[] | Rơi khi hạ | bangRoiHa |
| `liveItemId` | string | Vật phẩm khi bắt sống hoặc sinh thiết (`LIV-114`) | mauSong |
| `attacks` | Attack[] | Đòn | attacks |
| `scope` | Scope | | nhan |

**`Drop`**: `itemId` (string), `chance` (0–1), `count` (int).

**`Attack`** (`combat-driftlife.md` 3.4b):

| Khóa | Kiểu | Ý nghĩa |
|---|---|---|
| `name` | string | Tên đòn |
| `shape` | AttackShape | Hình dạng |
| `range` | float | Tầm, bán kính hoặc quãng lao (u) |
| `angle` | float | Góc nón (độ), `0` khi không phải nón |
| `dashSpeed` | float | Tốc độ lao hoặc kéo (u/s), `0` khi không có |
| `damageOxy` | float | Oxy mất khi trúng |
| `windup` | float | Báo trước (giây). `0` là không báo trước |
| `active` | float | Đánh: thời gian hitbox bật |
| `recover` | float | Hồi: thời gian đứng yên sau đòn |
| `cooldown` | float | Hồi chiêu |
| `needsTicket` | bool | Cần vé tấn công |

### 3.4 Upgrade — `upgrades.json`, khóa mảng `upgrades`

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `UPG-OXY-1` | id |
| `family` | UpgradeFamily | Họ | ho |
| `axis` | string | Nhãn trục hiển thị (`T-OXY`) | truc |
| `kind` | UpgradeKind | Bộ đồ hay dụng cụ | loai |
| `tier` | int | Bậc (bộ đồ tính từ 0, dụng cụ tính từ 1) | bac |
| `effects` | Effect[] | Chỉ số sau khi nâng | hieuUng |
| `priceTally` | int | Giá Tally | giaTally |
| `materials` | ItemAmount[] | Vật liệu | vatLieu |
| `unlock` | Unlock | Mở bằng | moBang |
| `scope` | Scope | | nhan |

**`Effect`**: `stat` (string, tên chỉ số do dev và GD cùng đặt, ví dụ `oxyMax`, `bagVolume`), `value` (float, giá trị
sau khi nâng, không phải phần cộng thêm).

### 3.5 Bay (khoang) — `bays.json`, khóa mảng `bays`

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `KH05` | id |
| `nameVi` | string | Tên khoang | ten |
| `unlock` | Unlock | Mở ở chương nào, người vớt nào | chuongMo, nguoiVot |
| `repairLevels` | RepairLevel[] | Các lần sửa theo thứ tự. Động cơ chính (`KH13`) có 5 phần tử cho 5 giai đoạn. Khoang có sẵn không cần sửa thì `[]` | capSua |
| `x`, `z` | float | Tâm khoang trên mặt bằng trạm (u) | viTriMatBang |
| `width`, `depth` | float | Kích thước theo trục X và Z (u) | viTriMatBang |
| `scope` | Scope | | |

**`RepairLevel`**: `materials` (ItemAmount[]), `seconds` (float, thời gian giữ phím sửa; mặc định 5 theo
`tram-va-cang.md` mục 3).

### 3.6 Ship (loại tàu) — `ships.json`, khóa mảng `ships`

| Khóa | Kiểu | Ý nghĩa | `ky-thuat.md` |
|---|---|---|---|
| `id` | string | `TA01` | id |
| `nameVi` | string | Tên tàu | |
| `traderId` | string | Thương nhân (`TR-1`). Trống khi tàu không có người tên riêng | thuongNhan |
| `patience` | float | Kiên nhẫn (giây): Dài 60, Vừa 45, Ngắn 30 | kienNhan |
| `tipMultiplier` | float | Hệ số tip | tipHeSo |
| `mixWeight` | int | Trọng số trong túi trộn. `0` là không vào túi trộn (tàu truyện) | trongSo |
| `ordersOnly` | bool | `true`: chỉ gọi các nhóm trong `likes`. `false`: gọi mọi nhóm đã mở, nhóm không có trong `likes` hệ số 1 | |
| `likes` | Like[] | Nhóm hàng hay gọi | thichHang |
| `favoriteItemId` | string | Món mê, tip gấp đôi (`CGO-109`) | mePhan |
| `rules` | string[] | Luật riêng, mỗi luật một khóa do dev cài (ví dụ `PreorderOwner`). Mô tả luật nằm ở `tram-va-cang.md` 2.4 | luatRieng |
| `unlock` | Unlock | Điều kiện mở | moChuong, moHang |
| `scope` | Scope | | nhan |

**`Like`**: `groupId` (string, nhóm hàng cảng `HC10`), `weight` (float, hệ số).

## 4. Ví dụ (số lấy từ GDD bản 2026-11-20)

`items.json`:
```json
{
  "schemaVersion": 1,
  "items": [
    {
      "id": "RES-101", "nameVi": "Mảnh vỏ Cradle", "nameEn": "Hull Shard",
      "group": "Scrap", "rarity": "Common", "carry": "Bag", "volume": 1, "refValue": 1.0, "zone": "Outer",
      "priceTally": 0, "pricePerSpecies": false,
      "cargoSize": "None", "needsPrecraft": false, "packSeconds": 0,
      "effectStat": "", "effectValue": 0, "useSeconds": 0, "maxPerTrip": 0,
      "scope": "MVP"
    },
    {
      "id": "CON-101", "nameVi": "Bình Oxy nhỏ", "nameEn": "Spare Canister",
      "group": "Consumable", "rarity": "Uncommon", "carry": "Bag", "volume": 2, "refValue": 9.1, "zone": "Outer",
      "priceTally": 0, "pricePerSpecies": false,
      "cargoSize": "None", "needsPrecraft": false, "packSeconds": 0,
      "effectStat": "oxy", "effectValue": 40, "useSeconds": 1.5, "maxPerTrip": 2,
      "scope": "MVP"
    }
  ]
}
```

`recipes.json`:
```json
{
  "schemaVersion": 1,
  "recipes": [
    {
      "id": "RCP-101", "nameVi": "Ép tấm thép", "bayId": "KH05",
      "inputs": [ { "itemId": "RES-101", "groupId": "", "count": 3 } ],
      "output": { "itemId": "COM-101", "groupId": "", "count": 1 },
      "seconds": 10,
      "unlock": { "chapter": 1, "rescueId": "RS-1", "blueprintId": "", "storyBeat": "", "portRank": 0 },
      "scope": "MVP"
    }
  ]
}
```

`driftlife.json`:
```json
{
  "schemaVersion": 1,
  "driftlife": [
    {
      "id": "DL-G05", "name": "Arc Eel", "zone": "Outer", "size": "M", "behavior": "Territorial",
      "health": 80, "stunThreshold": -1, "sleepThreshold": 90, "immunities": [],
      "detectRange": 7, "speed": 2.0, "chaseSpeed": 4.5, "giveUpRange": 10,
      "spawnKind": "Single", "groupMin": 1, "groupMax": 1,
      "capture": "Tranq", "farmable": true,
      "drops": [
        { "itemId": "SMP-101", "chance": 1.0, "count": 2 },
        { "itemId": "SMP-114", "chance": 0.6, "count": 1 }
      ],
      "liveItemId": "LIV-114",
      "attacks": [
        { "name": "Lao cắn", "shape": "Dash", "range": 5, "angle": 0, "dashSpeed": 12, "damageOxy": 8,
          "windup": 0.7, "active": 0.4, "recover": 0.8, "cooldown": 3, "needsTicket": true },
        { "name": "Phóng điện vòng", "shape": "Circle", "range": 2.5, "angle": 0, "dashSpeed": 0, "damageOxy": 15,
          "windup": 1.0, "active": 0.3, "recover": 1.2, "cooldown": 8, "needsTicket": false }
      ],
      "scope": "MVP"
    }
  ]
}
```
Arc Eel có nhãn "MVP (chỉ hạ)": bắt sống bằng Súng gây mê và nuôi là phần Sau MVP, nhưng loài vẫn `MVP`. Game MVP
không có `TOL-203` nên không bắt được, không cần thêm trường.

`upgrades.json`:
```json
{
  "schemaVersion": 1,
  "upgrades": [
    {
      "id": "UPG-OXY-1", "family": "OXY", "axis": "T-OXY", "kind": "Suit", "tier": 1,
      "effects": [ { "stat": "oxyMax", "value": 450 } ],
      "priceTally": 930,
      "materials": [
        { "itemId": "COM-101", "groupId": "", "count": 4 },
        { "itemId": "COM-105", "groupId": "", "count": 2 }
      ],
      "unlock": { "chapter": 1, "rescueId": "RS-1", "blueprintId": "", "storyBeat": "", "portRank": 0 },
      "scope": "MVP"
    }
  ]
}
```

`bays.json`:
```json
{
  "schemaVersion": 1,
  "bays": [
    {
      "id": "KH05", "nameVi": "Xưởng",
      "unlock": { "chapter": 1, "rescueId": "RS-1", "blueprintId": "", "storyBeat": "", "portRank": 0 },
      "repairLevels": [
        { "materials": [
            { "itemId": "RES-101", "groupId": "", "count": 8 },
            { "itemId": "RES-103", "groupId": "", "count": 4 },
            { "itemId": "RES-104", "groupId": "", "count": 2 },
            { "itemId": "RES-102", "groupId": "", "count": 3 }
          ], "seconds": 5 }
      ],
      "x": 0, "z": 0, "width": 0, "depth": 0,
      "scope": "MVP"
    }
  ]
}
```
Kích thước và vị trí từng khoang chưa có trong GDD (`tram-va-cang.md` 2.6b chỉ có bố cục). Để `0` tới khi gd-world đặt.

`ships.json`:
```json
{
  "schemaVersion": 1,
  "ships": [
    {
      "id": "TA01", "nameVi": "Loose Bolt", "traderId": "TR-1",
      "patience": 60, "tipMultiplier": 1, "mixWeight": 3,
      "ordersOnly": false,
      "likes": [ { "groupId": "HC10", "weight": 6 } ],
      "favoriteItemId": "CGO-109",
      "rules": [ "PreorderOwner" ],
      "unlock": { "chapter": 1, "rescueId": "", "blueprintId": "", "storyBeat": "C1.8", "portRank": 0 },
      "scope": "MVP"
    }
  ]
}
```

## 5. Kiểm khi nhận file

Trước khi có importer (`ky-thuat.md` 6.2), dev kiểm tay hoặc bằng test EditMode:
- File đọc được bằng `JsonUtility.FromJson` và `schemaVersion` khớp với code.
- Không có `id` trùng trong một file.
- Mọi ID tham chiếu (`itemId`, `groupId`, `bayId`, `rescueId`, `favoriteItemId`…) có trong file chủ.
- Giá trị enum nằm trong danh sách mục 2.1.

## 6. Chưa chốt

| Câu | Ai | Đề xuất |
|---|---|---|
| Huy viết JSON tay hay chờ `tools/xuat-data.mjs` sinh từ markdown (`ky-thuat.md` 6.2) | Huy | MVP viết tay hoặc sinh bằng script, miễn đúng schema này. Exporter làm sau cũng ra đúng định dạng này |
| Danh sách tên `stat` cho `Effect` và `effectStat` | Huy và dev làm Player, Upgrade | Đặt khi làm module Player và Upgrade, ghi bổ sung vào file này |
| Khóa luật riêng của tàu (`rules`) | Huy và dev làm Port | MVP chỉ có TA01 (`PreorderOwner`) và TA02 (`ordersOnly: true`, không cần khóa) |
| Vị trí, kích thước khoang | gd-world | Để `0` tới khi có số |
