# MVP kickoff — netcode, kiến trúc lắp ghép, phase, task cả team

> Trạng thái: **v6** (2026-11-29) — bảng task (module-first, prompt chỉ ghi kết quả + luật bắt buộc) ở Sheet tab List Tasks; quyết định netcode vẫn chờ team duyệt. Trước đó: v3 (2026-11-26). v3: VFX do Huy chọn + order owner gắn; Thơ chỉ 2D, mọi 3D/rig/anim
> là Vũ (AI); sound do Vinh + Hoàng; thêm việc còn sót (cheat/debug, kiểm phiên bản, HUD đồng đội, camera mờ tường, danh sách
> thế giới, sprite 4 hướng, ánh sáng, đa ngôn ngữ, preset ngoại hình, license); Must/Should + đánh giá sức người.
> v2: thêm Huy (GD) + Thơ (art), tách **Owner mảng** khỏi **Người làm**, cân tải dev, dời Steam sang tháng 3,
> khớp lại với biên bản họp 23/11 (`meetings.md`).
> Ngày 1 = Thứ Năm 26/11/2026. Lịch theo ngày lịch; ước lượng = ngày công 1 người (~6 ngày làm/tuần).

## Goal
Ngày **20/12** đủ tính năng MVP (vòng thám hiểm/thu thập + giờ giao thương, co-op 2 người, greybox + art đầu),
**31/12** bản MVP ổn định. Hạ tầng dùng tiếp tới Steam không viết lại: transport thay được, hệ thống cắm/rút độc lập,
mỗi mảng có một owner chịu trách nhiệm trọn đời.

## Đối chiếu với họp 23/11 (`meetings.md`) — plan theo cái nào
| Điểm | Họp 23/11 | Yêu cầu 26/11 của Hào | Plan dùng |
|---|---|---|---|
| Multiplayer | Chơi đơn greybox trước, mạng sau refactor | Netcode + session vững ngay Phase 0, mỗi phase build co-op 2 người | **26/11** (mới hơn; viết đơn rồi refactor sang mạng = viết lại). Báo team ở check-in cuối tuần |
| Mốc | Tính năng ~20/12 → ~10 ngày tích hợp → MVP cuối tháng 12 | Feature MVP trong tháng đầu | **Feature freeze 20/12, MVP 31/12** (khớp cả hai) |
| Phạm vi MVP | 2 luồng: thám hiểm/thu thập + trade hall; cốt truyện làm sau; nuôi sinh vật ngoài MVP | Theo GDD v0.5 | **Họp**: tháng 1 = 2 luồng; trọn chương 1 (truyện, Cinder, boss, đủ loài) = tháng 2 |
| Map/UI trong Unity | Huy thiết kế + lắp map, tích hợp UI | — | Huy lắp mảnh map + UI art; dev viết hệ thống |
| 3D/anim/VFX | Vũ dựng nhân vật chính + vài quái 3D, rig, VFX | — | Vũ nhận ít task code hơn để có thời gian 3D |
| Test | Hoàng (tạm) phụ trách test | — | Hoàng là owner QA: test case, kịch bản mỗi build |
| Git | `feat/*` → `dev` → `main`, nhánh `config` cho GD | `CLAUDE.md` đang ghi PR thẳng `main` | **Theo họp** — task P0-05 tạo `dev` + sửa `CLAUDE.md` |
| Codex (Vinh) | Repo chưa có `AGENTS.md` | — | Task P0-05 thêm `AGENTS.md` trỏ về `CLAUDE.md` |

## Giả định đã dùng
- GDD v0.5 vẫn giữ sau buổi chốt ý tưởng ngày 3; task gameplay có cổng **D3** nhưng P0 không phụ thuộc mechanic.
- GDD ghi "MVP tối đa 2 người, chỉ listen-host"; Hào muốn dedicated + 1–4 → code hỗ trợ từ đầu, triển khai thật tháng 2.
- Nguồn số liệu theo `ky-thuat.md`: markdown `gdd/he-thong/` → JSON → importer Unity → SO (`knowledge.md` đang ghi
  "Sheet → SO" — sửa khi duyệt).
