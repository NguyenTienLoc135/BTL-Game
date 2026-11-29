# Hướng dẫn đọc code (ôn vấn đáp)

## 1. Một câu tóm tắt kiến trúc

**Luật chơi viết bằng C# thuần (Core), giao diện chỉ hiển thị và gửi lệnh.** Người chơi và máy đi qua **cùng một cửa**:

```
Nút bấm / AI  ──GameCommand──▶  MatchCoordinator.SubmitAction  ──sửa──▶  GameState
     ▲                                                                      │
     └──── QueryLegalActions (được làm gì) ◀── QuerySnapshot (chỉ đọc) ─────┘
```

- `GameState`: nguồn sự thật duy nhất (tiền, đất, vị trí, thẻ, hồi chiêu...).
- `GameSnapshot`: bản chụp **chỉ đọc**, giao diện và AI không sửa được trạng thái.
- `LegalAction`: Core liệt kê sẵn việc được phép làm; giao diện/AI chỉ chọn trong đó.
- `UnityMatchHost`: lớp `MonoBehaviour` nối Unity với Core.

## 2. Bản đồ thư mục (`Assets/_Game`)

| Thư mục | Nội dung | Người phụ trách |
|---|---|---|
| `Scripts/Core`, `Scripts/Properties` | Luật, lượt, tiền, thắng thua | Nguyễn Xuân Hoàng Lộc (A) |
| `Scripts/Board` | Bàn cờ 3D, quân, di chuyển | Hồ Đức Mạnh (B) |
| `Scripts/UI`, `Scripts/Cards`, `Scripts/Presentation` | Giao diện, 14 thẻ | Đinh Phương Ly (C) |
| `Scripts/Characters`, `Scripts/Skills`, `Scripts/AI` | 6 nghề, kỹ năng, máy | Nguyễn Tiến Lộc (D) |
| `Editor/Presentation` | Công cụ **dựng Scene bằng code** (menu Tools ▸ CoTyPhu) | |
| `Tests/Editor` | Kiểm thử EditMode | |

## 3. Các file Core

| File | Làm gì | Hàm nên nhớ |
|---|---|---|
| `GameEnums.cs` | Các kiểu liệt kê | `TurnPhase`, `PropertyLevel` |
| `BoardCatalog.cs` | 32 ô, giá | `BoardCatalog.Get` |
| `GameDomain.cs` | Trạng thái | `GameState`, `PlayerState`, `PropertyState` |
| `MatchFactory.cs` | Tạo trận | `MatchFactory.Create` |
| `MatchActions.cs` | Được làm gì, thực hiện lệnh | `QueryLegalActions`, `SubmitAction` |
| `MatchTurns.cs` | Lượt, gieo, chuyển người | `RollAndMove`, `CompleteLanding`, `CompletePersonalTurn` |
| `MatchMovement.cs` | Đến ô thì xử lý gì | `CompletePresentation`, `BeginLandingResolution` |
| `MatchProperties.cs` | Mua, mua lại, nâng, bán | `BuyCity`, `ForceBuyCity`, `UpgradeCity` |
| `MatchPayments.cs` | Thuê, thuế, thanh lý, phá sản | `CreateObligation`, `SettlePendingObligation` |
| `MatchSkills.cs`, `MatchSkillState.cs` | Kỹ năng | `ExecuteActiveSkill`, `ExecuteUltimate` |
| `MatchCards.cs`, `MatchGiftBatch.cs` | Thẻ sự kiện | `QueryCardActions`, `ExecuteCardChoice` |
| `MatchJail.cs`, `MatchJailRoll.cs` | Nhà tù | `PayToLeaveJail` |
| `MatchVictory.cs` | Đồng hồ, thắng | `CheckImmediateWin`, `FinishByTime` |
| `UnityMatchHost*.cs` | Nối Unity, chia theo màn | `Update`, `ShowOptions`, `HandleResult` |

`MatchCoordinator` và `UnityMatchHost` là **`partial class`**: một lớp viết ở nhiều file cho dễ đọc, khi biên dịch gộp làm một.

## 3b. Hỏi màn hình nào thì mở file nào (`Scripts/Presentation`)

Mỗi màn có **View** (chạy lúc chơi) và **Builder** (dựng giao diện, trong `Editor/Presentation`).