- Thơ là người vẽ chính, chỉ làm trong repo asset (không vào Unity). Hạn cứng của Thơ: **15/12**.

---

## 1. Quyết định netcode

| | NGO 2.x + Multiplayer Services | FishNet 4.7 | Mirror 96 | Photon Fusion 2 | PurrNet |
|---|---|---|---|---|---|
| Unity 6000.3 | Có — 6.3 **chỉ** hỗ trợ NGO 2.x (3.x cần 6000.7+) | Có (build trên 6000.3.17) | Chạy được, chưa có xác nhận 6.3 | Chưa xác minh | Có (≥2022) |
| Listen-host / Dedicated / LAN | Có / Có / Có (UTP direct) | Có / Có / Có (Tugboat) | Có / Có / Có | Host mode / Có / **phụ thuộc Photon cloud** | Có / ? / ? |
| Đường lên Steam | Transport cộng đồng — **không bảo đảm** với 2.x → có thể tự viết | FishySteamworks + Multipass — tốt nhất | FizzySteamworks (ít cập nhật) | Không rõ | Không rõ |
| Chi phí | Relay free 50 CCU TB/tháng, 3 GiB/CCU; Lobby free 10 GiB/tháng | Free (Pro $50) | Free | 100 CCU free, thương mại được, chặn cứng | Free (MIT) |
| Docs / AI viết đúng | Docs chính thức dày; API đổi giữa bản | Gitbook, nhiều link chết, 1 tác giả | Docs nhiều, ổn định | Tốt nhưng gắn cloud | Ít |
| Team đã dùng | Có | — | — | Có (Photon) | — |

Thực tế 2026: **Multiplay ngừng từ 01/04/2026**, Hathora dừng 05/05/2026 → dedicated tự chạy trên VPS Linux
(~6–12 USD/tháng, Singapore). Distributed Authority không hợp "host giữ thế giới" → không dùng.

**Chốt: NGO 2.x (bản 2.x ổn định mới nhất cho 6000.3, không lấy pre-release) + Unity Transport
+ `com.unity.services.multiplayer` 2.2.x (Sessions/Relay) + Multiplayer Play Mode 2.0.**

Lý do: stack chính thức của 6000.3; một codebase cho offline/LAN/online/dedicated; team đã dùng; tài liệu và dữ liệu
AI nhiều nhất; Relay miễn phí đủ cho đồ án; MPPM test 2–4 người trên 1 máy. Steam không gấp → rủi ro transport Steam
được kiểm bằng spike ở tháng 2–3, trước khi cần.

| Chế độ | Cách | Cần internet/UGS |
|---|---|---|
| Offline 1 người | `StartHost`, UTP bind 127.0.0.1, không nhận kết nối | Không |
| LAN | UTP direct IP + tự viết UDP broadcast discovery | Không |
| Online | Sessions + Relay, mã tham gia | Có (anonymous auth) |
| Dedicated | Build profile Linux Dedicated Server, `StartServer` | Tuỳ |
| Steam (tháng 3) | Steamworks.NET + `NetworkTransport` trên SteamNetworkingSockets (SDR), lobby + mời bạn | Steam |

Thay transport sang Steam: gameplay chỉ biết `INetSession`/`ISessionLauncher`; transport chọn trong `Novent.Net` qua
`ITransportProfile` (Direct, Relay, Steam). Spike AppID 480 (P6-06) → transport Steam (tháng 3). **Đường lùi**: spike chứng minh
NGO + Steam không khả thi trong 5 ngày công → FishNet; chỉ viết lại `Novent.Net` + adapter `*.Net` vì gameplay không chứa kiểu netcode.
Rủi ro: API NGO/MPS đổi nhanh → ghim version, link docs `@2.x` vào `knowledge.md`.

---

## 2. Kiến trúc module lắp ghép

### 2.1 Đã có (giữ)
`Services` + `GameBootstrap`, `EventBus<T>`, `PoolService`, `SaveService` (JSON + version, ghi tạm rồi swap), `SeededRandom`,
`INetSession`/`OfflineSession`/`PlayerId`, `Panel`/`PanelService`/`PanelRegistry`/`UIRoot`. Core ← Gameplay ← UI/Net ← Boot.

### 2.2 Đề xuất đổi (đổi quyết định "một `Novent.Gameplay`" trong knowledge)
```
Novent.Core                      Services, EventBus, Save, Rng, Session (interfaces), IGameModule, IRequestChannel<T>
Novent.Gameplay.Shared           Hợp đồng giữa các mảng: ContentId, ItemStack, IInteractable, IInventory, IPlayerStats, IOxygen, event dùng chung
Novent.Gameplay.<Feature>        Player, Oxygen, Combat, Driftlife, World, Inventory, Station, Crafting, Trade, Shop, Upgrade, DayCycle, Story…
Novent.Gameplay.<Feature>.Net    Adapter NGO của feature
Novent.Net                       Session NGO, transport profile, launcher, request router, LAN discovery
Novent.UI / Novent.UI.<Feature>  Kit + màn chung / panel của feature
Novent.Boot                      GameBootstrap + ModuleCatalog
Novent.Editor                    Importer JSON → SO, validator, cheat
```
Luật cắm/rút:
1. Feature **không tham chiếu assembly feature khác** (compiler chặn); cần nhau → interface trong `Gameplay.Shared` hoặc `EventBus`.
2. `IGameModule` (`Install`/`Uninstall`, khai báo `Requires`) + `ModuleCatalog` (SO): rút hệ thống = bỏ tick; thiếu `Requires` → lỗi có tên.
3. `SceneScope`: service chỉ sống trong một scene đăng ký khi load, gỡ khi unload.
4. Request → Apply qua `IRequestChannel<TRequest>`: host chạy handler kèm `PlayerId` người gửi; gameplay không chạm RPC.
   State chung đồng bộ bằng adapter `*.Net` (late join thấy).
5. ID nội dung là string qua `ContentDatabase` — mạng và save gửi ID, không gửi tham chiếu SO.
6. Mỗi feature sở hữu: thư mục code, `Configs/<Feature>/`, `Prefabs/<Feature>/`, panel UI, save key, test.

### 2.3 Chỗ thiếu → task
| Thiếu | Task |
|---|---|
| `INetSession` không phân biệt server/host, không có host/join/leave, trạng thái kết nối | P0-02 |
| `IGameModule`, `ModuleCatalog`, `SceneScope`, `IRequestChannel`, `Gameplay.Shared` | P0-04 |
| Game flow + nạp scene (network scene management) | P1-01 |
| `SaveService` 1 slot → world (host) + profile + settings; chưa giữ `.bak` (GDD yêu cầu) | P1-02 |
| Vòng ngày 5 pha ở host | P1-03, P3-01 |
| Input actions + rebind; camera 45° + hiển thị sprite 2D (cách làm tự chọn) | P0-12, P0-13, P1-16 |
| `ContentDatabase` + importer JSON → SO; spec xuất art | P0-16, P0-14 |
| Interaction (nhấn/giữ E) dùng chung | P0-08 |
| CI/build, audio, LAN discovery + kiểm phiên bản, rớt mạng/vào lại, dedicated | P1-04, P2-13, P2-02, P2-03, P5-05 |
| Cheat/debug cho test, HUD đồng đội, camera mờ tường, chọn/xoá thế giới, sprite 4 hướng, đa ngôn ngữ | P1-18, P3-12, P3-13, P3-17, P0-13, P6-08 |

---

## 3. Owner mảng và cách chia việc

**Owner** chịu trách nhiệm cả mảng: quyết thiết kế kỹ thuật trong mảng, **duyệt mọi PR chạm mảng** (bắt buộc), tự sửa/chỉnh
code người khác làm trong mảng, nhận mọi bug của mảng về sau. **Người làm** implement task được giao, theo hợp đồng owner đặt.
Owner tự làm phần lõi; phần quanh rìa chia cho dev khác để cân tải.