| Màn | View | Builder |
|---|---|---|
| Menu chính | `MainMenu/MainMenuController` | `MainMenuSceneBuilder` |
| Thiết lập trận | `MainMenu/MatchSetupView` | `MatchSetupBuilder` |
| HUD, bàn cờ | `Gameplay/GameplayHudView` | `GameplaySceneBuilder`, `GameplayBoardBuilder` |
| Popup quyết định | `Gameplay/DecisionPopupView` | `GameplaySceneBuilder` |
| Tài sản | `Gameplay/AssetsPanelView` | `AssetsPanelBuilder` |
| Thẻ & trạng thái | `Gameplay/StatusPanelView` | `StatusPanelBuilder` |
| Chọn kỹ năng | `Gameplay/SkillPanelView` | `SkillPanelBuilder` |
| Thẻ sự kiện | `Gameplay/EventCardPopupView` | `EventCardPopupBuilder` |
| Thanh lý | `Gameplay/LiquidationPanelView` | `LiquidationPanelBuilder` |
| Chọn ô trên bàn | `Gameplay/TeleportPicker` | `GameplaySceneBuilder` |
| Chiến thắng, xếp hạng | `Gameplay/MatchResultScreen` | `MatchResultScreenBuilder` |
| Độc quyền | `Gameplay/MonopolyCelebration`, `MonopolyWatcher` | `MonopolyCelebrationBuilder` |

`PresentationGameplayUi` là lớp nối các View này với `UnityMatchHost`.

## 4. Một lượt chơi chạy qua code thế nào

1. `UnityMatchHost.Update` thấy tới lượt ai; HUD bật nút **Tung xúc xắc**.
2. Bấm nút → `OnHudAction` → `Match.SubmitAction(RollDice)` → `RollAndMove`.
3. Core tính đường đi, chuyển `Phase = Moving`.
4. `BoardView` diễn hoạt xong phát `PresentationCompleted` → `CompletePresentation`.
5. `BeginLandingResolution`: ô thuế/thuê thì `CreateObligation`; ô thẻ thì rút thẻ.
6. `QueryLegalActions` trả lựa chọn → `ShowOptions` hiện popup → bấm → `SubmitDecision`.
7. `CompleteLanding`; ra đôi thì gieo tiếp, không thì `CompletePersonalTurn`.
8. Sau mỗi lần đổi chủ: `CheckImmediateWin`.

Máy (AI) bỏ qua giao diện: `AiController.Step` → `HeuristicAi.Choose` chấm điểm từng `LegalAction` rồi gửi lệnh.

## 5. Công thức hay bị hỏi (`EconomyRules`)

- Giá theo cấp: Cọc 40%, Nhà 1 60%, Nhà 2 80%, Nhà 3 100%, Khách sạn 120% giá Nhà 3.
- Tiền thuê gốc: `5% × giá Nhà 3 × [1.5, 2.5, 4, 6, 8]`; cộng/trừ các % rồi mới nhân đôi, cuối cùng làm tròn xuống.
- Bán cho ngân hàng: **50% vốn thực đã bỏ ra** (`BankSaleValue`).
- Mua lại: 200% giá niêm yết (Nhà Đầu Tư tuyệt kỹ: 150%, từ xa).
- Tiền dùng kiểu `long` để không sai số số thực.

## 6. Câu hỏi vấn đáp thường gặp

**Vì sao tách Core khỏi giao diện?** Kiểm thử được luật mà không cần mở game; đổi giao diện không đụng luật; người và máy không thể khác luật.

**Làm sao chống bấm hai lần hoặc lệnh cũ?** Mỗi lệnh mang `Revision` và `DecisionId`; trạng thái đã đổi thì Core từ chối.

**`TurnPhase` để làm gì?** Là máy trạng thái của lượt: mỗi giai đoạn chỉ cho một số hành động.

**Giao diện thay được không?** Được. Host chỉ biết các interface (`IGameplayUi`, `ITilePickerUi`, `ISkillPickerUi`, `ILiquidationUi`, `IMatchResultUi`).

**Máy "thông minh" thế nào?** Không học máy; chấm điểm theo luật tay (`HeuristicAi.Score`), giữ lại một khoản dự phòng.

**14 thẻ nằm đâu?** Chữ và mô tả trong `ScriptableObject` (`EventCardData`); lựa chọn trong `RandomEventCardProvider`; tác động do Core áp dụng (`MatchCards`).

**Ngẫu nhiên mà test được?** Xúc xắc và thẻ đi qua interface (`IDiceSource`, `ICardActionProvider`), test truyền nguồn cố định hoặc seed.

**Scene tạo thế nào?** Dựng bằng code trong `Editor` (menu **Tools ▸ CoTyPhu**), không kéo thả tay, nên chạy lại ra y hệt.

**Kiểm thử ở đâu?** `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`.

## 7. Nên đọc theo thứ tự

`GameEnums` → `BoardCatalog` → `GameDomain` → `MatchActions` → `MatchTurns` → `MatchMovement` → phần của mình → `UnityMatchHost.cs`.