| Mảng | Owner | Gồm | Scene/thư mục owner giữ |
|---|---|---|---|
| **PLT** Platform | Hào (code owner kiến trúc) | Net/session/transport/Steam/dedicated, game flow + scene, vòng ngày, save, CI/build, tài liệu kiến trúc | `Boot`, `Scripts/Core`, `Scripts/Net` |
| **EXP** Expedition | Vũ | Player motor, Interaction, Oxy/Ngạt, combat/lưới, Driftlife + boss, map ghép mảnh + map nhánh, hazard, điểm khai thác, dụng cụ; **mọi model 3D (dựng bằng AI) + rig + animation** | `Expedition` |
| **STA** Station & Economy | Vinh | Túi/Khối, kho chung, Tally, sửa khoang, xưởng, động cơ, giao thương, shop, nâng cấp, hạng cảng, người vớt; tìm + gắn sound phần trạm/giao thương | `Station` |
| **PRE** Presentation, Content & QA | Hoàng | Input, camera + hiển thị sprite, UI kit + màn chung, audio service, importer dữ liệu, truyện/thoại/Sổ tay/tutorial, đa ngôn ngữ, test case + kịch bản build, CI chạy test; tìm + gắn nhạc + sound phần chuyến/UI | `MainMenu` |
| **DES** Design | Huy | GDD, số liệu/JSON, spec hệ thống, mảnh map + layout trạm (lắp trong Unity), UI flow + tích hợp UI art, ánh sáng; **chọn VFX và order owner gắn**; danh sách sound; playtest/cân bằng (nhánh `config`) | `Prefabs/World/Chunks`, `Configs` (dữ liệu) |
| **ART** Art 2D | Thơ | **Chỉ 2D**: concept, map trong/ngoài, nhân vật 4 hướng, Driftlife (bản 2D để Vũ dựng 3D khi cần), item, tàu, UI skin — chỉ repo asset | repo `the-novent-assets` |

VFX: Huy tìm pack + lập bảng "sự kiện → VFX → owner" (D2-05), mỗi owner gắn phần mảng mình (P4-09), chỉnh lẻ dần ở tháng 3–4.
Sound: Huy lập danh sách từ tab AUDIO ASSETS LIST (D2-06); Vinh và Hoàng tìm + gắn (P3-18, P3-19). Mọi asset ngoài (VFX, sound,
font) ghi nguồn + license vào `Docs/licenses.md` — bán trên Steam cần license thương mại.

Việc làm chéo (người làm ≠ owner) trong tháng 1:
| Task | Owner duyệt | Người làm |
|---|---|---|
| Interaction, Điểm khai thác | Vũ | Vinh |
| Map ghép mảnh theo seed | Vũ | Hào |
| Hazard | Vũ | Hoàng |
| Shop | Vinh | Hào |
| CI/build | Hào | Hoàng |
| HUD đồng đội | Hoàng | Vinh |

### Có đủ người làm hết không — trả lời thẳng: **không làm hết 100% trong tháng 1, nhưng phần Must thì vừa khít**
26/11–20/12 = 25 ngày lịch ≈ **21,5 ngày làm** (6 ngày/tuần). Năng suất thực tế khi còn học, review, sửa bug, họp ≈ 75–80%
→ mỗi người **~16–17 ngày công thật**.

| Người | Tổng task P0–P3 | Trong đó Must | Should (trượt sang P4/P5 được) |
|---|---|---|---|
| Hào | 22 | 17,5 | P2-02 LAN discovery (vẫn vào LAN bằng IP), P3-03 Shop, P3-04 tài liệu |
| Vũ | 21 (6,5 là 3D/rig/anim) | 19,5 | P3-09 Driftlife 3D (dùng sprite 2D của Thơ) |
| Vinh | 22 | 18 | P3-19 sound, P3-12 HUD đồng đội, phần bơm khí/tip của P3-10 |
| Hoàng | 21,75 | 18,75 | P3-18 sound, P3-17 danh sách thế giới, P3-13 camera mờ tường |
| Huy | 20,25 | 18 | D3-01 kịch bản ch.1 (cho tháng 2), D3-02 layout Cinder |
| Thơ | 16,5 (+2 nếu kịp) trong ~17 ngày làm đến 15/12 | 16,5 | A3-03 |

Kết luận:
- **Must** của dev vẫn hơn sức thật 1–3 ngày, nặng nhất là **Vũ** (vừa code Expedition vừa 3D). P4 (21–31/12, 11 ngày) là đệm:
  ~4 ngày đầu hứng phần trễ, còn ≥5 ngày sửa bug trước `mvp-1.0`.
- **Should** không ai cam kết trong tháng 1; xong Must sớm thì nhận Should, không thì trượt sang P4 rồi P5.
- Thứ tự cắt khi trễ quá 3 ngày ở check-in: Should → bơm khí/tip → nâng cấp trục thứ 2 → hazard thứ 2 → loài thứ 2
  (MVP vẫn đủ 2 luồng thám hiểm + giao thương).
- Giả định cần xác nhận: mỗi người làm ~6 ngày/tuần, 6–7 giờ/ngày cho đồ án. Ít hơn thì Must không vừa — phải cắt tiếp.

Tránh đụng nhau: chỉ sửa scene mình giữ (Huy lắp map trong prefab mảnh, không mở scene `Expedition` khi Vũ đang sửa);
test riêng ở `Scenes/Dev/<Tên>_*.unity`; `GameBootstrap`/`ModuleCatalog`/`Gameplay.Shared` đổi qua PR có Hào duyệt.
Nhịp: check-in cuối tuần (theo họp) trùng ngày ra build: 28/11, 05/12, 12/12, 20/12.

---

## 4. Phase

| Phase | Ngày | Mục tiêu | Build demo co-op 2 người | Tiêu chí xong |
|---|---|---|---|---|
| **P0 Nền móng** | 26–28/11 | Netcode, hợp đồng module, input, camera, UI kit, túi/kho, chốt style art, chốt ý tưởng | **B0 greybox**: host/join (IP + mã Relay), 2 người bay, nhặt đồ (host phân xử) | 2 máy thấy nhau; 2 người cùng nhặt → đúng 1 người nhận; compile 0 lỗi; test pass |
| **P1 Vòng lõi khung** | 29/11–05/12 | Một ngày tối giản end-to-end | **B1**: menu → tạo/tham gia thế giới → trạm → cửa khí → chuyến (bay, Oxy, khai thác) → về → cất kho → ngủ → lưu → load lại | Load lại khớp kho/Tally/ngày; client thấy đúng pha ngày; CI xanh |
| **P2 Thám hiểm + giao thương v1** | 06–12/12 | Hai luồng MVP bản v1 | **B2**: map ghép mảnh theo seed, combat + choáng, 2 loài, hazard, giao thương v1, xưởng | Cùng seed cùng map 2 máy; rớt mạng 15s đúng luật; 1 vòng giao thương 2 người |
| **P3 MVP đủ tính năng** | 13–20/12 | Đóng vòng kinh tế | **B3 (feature freeze 20/12)**: lưới bắt sống, Ngạt/chia Oxy/kéo về, giao thương v2 (3 cửa neo, bơm khí, tip, hạng cảng), shop, nâng cấp 2 trục, vòng ngày đủ, sound, HUD đồng đội | Chơi nhiều ngày liên tiếp 1 và 2 người không soft lock |
| **P4 Tích hợp art + ổn định** | 21–31/12 | Ráp art (Thơ giao 15/12), bug bash | **MVP 1.0** (tag `mvp-1.0`, 31/12) | 0 bug chặn; chấm MVP checklist phần thuộc phạm vi; build bảo vệ |
| **P5 Trọn chương 1** | 01–13/01 | Truyện + nội dung còn lại | **B5**: 9 mốc truyện + Sổ tay + thoại, Station Cinder + người vớt, đủ 4 loài + Scrapmaw, động cơ gđ1, dụng cụ khai thác, nâng cấp 5 trục, tutorial | Chơi trọn chương 1 (1,5–2 giờ) 1 và 2 người; dedicated chạy trên VPS |
| **P6 Scale + chiều sâu** | 14–25/01 | 3–4 người, chiều sâu, đa ngôn ngữ | **B6**: 4 người, 4 preset, nghiên cứu + khoang sinh quyển, Vành đai trong, tiếng Anh, playtest + tài liệu | 4 người MPPM không lệch; join VPS từ 2 mạng |
| Tháng 3–4 | 26/01–~26/03/2027 | Steam (transport, lobby, mời bạn, trang store + capsule art), chương 2–5, polish visual + VFX chỉnh lẻ, tài liệu đồ án (báo cáo, test report, slide, video demo) | Build mỗi 2 tuần | Theo mốc bảo vệ |

---

## 5. Task — nguồn chính là Sheet

Bảng task (v6, 29/11) ở Sheet GDD, tab **List Tasks** (sheetId 900): 162 task, Sprint 1–4 + Backlog tháng 1. Sửa task trên Sheet, không sửa ở đây.

- **Module trước, nối sau**: nhóm A/B mỗi sprint là module độc lập (asmdef riêng, chỉ tham chiếu Core + Gameplay.Shared, tự chạy trong
  `Scenes/Dev/<Module>_Test`, test EditMode riêng); nhóm C là task "Nối" qua EventBus (event struct ở `Gameplay.Shared/Events`) + build demo.
- Cột mô tả là **prompt dán cho AI**, chỉ ghi kết quả phải đạt + luật bắt buộc (.claude/rules); tên class, pattern, package không bắt buộc
  (vd Cinemachine, billboard) để người làm tự chọn. Số hướng vẽ sprite chưa chốt — 1A-14 chốt cùng Huy + Thơ. Task không có prompt là việc tay. Không estimate giờ. Chỉ bàn phím + chuột (bỏ tay cầm).
- Lịch tính lại từ 29/11 (26–28/11 chưa có commit code). S1 B1 05/12 · S2 B2 12/12 · S3 freeze 20/12 · S4 `mvp-1.0` 31/12.

## 7. Rủi ro lớn nhất
0. **Sức người**: Must vừa khít, Vũ quá tải nhẹ (§3). Check-in mỗi cuối tuần so tiến độ với Sheet; trễ >3 ngày thì cắt theo thứ tự ở §3.
1. **Art một người, hạn 15/12, ~16,5 ngày việc trong ~17 ngày làm**: thứ tự ưu tiên theo họp (map trong → map ngoài → nhân vật → item → UI);
   A3-03 cắt được; thiếu thì dùng placeholder/asset mua bù (họp đã chấp nhận).
2. **Code viết như chơi đơn rồi lệch khi có 2 người** → request/apply từ P0; PR nào cũng có bước MPPM 2 người + owner duyệt.
3. **Team chưa thống nhất "mạng ngay từ đầu"** (họp 23/11 chốt ngược lại) → Hào trình lý do ở check-in 28/11 cùng B0.
4. **Owner thành nút thắt review** (Hào giữ Core/Shared) → hợp đồng xong D2; owner duyệt trong 24 giờ, quá hạn thì người làm nhắc.
5. **API NGO/MPS đổi nhanh, AI trộn bản** → ghim version, link docs đúng bản trong knowledge.
6. **Dữ liệu GD chưa có** (`xuat-data.mjs` chưa làm) → số tạm trong SO; P2-11 thay dữ liệu thật.
7. **Transport Steam cho NGO 2.x chưa được xác nhận** → spike P6-06; đường lùi FishNet.

## Verification (mỗi build)
Compile 0 lỗi (`refresh_unity` + `read_console`), EditMode test pass (`run_tests`), kịch bản build của Hoàng với MPPM host + 1 client
+ 1 lần late join; build thật trên 2 máy cho B0, B1, B3, MVP 1.0.
