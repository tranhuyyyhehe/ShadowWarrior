# Shadow Warrior 2.1 (GDD 2.0 + đợt chỉnh sửa Balo / Spell Tree / Training)

Unity 6000.0.73f1, 2D, Built-in RP, Input Manager cũ. ConfigVersion = 3 (không đổi).

> **Chưa được chạy thử trong Unity thật.** Code mới mới chỉ được biên dịch kiểm tra bằng stub (Mono) trên máy dựng, và dữ liệu (trang bị, set, cây phép, save) được chạy thử bằng chương trình test nhỏ. Lần đầu mở project hãy xem Console, báo lỗi (nếu có) để sửa tiếp.

## Cách chạy
1. Mở thư mục này bằng Unity Hub (6000.0.73f1). Edit > Project Settings > Player > Active Input Handling = Input Manager (Old) hoặc Both.
2. Chờ import + compile; project tự dựng Scene/Prefab/Animator/Config. Nếu không tự chạy: menu **Shadow Warrior > Rebuild Project** (bắt buộc nếu mở lại project cũ, vì prefab nhân vật có thêm component mới).
3. Mở `Assets/Scenes/Home.unity` và bấm Play.

## Điều khiển
A/D di chuyển, Space nhảy, chuột trái chém, giữ chuột phải đỡ, **phím 1-4 dùng phép**, ESC Pause. **Đã bỏ lướt né** (Shift không còn tác dụng).

## Thay đổi lần này
1. **Balo** (thay Equipment + Spell Book): trái là nhân vật (ảnh đang idle thật) với 5 ô trang bị hai bên (Helmet / Armor / Legs bên trái, Weapon / Boots bên phải); phải là kho đồ 2 mục **Equipment** và **Spell Book**. Mục Equipment có lọc theo ô, chi tiết món + so sánh + đủ 4 mốc của bộ; mục Spell Book có học / nâng rank / gắn vào ô phép 1-4.
2. **Thêm Quần (Legs)** → 5 ô. 5 bộ x 5 món = 25 món + 15 vũ khí kiểu khác (dagger / spear / greatsword cho từng bộ) + 5 vũ khí boss = **45 trang bị**. Mốc bộ **2 / 3 / 4 / 5 món** (xem bảng dưới). Elite có 5% rơi 1 món (bậc theo chương).
3. **28 phép** (bản 3.13: gỡ 8 phép trùng, còn 38 tính cả tối thượng; 7 mỗi nhánh Attack / Buff / Heal / Control lúc đầu): 12 phép mới = Flame Nova, Spear of Light, Meteor Fall, Mana Surge, Battle Cry, Overdrive, Mana Bloom, Life Siphon, Sanctuary, Gravity Well, Thunder Snare, Time Rift.
4. **Spell Tree** (nút mới ở Home): gốc là Heal, rồi lan ra 4 nhánh. Học phép cần đã học phép cha + đủ cấp tối thiểu (3–35) + 1 cuộn. Có nút mua cuộn ngay trong cây.
5. **Nút Settings ở Home không còn xoay/lắc khi rê chuột** (chỉ phóng nhẹ).
6. **Bỏ lướt né** và mọi set liên quan; set Nightfall làm lại thành set tốc độ.
7. **Hình ảnh**: vẽ lại toàn bộ 73 icon (`Tools/gen_icons.py`), 5 nền gameplay riêng từng chương (`Tools/gen_backgrounds.py` → `Assets/Resources/Backgrounds/chapter_N.png`), chỉnh tỉ lệ HUD (thanh máu/mana nhỏ lại, 4 ô phép gọn, thanh boss, nhãn Wave). Nền Home vẫn là ảnh của bạn.
8. **Tương phản bóng đen với nền**: nền gameplay mới sáng vừa, ít chi tiết ở dải nhân vật đứng; mỗi nhân vật có **viền sáng mỏng** (`RimLight.cs`: Player xanh lơ, quái đỏ cam; chế độ Color-blind đổi sang xanh lơ / vàng).
9. **Animation mượt hơn**: `VisualMotion.cs` thêm chuyển động lò xo lên hình (thở, nhún khi chạy, nghiêng theo hướng đi, giãn khi nhảy, dẹt khi chạm đất, lao khi đánh, giật khi trúng, lật hướng mềm) cho Player, quái và boss. Home: Settings có nút **Home character: Full / Subtle / Still**.
10. **Training Mode** (nút ở Home): dùng bản sao tiến trình (mọi trang bị, mọi phép rank 3, đủ 4 ô phép, level 60), **không thưởng, không ghi đè save thật**. Bảng bên phải (Tab ẩn/hiện): chọn level quái 1–50, tạo Dummy / Warrior / Archer / Rusher / Shield / Caster / Elite / Boss, Clear, bật tắt Bất tử – Mana vô hạn – Không hồi chiêu, bộ đo sát thương (Last / Total / Hits / DPS 5s), mở Balo và Spell Tree ngay trong trận (trận tạm dừng khi mở).

## Bộ trang bị và mốc buff
| Bộ | Chủ đề | 2 món | 3 món | 4 món | 5 món |
|---|---|---|---|---|---|
| Iron | Phòng thủ | +20 HP | Đỡ chỉ nhận 25% sát thương | Cửa sổ đỡ hoàn hảo 0.2s → 0.3s | Sau khi đỡ, đòn kế trong 2s +30% sát thương |
| Crimson | Hút máu | Hút máu 3% | Đòn kết combo trúng đích hồi 4% máu tối đa (thay cho "hạ địch hồi máu", không hợp 1v1) | Dưới 40% máu: +15% ATK, hút máu +6% | Mỗi 10 đòn trúng hồi 8% máu tối đa |
| Nightfall | Tốc độ | +10% tốc chạy | -8% hồi chiêu đánh | Đỡ được đòn: +20% tốc đánh 3s (thay cho "sau khi hạ địch", không hợp 1v1) | +12% tốc chạy; đòn trúng thứ 6 liên tiếp +40% |
| Sun | Phép thuật | Hồi chiêu phép -10% | +20% Mana tối đa | Mana gain +30%, sát thương phép +15% | Sau phép: +20% ATK 3s và phép kế rẻ 30% |
| Eclipse | Lai | +7% mọi chỉ số | +10% sát thương lên Elite/Boss | 1 lần/màn: khiên 25% máu khi máu < 30% | +12% mọi chỉ số; 1 lần/màn hồi sinh 30% máu + 2s bất tử |

Chỉ số gốc mỗi bộ (tổng 5 món) và giá: xem `ItemCatalog` trong `ItemDatabase.cs` (Iron 1200 → Eclipse 17500 Gold). Vũ khí kiểu khác: Dagger (nhanh, ngắn), Spear (xa), Greatsword (chậm, nặng).

## Save
Save version 3 (thêm ô quần). Save v1/v2 cũ tự chuyển; id trang bị cũ đổi sang id mới.

## Cấu trúc
- `Assets/Scripts/Core`: GameConfig, LevelTable/LevelDatabase, ItemDatabase (ItemCatalog), SpellData (cây phép), PlayerProgress (save v3), RewardCalculator, GameManager (có Training), SaveSystem, Icons, Sfx...
- `Assets/Scripts/Gameplay`: PlayerController, EnemyController, BossBrain, SpellController, WaveManager, VisualMotion, RimLight, HomeCharacter, DamageMeter, WarnZone, HomingOrb...
- `Assets/Scripts/UI`: HomeScreen, BackpackPanel, SpellTreePanel, TrainingPanel, ShopPanel (8 tab, thêm Legs), UpgradePanel, SettingsPanel, GameplayController
- `Assets/Resources/Icons` (73), `Assets/Resources/Backgrounds` (5), `Assets/Resources/Audio` (18)
- `Assets/Editor/ProjectBuilder.cs`: dựng prefab/scene (thêm VisualMotion + RimLight cho nhân vật)

## Chỗ mình tự chọn (chỉnh trong code)
- Số liệu 12 phép mới và các mốc set (bảng trên), điều kiện cây phép (cấp 3–35), Cataclysm 2.0 x ATK, Soul Drain 0.3 x ATK mỗi 0.5s, Quake knockback 2.
- Quái mới / boss dùng chung sprite quái cũ, **chỉ khác màu phủ**; chưa có animation đánh riêng cho boss; chưa có nhạc riêng boss/chương.
- Gói mua Gold/Stat trong Shop chỉ là giao diện; Redeem Code chưa có mã.
- Cây phép dùng chung ảnh icon tự vẽ bằng code (đơn giản); thay bằng ảnh đẹp hơn: đặt PNG vào `Resources/Icons/<id>.png`.

## Lưu dữ liệu & UI
`Application.persistentDataPath/shadow_warrior_save.json`; Music/Sound/Warning/Color-blind/Home idle lưu bằng PlayerPrefs. Hiệu ứng UI nằm ở `UIAnim.cs` (dùng thời gian thật nên chạy cả khi Pause).


## 2.2
- Shop đổi sang kiểu thẻ trượt ngang (kéo chuột, lăn chuột, hoặc nút < >); vị trí trượt giữ nguyên sau khi mua.
- 25 icon vũ khí vẽ lại kiểu katana có hào quang và vòng cọ (Tools/gen_swords.py). Vẫn là ảnh tạm vẽ bằng code.

- Cập nhật: 19 icon vũ khí là ảnh AI (Figma Generate Image, 256px, nền đen đã tách trong suốt, lưu thêm ở Tools/ai_swords). Còn eclipse_greatsword và 5 vũ khí boss vẫn là bản vẽ code (gen_swords.py) vì hết credit; muốn thay chỉ cần ghi đè PNG cùng tên trong Resources/Icons.

## 2.3
- Survival: nút Survival ở Home. Wave vô hạn, chỉ số theo bảng level (bắt đầu = nửa level cao nhất đã thắng), Elite mỗi 5 wave, boss mỗi 10 wave (vòng lặp 5 boss, mạnh dần). Giữa wave hồi 15% HP, 30% Mana. Thoát giữa chừng vẫn nhận thưởng; lưu wave cao nhất.
- Mỗi quái cho Gold và EXP riêng (Archer x1.2, Rusher x1.1, Shield x1.3, Caster x1.5, Elite x3, Boss x5), hiện chữ bay khi hạ quái và tổng đang kiếm trên HUD.
- Vũ khí mới: Long Sword, Dagger (đâm đôi, +6% tốc chạy), Spear (đâm xuyên), Odachi (đánh choáng ngắn, rung màn hình), Bo Staff (đánh cả hai phía), Kusarigama (kéo địch lại). Mỗi loại có chuyển động riêng (VisualMotion). Thêm Gauntlets (găng tay: ba cú đấm nhanh, tầm ngắn). Tổng 60 trang bị; icon Bo Staff, Kusarigama, Gauntlets đang dùng tạm ảnh cũ.
- Icon Bo Staff và Kusarigama hiện dùng tạm ảnh Spear và Dagger, chờ tạo ảnh riêng.

## 3.0 Đấu 1v1 kiểu đối kháng (Campaign)
- **Campaign = đấu tay đôi 1v1, thắng 2/3 hiệp**, mỗi hiệp 60s (hết giờ: ai còn nhiều % máu hơn thắng, hoà tính Player thắng). Mỗi hiệp hồi đầy máu; Mana giữ lại (tối thiểu 30%). Banner ROUND / FIGHT / K.O. / PERFECT, quay chậm khi K.O.
- **Đối thủ theo level** (`Core/DuelData.cs` → `DuelRoster`): Warrior, Blade Dancer (Rusher, combo nhanh), Iron Guard (Shield, đỡ nhiều, húc khiên) — Elite ở level 5 và 9 của mỗi chương, boss ở level 10 giữ nguyên kỹ năng riêng (không triệu hồi quái phụ trong 1v1). Độ khó AI tăng dần theo level.
- **Bộ đòn 1 nút theo hướng** (tính theo hướng đối thủ, luôn quay mặt về đối thủ):
  - Bấm đánh: combo 3 đòn (đòn 3 đẩy lùi) · Tiến + đánh: Lunge (đâm lao) · Sát người + tiến + đánh: **Throw** (vật, không đỡ được, quật ngã)
  - Lùi + đánh: Rising Retreat (đòn cao) · S + đánh: **Low Sweep** (đòn thấp, quật ngã) · Đánh trên không: Air Slash (đòn cao)
  - Giữ S: ngồi (né đòn cao) · Chuột phải: đỡ cao/giữa · **S + chuột phải: đỡ thấp/giữa**
  - Phím phụ: W/↑ nhảy, ←/→ đi, J đánh, K đỡ.
- **Độ cao đòn**: dấu tím trên đầu = đòn cao (ngồi né), dấu đỏ ở chân + vệt cảnh báo = đòn thấp (đỡ ngồi hoặc nhảy). Bị quét/vật thì nằm đất ~1s (miễn sát thương lúc nằm và đứng dậy).
- **Mana chỉ nạp khi đánh trúng** (7.5% Mana tối đa), bị đánh (6%), đỡ (3%); **không còn hồi Mana theo giây**. Chỉ số "Mana/s" trên giày / đồ lẻ đổi thành **Mana gain** (+% Mana nhận được; giày bộ +5%…+25%, Skyrunner +40%), mốc 4 bộ Sun thành "Mana gain +30%". Ô chỉ số "Regen" trong Balo/Nâng cấp thành "Gain x…". Áp dụng mọi chế độ.
- HUD 1v1: thanh máu đối thủ bên phải, đồng hồ hiệp, ô hiệp thắng, bộ đếm combo, tên đòn vừa ra; bảng đòn trong menu Pause; gợi ý điều khiển ở level 1-3.
- Thưởng: bằng tổng thưởng của level cũ (thắng 100%, thua mà thắng 1 hiệp 50%, thua trắng 20%, rồi nhân hệ số thua như cũ).
- Survival và Training giữ kiểu nhiều quái nhưng dùng bộ đòn mới.
- **Mỗi vũ khí một lối đánh** (`WeaponStyle` trong `Core/DuelData.cs`, cộng thêm vào ATK/tốc độ/tầm của món đồ): Katana cân bằng, combo 3 · Dagger mỗi đòn 2 nhát, combo 4, nhanh nhất, lao đâm xa · Spear lao và quét xa nhất, đâm xuyên hàng · Odachi rất chậm, sát thương lớn, combo 2, mọi đòn làm khựng và **phá thế đỡ** · Bo Staff mỗi đòn 2 nhát, đánh cả hai phía · Kusarigama tầm xa nhất, kéo địch, **vật bằng xích từ xa** (hồi 3s) · Gauntlets combo 5, mỗi đòn 2 nhát, vật mạnh x1.5, đòn kết hất ngã. Balo hiện tốc độ, tầm, số đòn combo.
- Sửa nhân vật bé đi khi đổi vũ khí: các bộ ảnh vũ khí vẽ cỡ người khác nhau, nay phóng về cùng cỡ với bộ Kiếm (`SheetLib.PlayerScale`). Dấu "!" báo đòn luôn ở trên đầu và nhỏ lại, không che người.
- **Hoạt ảnh theo từng vũ khí**: trước đây nhảy / đỡ / dùng phép / chạy mượn bộ ảnh chung (một ninja khác, không cầm vũ khí; bộ SKILL1 còn có khung lỗi). Nay mọi hành động của Player lấy từ chính bộ ảnh của vũ khí đang cầm (`FighterRig.PlayerSheet` + bảng `PF`): dùng phép = giơ vũ khí lên rồi thu về, đỡ, ngồi, nhảy, đòn kết / đòn trên không chọn đòn hợp vũ khí (Gauntlets kết bằng cú đá cao), khung trúng đòn canh đúng nhát chém của từng vũ khí. Vũ khí boss dùng bộ ảnh Odachi.
- Hoạt ảnh Player giữ bộ ảnh gốc của từng vũ khí (đã thử thay bằng bảng tham khảo rồi quay lại bản gốc). **`AnimationTable.png`** ở thư mục gốc dự án là bảng toàn bộ khung hình 7 vũ khí (Idle, Walk, Attack 1, Attack 2, Hit, Death, mỗi hành động 8 khung, đúng tỉ lệ trong game), kèm ghi chú khung trúng đòn, đòn kết và khung dùng cho đỡ / ngồi / nhảy / dùng phép.
- **Skill Elite từ chương 2** (`Gameplay/EliteSkill.cs`, gán ở `DuelRoster.EliteSkillFor`): 8 trận Elite, mỗi trận 1 skill khác nhau, có báo hiệu và cách chống; đầu trận hiện gợi ý dưới đồng hồ. Lv15 Shadow Dash (lướt xuyên người, đỡ được) · Lv19 Ground Spikes (gai đất dưới chân, nhảy/tránh) · Lv25 Shuriken Volley (3 phi tiêu đòn cao, ngồi né) · Lv29 Blood Rage (máu < 50%: +35% ATK, +30% tốc, hồi 6%) · Lv35 Parry Stance (thế xanh, đánh vào là bị phản + choáng) · Lv39 Leap Slam (nhảy bổ đòn thấp, quật ngã) · Lv45 Soul Drain (vận hồi 14% máu, đánh trúng để ngắt và làm choáng) · Lv49 Blink Strike (dịch chuyển ra sau lưng rồi chém).
- **Chữ to hơn**: khung chi tiết Balo (mô tả 21px, dải chỉ số 20px, mốc set 20px) và mô tả vũ khí trong Shop (ảnh nhỏ lại để dành chỗ, chữ 19-21px).
- **Khung chi tiết món đồ (Balo) làm lại 2 cột**: trái = icon, tên (màu độ hiếm), loại, chỉ số chính, mô tả, dải Speed/Range/Combo, so sánh với đồ đang mặc (xanh tăng / đỏ giảm), nút Equip/Sell; phải = ô thưởng bộ riêng với tiêu đề "X Set  n/5" và 4 mốc có huy hiệu số món (sáng khi đạt). Hết chồng chữ.
- **Hướng dẫn phím (level 1-3)** đổi thành hàng ô "phím / tác dụng" dưới đồng hồ, không che nhân vật, tự ẩn khi Pause / hết trận.
- **Màn kết quả**: khung lớn có hoa văn, tiêu đề có viền + quầng sáng, vạch trang trí, icon cạnh EXP/Gold, mỗi dòng thưởng có nền và màu riêng.
- **Shop**: dòng so sánh với đồ đang mặc có mũi tên và màu đúng (tăng xanh, giảm đỏ, vừa tăng vừa giảm vàng); mô tả vũ khí chữ to hơn.
- **Balo: đồ đang mặc nổi bật** — xếp lên đầu lưới, quầng sáng vàng nhấp nháy, viền vàng dày và nhãn "EQUIPPED".
- **Sửa hình boss**: `BossBrain.SetVisible(true)` (khi boss hiện lại sau chiêu ẩn / sang hiệp mới) từng bật MỌI hình con, kể cả người nộm vẽ bằng code đã ẩn -> hiện thanh Cleaver trắng và thân trắng chồng lên bộ ảnh boss. Nay chỉ bật lại đúng những hình nó đã tắt.
- **Tab Combine của Gems** làm lại: mỗi loại ngọc 1 hàng (icon, tên, số lượng I/II/III), 2 nút "3x I > II" và "3x II > III" kèm phí, nút sáng khi ghép được; bấm icon để xem buff.
- **Rank phép rõ rệt**: R1/R2/R3 = sức mạnh x1.0/1.3/1.6, hồi chiêu 100/88/76%, R3 rẻ Mana 15% và mở **Mastery riêng của từng phép** (35 hiệu ứng khác nhau, ví dụ Slash Wave bắn thêm sóng thứ 2, Meteor rơi 2 thiên thạch, Spear of Light quật ngã, Blood Pact không mất máu, Thousand Cuts thêm nhát kết quật ngã…; nội dung ở `SpellData` hàm `M(...)`, hiệu ứng ở `SpellController.Mastery`). Màn Spell Tree hiện chỉ số rank hiện tại -> rank sau và Mastery.
- **7 phép mới** (vào các ô trống của cây, icon vẽ bằng ChatGPT): Blood Pact, Counter Stance (phản đòn), Soul Link (hút máu bằng đòn đánh), Radiant Burst, Shadow Step (dịch chuyển ra sau lưng), Venom Kunai (độc + làm chậm), Thousand Cuts (6 nhát, bất tử khi chém). Thêm cuối enum `SpellId` nên save cũ không hỏng; các phép không bán ở shop rơi từ boss.
- **Ô phép chưa mở khoá** trên HUD hiện hình ổ khoá và điều kiện mở (Clear Lv 10 / Lv 20).
- **Icon trang bị vẽ bằng ChatGPT (bản mới nhất)**: 71 icon (5 bộ x 11 món, 5 vũ khí boss, 11 đồ lẻ) cùng phong cách tranh vẽ, nền trong suốt, có quầng sáng màu bộ phía sau. Thay cho bộ icon mực tàu bên dưới.
- **Skill chỉ nhắm đối thủ**: Chain Lightning (4 tia vào đối thủ), Thunder Snare (3 tia, choáng), Life Siphon, Binding Chains, Time Rift nay chỉ tác động lên đối thủ; mô tả mọi skill viết lại theo kiểu đấu tay đôi. **Sang hiệp mới mọi skill hồi chiêu xong ngay** (`SpellController.ResetCooldowns`, gọi trong `DuelManager.ResetPositions`).
- (cũ) **Icon trang bị vẽ lại cùng 1 theme** (đĩa giấy cũ + vật phẩm vẽ mực + vòng nét cọ màu bộ + huy hiệu bộ): Iron = vòng sắt, Crimson = lửa, Nightfall = phi tiêu, Sun = mặt trời, Eclipse = trăng khuyết, vũ khí boss = mặt quỷ, đồ lẻ = hình thoi. Kusarigama / Gauntlets / Bo Staff trước đây dùng chung ảnh Dagger / Spear, nay có hình riêng; 11 món đồ lẻ trước đây không có icon nay đã có. Mũ mỗi bộ có crest riêng.
- **HUD trận mới** (`UI/HudBars.cs`): thanh HP/Mana xiên kiểu đối kháng, viền vàng, fill chuyển màu có mép sáng, vệt mất máu; số "hiện tại / tối đa" trên thanh máu cả Player lẫn đối thủ. Trong 1v1 nút Pause dời ra cạnh đồng hồ (trước bị thanh máu đối thủ che).
- **Sửa nền nút lệch khung**: Unity co `frame_btn.png` (188x95) về 128x64 khi import, còn nền đỏ cũ vẽ bằng code 192x96, nên 9-slice hai lớp chia khác nhau. Nay nền là `UI/frame_btn_fill.png`, cắt đúng theo hình khung và cùng kích thước nên luôn khớp.
- **Màn Gems (khảm ngọc)**: bấm vào ngọc trong túi luôn hiện thông số buff; bấm ngọc đang khảm thì lần đầu chỉ xem, bấm lần hai mới tháo (trước bấm là tháo luôn, mất Gold). Chế độ Combine hiện buff cấp hiện tại và cấp sau.
- **Skill cho 1v1**: phép lan giữa nhiều quái nay dồn vào một đối thủ khi chỉ có một — Chain Lightning (4 tia, dội lại mục tiêu, 1.2x, -15%/tia), Thunder Snare (3 tia, tia dư đánh lại đối thủ gần nhất), Life Siphon (1.4x vào đối thủ chính, hồi 70%). Shadow Rain và Frost Zone bám theo đối thủ (Frost thêm 0.4x ATK/giây). Quake và Meteor quật ngã (boss: choáng). Repel Pulse, Gravity Well, Binding Chains có thêm sát thương; Spear of Light 2.4x. Mọi phép không bị khiên của Iron Guard đỡ. Survival vẫn lan nhiều quái như cũ.
- **Balo có tab Gems**: lưới đủ 16 loại ngọc (chưa có thì tối + "?"), số lượng đang sở hữu (cả trong túi lẫn đang khảm), lọc All / Owned / Weapon / Armor. Bấm vào ngọc để xem tác dụng cả 3 cấp, số lượng từng cấp và đang khảm trên món đồ nào.
- Sửa lỗi cũ: thanh máu nhỏ trên đầu quái nằm ngay trên GameObject của quái, nên lệnh ẩn thanh máu tắt luôn cả quái (quái chết biến mất ngay không có hoạt ảnh ngã; hình nộm Training biến mất). Đã thay bằng `WorldHealthBar.SetVisible`.
- Thông số chỉnh trong `GameConfig` (mục "Đấu 1v1" và "Mana nạp khi đánh"); AI ở `Gameplay/DuelBrain.cs`, điều phối hiệp ở `Gameplay/DuelManager.cs`, HUD ở `UI/DuelHud.cs`.
- Lưu ý: Unity 6000.0.73f1 trên máy không có module `com.unity.modules.textrendering` mà `Packages/manifest.json` khai báo; chạy dòng lệnh (batchmode) sẽ dừng vì lỗi package. Nếu Unity Hub cũng báo lỗi này khi mở, xoá dòng `com.unity.modules.textrendering` trong manifest.

## 3.1 Chơi thử tự động, cân bằng lại, hoạt ảnh, nội dung mới, UI/UX
**Bot chơi thử** (không nằm trong game, mã nguồn ở `Tools/PlayTest/`): toàn bộ phím điều khiển trận đấu đi qua `Core/GameInput.cs`, nên một "bot" có thể bấm phím thay người. Bot chỉ đọc thứ người chơi nhìn thấy (dấu báo đòn, vùng cảnh báo đỏ, máu, Mana), có thời gian phản xạ và tỉ lệ đỡ sai, tự cộng điểm, mua đồ, học phép, khảm ngọc giữa các trận. Dùng nó đánh đi đánh lại cả Campaign để đo độ khó.

**Lỗi và cân bằng tìm ra nhờ chơi lặp lại**
- Sửa lỗi `NullReferenceException` trong `FighterRig.Evaluate`: tín hiệu trúng đòn có thể đổi trạng thái (hết hiệp, bị phản đòn) ngay giữa vòng lặp.
- **Elite quá gắt** (bot giỏi cũng thua trắng màn 5): trong 1v1 máu Elite còn ~1.35 lần đối thủ thường (trước 2.2 lần), công ~1.1 lần, thời gian khựng 75% (trước 50%). Hệ số: `duelEliteHpMult`, `duelEliteAtkMult`.
- **Đòn của đối thủ ra quá nhanh để kịp phản xạ**: thời gian lấy đà tối thiểu giờ từ 0.42s (đầu game) giảm dần còn 0.25s (cuối game), đòn nối combo nhanh hơn 20% (`DuelBrain.Begin`).
- **Đối thủ thường bị khoá choáng tới chết**: sau 7 lần khựng liên tiếp (cuối game còn 4) đối thủ "gồng lại": loé vàng, không bị ngắt đòn 0.5-0.9s và phản công ngay (`DuelBrain.PoiseHits/PoiseSeconds`, thẻ STEADY trên HUD).
- **Chương sau dễ hơn chương đầu** vì đồ mạnh lên nhanh hơn bảng chỉ số quái: đối thủ 1v1 nhân thêm theo chương, máu +20%/chương, công +11%/chương (`duelChapterHpGrowth`, `duelChapterAtkGrowth`); boss chỉ nhân thêm ở chương 4-5 (+12% máu, +6% công mỗi chương; boss cuối thêm x1.25 máu).
- **Boss**: công trong 1v1 còn 80% (`duelBossAtkMult`), máu x0.26 (trước 0.32); boss đầu tiên (màn 10) hạ chỉ số gốc xuống 1500 HP / 52 ATK / 11 DEF.
- Hai đấu sĩ đứng cách nhau xa hơn một chút nên không còn chồng hình lên nhau khi áp sát.
- **Survival**: cung thủ / pháp sư từng đứng bắn từ ngoài mép màn hình (Player bị chặn ở mép sân nên không với tới, trận kẹt cứng); nay mọi quái phải đi hẳn vào sân rồi mới giao chiến, và quái còn khuất ngoài màn hình thì đòn vũ khí không tính (hết kiểu "canh cửa" chém quái chưa thấy mặt).
- **Kết quả bot "tay trung bình" cầm kiếm sau khi chỉnh**: phá đảo 50 màn, 0 lỗi. Chương 1 không thua trận nào (boss màn 10 thắng 2-1 ngay lần đầu; trước khi chỉnh kẹt hẳn ở màn 5). Boss màn 20 và 30 thắng ở lần thử thứ 3, Elite màn 39 thua 1 lần, Elite màn 49 thua 2 lần, boss cuối thắng 2-0 nhưng mất gần hết máu mỗi hiệp. Trận thường chương 4-5 kéo dài 30-100 giây. 6 loại vũ khí còn lại qua màn 1-9 không lỗi (Odachi thua 2 lần ở Elite màn 9). Bot "tay mơ" cầm giáo qua chương 1 với 4 trận thua (Elite màn 9 một lần, boss màn 10 ba lần rồi thắng sau khi cày lại). Survival: bot lên tới wave 10 (boss) trong ~100 giây, không còn kẹt.
- `ProjectBuilder.ConfigVersion` tăng lên 4 (chạy *Shadow Warrior > Rebuild Project* sẽ nạp lại số liệu cân bằng mới vào `GameConfig.asset`).

**Hoạt ảnh gameplay** (`Gameplay/MotionFx.cs`, `FighterRig.SheetFx`)
- **Vệt chém lưỡi liềm** quét theo đường vung vũ khí, khác nhau theo đòn (chém xuống, hất lên, đòn kết 2 lớp, chém lùi, chém trên không) và theo vũ khí (dao găm nhỏ nhanh, đại kiếm to, giáo là vệt đâm thẳng, gậy có thêm nửa vệt sau lưng); đối thủ và boss cũng có. Vệt đứng hình cùng nhân vật lúc hit-stop.
- **Bóng mờ** khi lao đâm, lướt, bị hất văng; dịch chuyển (Shadow Step, Blink Strike...) để lại bóng ở chỗ cũ.
- **Chém trên không = nhào lộn rồi bổ chéo xuống** đối thủ (trước là đứng thẳng trên không mà vẫn trúng địch dưới đất).
- **Khoảnh khắc K.O.**: camera thu gần vào người thua, 2 vòng sóng, tia lửa, mực bắn, rồi trả về (`KoCamera`; biên sân được giữ nguyên lúc thu gần).
- Trúng đòn có **giọt mực đen** bắn theo hướng chém; **đỡ đòn** có loé sáng, vạch chắn, lùi nhẹ và khựng ngắn.
- **Tia sét** (Stun Bolt, Chain Lightning, Thunder Snare...) thành tia gấp khúc có lõi trắng, quầng màu, nhánh phụ.

**Nội dung mới**
- Phép **Twin Shadow** (Buff bậc 4, ô trống cuối cùng của cây, dưới Barrier, rơi từ boss chương 4-5): 8s có bóng song sinh lặp lại mỗi đòn vũ khí với 40% sát thương; Mastery: thêm 3s và mỗi đòn của bóng hồi 2 Mana.
- 2 nội tại vũ khí mới: **Momentum** (mỗi đòn liên tiếp +5% sát thương, tối đa +30%, mất khi bị đánh) và **Opener** (+35% sát thương khi đối thủ còn trên 70% máu).
- 5 món lẻ: Moonpetal Katana (bậc 2, Momentum), Dawnbreaker Staff (bậc 4, Opener), Phantom Greaves (giày bậc 2, +8% tốc chạy), Thornmail (giáp bậc 3, 25% phản 60% sát thương), Oni Mask (mũ bậc 4, +8% chí mạng). Icon dựng lại từ các icon ChatGPT đã vẽ (đổi tông màu) vì lúc làm ChatGPT chưa đăng nhập.

**UI / UX**
- **Thẻ trạng thái** dưới thanh máu của mình và của đối thủ (`UI/StatusChips.cs`): ATK+, DEF+, HASTE, SHIELD, REGEN, PARRY, TWIN, STUN, SLOW, BLEED, RAGE..., có vạch thời gian co dần và nhấp nháy khi sắp hết.
- **Chọn level**: mỗi ô ghi số level, nhãn ELITE / BOSS, tên đối thủ, trạng thái CLEARED / NEXT (ô kế tiếp viền vàng, nhấp nháy) / LOCKED có ổ khoá; tiêu đề chương có "n / 10 cleared".
- **Menu Pause** làm lại: tiêu đề PAUSED, 2 nút cạnh nhau, bảng đòn 2 cột "phím | tác dụng" chữ to, chú giải màu dấu báo đòn. Lớp phủ Pause / Kết quả giờ che đúng cả thanh máu đối thủ và dòng gợi ý.
- **Shop**: mở tab trang bị là trượt thẳng tới bậc đồ cao nhất đã mở khoá, có dòng "Items a - b of n"; kiếm cũng hiện mô tả lối đánh.

## 3.2 Giao diện menu: nền riêng từng tab, nền động, Home mới
- **Mỗi tab một nền riêng** (`Resources/Backgrounds/tab_*.jpg`, dựng từ tranh sẵn có của game: chỉnh màu, làm mờ nhẹ, tối 4 góc để chữ dễ đọc): Character = đền đêm ánh đỏ, Backpack = rừng trúc, Spell Tree = điện thờ tím, Gems = làng đêm xanh lạnh, Shop = cổng thành ánh đuốc, Select Level = nhật thực. Trước đây mọi tab dùng chung 1 nền tĩnh. Muốn đổi nền tab nào chỉ cần thay file cùng tên.
- **Nền động** (`UI/SceneAmbience.cs`): ảnh nền trôi rất chậm, 2 dải sương lướt ngang, hạt theo chủ đề: lá phong rơi + tàn lửa (Home, Character), đom đóm (Backpack), linh hoả tím bay lên + lấp lánh (Spell Tree), lấp lánh (Gems), tàn lửa vàng (Shop), tàn lửa đỏ (Select Level). Chỉ là lớp trang trí dưới cùng, không nhận chuột. Đặt Settings > Idle = "đứng yên" thì nền cũng đứng yên.
- **Home**: logo lơ lửng có quầng sáng thở; các nút trượt vào lần lượt khi mở; **chấm đỏ báo số** trên nút Character (điểm chỉ số chưa cộng) và Spell Tree (cuộn phép học được); **thẻ "NEXT DUEL"** góc dưới phải ghi level + đối thủ kế tiếp, bấm **Fight** vào thẳng trận (phá đảo xong thì thành nút mở bảng chọn level). Mọi nút và bảng cũ giữ nguyên chức năng.

- **Hình boss đúng vai**: boss màn 30 (Marksman) dùng bộ ảnh cung thủ, boss màn 40 (Caster) dùng bộ ảnh pháp sư cầm trượng; trước đây cả 5 boss dùng chung bộ ảnh đấu sĩ to con (`FighterRig.BuildSheet`). Brute, Duelist, Final giữ bộ đấu sĩ, phân biệt bằng màu viền.

## 2.4 Hệ thống ngọc
- Play mở bảng chọn Campaign / Survival / Training (Training, Survival không còn nút riêng ở Home).
- Mỗi vũ khí có tên riêng; thẻ shop xuống dòng, không tràn chữ.
- Ngọc: 12 ngọc vũ khí + 4 ngọc giáp, 3 cấp (`Core/Gems.cs`). Ô khảm: vũ khí bậc 1-2: 1, bậc 3-4: 2, bậc 5: 3, vũ khí boss +1; giáp 1 ô từ bậc 2.
- Nút Gems ở Home: khảm miễn phí, tháo 50 Gold x bậc, ghép 3 ngọc (II: 100 x bậc, III: 300 x bậc). Shop có tab Gems (cấp I: 150/300/500/750/1000 Gold theo bậc đã mở).
- Cơ hội kích hoạt nhân theo vũ khí: Gauntlets 0.5, Dagger 0.6, Kusarigama 0.8, Odachi 1.6, còn lại 1.0 (ngọc giáp không nhân).
- Rơi ngọc cấp I: 3% quái thường, 15% Elite. Boss lần đầu: 1 ngọc cấp II ngẫu nhiên. Survival: wave 10/20/30 thưởng ngọc cấp I/II/III.
- Training: mọi ngọc cấp III cùng hoạt động.
- Save: trường mới gemIds/gemLevels/gemCounts/sockItem/sockIdx/sockGem/sockLvl (không đổi saveVersion).

### 3.3 Hoạt ảnh riêng và hình ảnh chiêu của 5 boss
- **Bộ hoạt ảnh riêng** (`Assets/Resources/Sheet/B1_..B5_*.bytes`, dựng bằng `Tools/BossSheets/gen.ps1` từ các bộ ảnh bóng có sẵn, không vẽ lại nhân vật):
  - Brute (màn 10): bộ đấu sĩ gốc + clip lao húc (LUNGE) và giơ đao gầm gọi lính (RAISE).
  - Duelist (màn 20): bộ song đao + nón lá rộng vành; thêm thế bắt chéo đao trước khi lướt chém; đòn quét thấp dùng nhát chém xoay.
  - Marksman (màn 30): bộ cung thủ + lông vũ trên mũ trùm; thêm ngắm lên trời (mưa tên), chúc cung xuống đất (bẫy gai), chạy lùi bằng clip chạy.
  - Caster (màn 40): bộ pháp sư + vương miện gai và vầng hào quang.
  - Final (màn 50): bộ đấu sĩ + lửa bóng tối cháy dọc lưng và lưỡi đao; thêm LUNGE, RAISE, CAST.
  - `FighterRig.BossSheet` chọn clip theo trạng thái của `BossBrain`; `SheetLib` giờ chỉ tạo texture khi bộ ảnh được dùng lần đầu.
- **Hình ảnh chiêu** (`Gameplay/BossFx.cs`, mọi sprite vẽ bằng code): đất nứt + đá văng (nện đất), vệt gió khi lao húc, sóng gầm + cổng triệu hồi; đường chém lướt + vết chém chữ X, bom khói, phân thân tách bóng; chớp cung hình quạt, mưa tên thật cắm lại trên đất, hạt giống bay rồi gai mọc; thiên thạch rơi kéo đuôi lửa + cột lửa, vòng phép xoay (vùng làm chậm, dịch chuyển, niệm chú), bong bóng khiên; luồng hồn bị hút, mặt trời đen tụ năng lượng rồi hàng cột lửa quét sân; đổi giai đoạn có vòng cột lửa. `BossAura`: 3 đốm hồn quanh pháp sư, tàn lửa quanh ma vương (mạnh dần theo giai đoạn), hơi đỏ khi Brute nổi điên.
- Chỉ đổi hình ảnh: sát thương, tầm đánh, thời gian báo trước của các chiêu giữ nguyên.

### 3.4 Cân bằng vũ khí và giáp (đo bằng bot)
Cách đo: `Tools/PlayTest` `-mode bench` dựng nhân vật chuẩn cho từng bậc (cùng level, điểm cộng, giáp cùng bộ, không phép), cho bot đánh cùng 3 đối thủ với từng loại vũ khí rồi so sát thương/giây và máu mất/giây.

Trước khi chỉnh (sát thương/giây, bậc 1 / bậc 3): Kiếm 31 / 111, Dao găm 43 / 175, Giáo 29 / 110, Đại đao 17 / 82, Gậy 28 / 106, Xích liềm 28 / 108, Găng 32 / 131. Dao găm và Găng vừa mạnh nhất vừa ít mất máu nhất; Đại đao thua xa.

| Vũ khí | ATK (x ATK kiếm) | Hồi đòn | Tầm | Sát thương mỗi nhát | Ghi chú |
|---|---|---|---|---|---|
| Long Sword | 1.0 | 1.0 | 1.0 | 100% | mốc chuẩn |
| Dagger | 0.42 -> 0.5 | 0.65 -> 0.7 | 0.85 | 56% | mỗi đòn 2 nhát nên nhát nhẹ lại |
| Spear | 1.0 | 1.1 -> 1.0 | 1.4 | 106% | |
| Odachi | 1.8 | 1.6 -> 1.4 | 1.25 -> 1.3 | 130% | đòn theo hướng nhanh hơn (1.3 -> 1.18) |
| Bo Staff | 0.9 -> 0.95 | 1.0 | 1.05 -> 1.2 | 100% | đánh 2 phía nên tầm mỗi phía ngắn hơn số ghi |
| Kusarigama | 0.85 | 1.0 -> 1.12 | 1.65 -> 2.3 | 100% | vũ khí tầm xa, xem bên dưới |
| Gauntlets | 0.6 | 0.8 -> 0.85 | 0.65 -> 0.7 | 72% | |

- Hệ số "sát thương mỗi nhát" là `WeaponStyle.dmgScale` (`Core/DuelData.cs`), áp trong `PlayerController.HitPass`; mô tả vũ khí trong shop có ghi con số này.
- Đòn bị đỡ gây 20% sát thương (trước 12%); Odachi 40% (trước 35%). Giúp vũ khí đánh chậm không bị kéo hết giờ trước đối thủ đỡ nhiều.
- Sau khi chỉnh, bậc 3: cả 7 loại nằm trong khoảng 110 - 128 sát thương/giây.
- Món lẻ: các món trước đây hơn hẳn món cùng bậc của bộ ở mọi chỉ số đã được hạ để phải đánh đổi: Thornmail 9/45 -> 7/36 (DEF/HP), Oni Mask 7/45 -> 5/30, Warden Plate 20/120 -> 18/105, Phantom Greaves 3/18 -> 2/10, Traveler's Hood HP 14 -> 8, Berserker Vest HP 30 -> 16, Duelist Mask ATK 12 -> 10. Whisper Twins ATK 31 -> 37, Dawnbreaker Staff ATK 60 -> 64, Skullsplitter hồi đòn 1.7 -> 1.45 (theo thay đổi của loại vũ khí).
- Sửa lỗi: lưu game đôi khi thất bại ("Unable to remove the file to be replaced") và bỏ mất lần lưu đó; `SaveSystem.Save` giờ thử lại rồi chép đè.
- Hạ độ khó 2 chỗ khiến bot cầm kiếm bị kẹt: Elite "Armored" DEF x1.3 -> x1.12 (cộng dồn với khiên và Elite làm DEF gấp đôi, đánh không kịp giờ); boss Caster: thiên thạch x2.0 -> x1.7 ATK, cầu phép x0.8 -> x0.7.
- Kết quả bot (average) sau khi chỉnh, 50 màn: Kiếm thua 8 trận (boss 20 x5, boss 30 x3), Dao găm thua 3 (boss 10), Odachi thua 2 (boss 40, đo trước khi hạ boss Caster). Survival tới wave 33. Không lỗi.
- **Xích liềm thành vũ khí tầm xa** (quăng đầu liềm ra rồi điều khiển bằng xích): tầm 1.65 -> 2.3 (khoảng 3.45 đơn vị, hơn gấp đôi kiếm), vật bằng xích từ 2.8 -> 3.4. Bù lại: hồi đòn 1.0 -> 1.12, đòn theo hướng chậm hơn 10%, đòn lao không còn bước tới, chạy chậm 10%, đối thủ đứng sát người chỉ nhận 75% sát thương. Đòn thường hất nhẹ đối thủ ra (không kéo lại như trước), chỉ đòn kết mới giật đối thủ về. Khi đánh có vẽ sợi xích căng tới hết tầm và đầu liềm ở cuối. Bot đo ở bậc 3: 103 sát thương/giây (kiếm 120).

### 3.5 Bộ âm thanh mới (tổng hợp bằng code)
- Bộ cũ (18 file) đã cất sang `Tools/Audio/old_backup/`; muốn dùng lại chỉ cần chép đè vào `Assets/Resources/Audio/`.
- Bộ mới do `Tools/Audio/gen.ps1` (+ `AudioGen.cs`) tổng hợp: 47 hiệu ứng + 3 bản nhạc, không dùng file thu âm của ai nên không vướng bản quyền. Sửa công thức rồi chạy lại script là có file mới.
- Nhạc nền (thang âm kiểu Nhật trên nốt Rê, lặp liền mạch): `music_menu` (66 bpm: dàn dây nền, koto, sáo trúc), `music_battle` (126 bpm: trống taiko, bass gảy, shamisen), `music_boss` (148 bpm: nặng và tối hơn, chỉ phát ở màn boss). Đổi bài có chuyển mượt (nhỏ dần rồi to dần).
- Giao diện: `ui_click`, `ui_tab` (cộng điểm), `ui_open` / `ui_close` (mở, đóng bảng), `ui_buy` (mua, bán), `ui_equip` (mặc, tháo đồ), `ui_error` (không đủ điều kiện), `ui_levelup` (lên cấp, học phép).
- Vũ khí: tiếng vung riêng từng loại (`swing_blade`, `swing_light`, `swing_heavy`, `swing_staff`, `swing_chain`, `swing_fist`), tiếng trúng theo loại (`hit` lưỡi sắc, `hit_blunt` găng / gậy, `hit_heavy` đòn nặng), `block`, `perfect`, `hurt`, `enemy_die`, `dodge`, `jump`, `land`, `arrow`, `windup`, `windup_ranged`.
- Phép: mỗi hệ một tiếng niệm (`Sfx.Spell`): `spell_fire`, `spell_ice`, `spell_lightning`, `spell_dark`, `spell_wind`, `spell_earth`, `heal`, `buff`, `shield`, `teleport`.
- Boss và trận đấu: `boss_roar`, `boss_slam`, `boss_meteor`, `boss_phase`, `smoke`, `gong` (mở hiệp), `ko`, `win`, `lose`. (`land`, `tick` đã tạo nhưng chưa gắn vào game.)

### 3.6 Vòng nâng cấp: không khí trận đấu, Đụng kiếm, báo nguy máu thấp
- **Không khí từng chương** (`Gameplay/ArenaAmbience.cs`): hạt bay sau và trước nhân vật, dải sương sát đất, tiếng nền lặp riêng. Chương 1 rừng trúc: đom đóm, lá đỏ, gió + dế. Chương 2 đền thác: lá phong rơi, tiếng thác. Chương 3 tường thành: mưa phùn, tiếng mưa. Chương 4 đền tím: hồn ma tím bay lên, gió hú + chuông gió. Chương 5 nhật thực: tàn lửa bốc lên, tro rơi, lửa lách tách + rền trầm. Tắt hạt khi Settings chọn "Still".
- **Đụng kiếm (Clash)**: khi Player đang vung đòn (giữa 30% - 75% thời lượng đòn) mà đối thủ chém trúng từ phía trước trong tầm vũ khí, hai lưỡi chạm nhau: không ai mất máu, cả hai bật lùi, toé lửa, khựng hình, chữ "Clash!", +Mana như khi đỡ. Không áp dụng cho đòn vật / đòn không đỡ được; mỗi lần cách nhau ít nhất 0.6 giây. Bot gặp 0 - 7 lần mỗi trận.
- **Báo nguy máu thấp** (`UI/LowHpFx.cs`): dưới 30% máu, viền đỏ quanh màn hình đập theo nhịp tim + tiếng tim đập (càng ít máu càng nhanh); bị đánh trúng thì viền loé đỏ.
- Âm mới: 5 tiếng nền (`amb_forest`, `amb_water`, `amb_rain`, `amb_wind`, `amb_fire`), `heartbeat`; đã gắn `land` (tiếp đất sau cú nhảy cao) và `tick` (5 giây cuối hiệp).
- Cân bằng: Iron Guard bản Elite chỉ nhân 80% máu so với trước (bot cầm giáo kẹt ở màn 35); chuỗi 3 đòn của boss Duelist báo trước lâu hơn (0.35/0.3/0.45 -> 0.42/0.38/0.5 giây).
- Sửa công cụ test: Unity chạy nền đôi khi không tự thoát và ghi log hàng GB; `Tools/PlayTest/run.ps1` giờ tự dừng đúng tiến trình đó.
- Kết quả bot (average) sau vòng này, 50 màn: Xích liềm thua 7 (boss 30 x2, boss 40 x4, màn 5 x1), Giáo thua 7 trước khi chỉnh Iron Guard (kẹt màn 35) rồi qua hết, Găng thua 4, Gậy thua 0 (156 lần Đụng kiếm). Không lỗi.

### 3.7 Nền trong trận dễ nhìn hơn
- Mỗi chương có thêm bản nền `chapter_N_play.jpg` (tạo bằng `Tools/Backgrounds/bake_play.ps1` từ ảnh gốc, ảnh gốc giữ nguyên): làm mềm chi tiết (nhoè nhẹ, mạnh nhất ở dải sau lưng nhân vật), giảm bão hoà, phủ sương mỏng cùng tông màu chương ở dải nhân vật đứng, tối dần dải trên (sau thanh máu, đồng hồ) và dải dưới, tối nhẹ 4 góc. Nhân vật bóng đen và viền màu nổi hẳn lên, thanh máu không còn bị lá phong đỏ chen vào. `BackgroundFit` ưu tiên bản `_play`, thiếu thì dùng ảnh gốc. Muốn chỉnh độ mềm / sương / tối từng chương thì sửa bảng số trong `bake_play.ps1` rồi chạy lại.
- 4 ô phép chuyển từ giữa đáy màn hình (đè lên chân nhân vật) sang góc phải dưới, có tấm nền tối mờ; khi có nhân vật đứng sau thì cả dãy mờ đi (`UI/SpellBarFade.cs`).
- Hạt không khí (đom đóm, tàn lửa, mưa) to và rõ hơn, sương sát đất đậm hơn một chút.
- Ảnh so sánh trước / sau: `Tools/Backgrounds/preview/before.png`, `after.png`.

### 3.8 Nhịp trận chậm lại, hiệp dài hơn
- Trận đấu mặc định chạy ở 85% tốc độ cũ (`GameSettings.Pace`, áp bằng `Time.timeScale` trong trận): đòn đánh, tốc chạy, cú nhảy, AI đối thủ, chiêu boss và hiệu ứng đều chậm lại đều nhau nên cân bằng giữa các bên giữ nguyên. Menu và Home vẫn chạy tốc độ thường.
- Settings có nút mới **Game speed**: Calm (75%) / Normal (85%, mặc định) / Fast (100%, nhịp cũ).
- Mỗi hiệp dài 2 phút 30 giây thật (trước 60 giây); đồng hồ chạy theo giây thật dù trận đang chậm, hiện dạng phút:giây, 10 giây cuối hiện số to. `GameConfig.duelRoundSeconds` = 150 (config version 5, file asset đã sửa sẵn, không cần Rebuild Project).

### 3.9 Mở rộng vũ khí và phép (bản 2.8)
- **14 vũ khí huyền thoại** (2 món mỗi loại, bán trong Shop theo bậc, độ hiếm Mythic), mỗi món một nội tại mới, có hình ảnh + âm riêng khi kích hoạt (`Gameplay/WeaponFx.cs`):
  - Frostbite (Frostfang Katana, Frost Knuckles): 25% làm lạnh (chậm 40%, 2s), đánh đối thủ đang bị lạnh +15%.
  - Thunderclap (Raijin's Edge, Thunderspire, Storm God Staff): mỗi đòn thứ 5 gọi sét +80% ATK.
  - Venom (Viper Twins, Serpent Fang Spear, Serpent Chain): mỗi đòn thêm 1 tầng độc (tối đa 5), 6% ATK/giây mỗi tầng trong 4s.
  - Phantom (Ghostwhisper, Specter Chain): 18% có bóng ma chém thêm 1 nhát 50%.
  - Berserk (Oni Cleaver, Tiger Claws): càng ít máu càng mạnh, tối đa +40%.
  - Guardian (Mountain Breaker): sau khi đỡ hoặc Đụng kiếm, đòn kế +35% và hồi 3% máu.
  - Arcane (Sage's Staff): +3 Mana mỗi đòn, phép mạnh hơn 15%.
  - ATK bằng 92% vũ khí cùng loại cùng bậc (nội tại bù phần còn lại); tầm và tốc đánh theo loại vũ khí.
- **10 phép tối thượng** ở hàng mới (hàng 6) của cây phép, mỗi cột một phép, mở từ cấp 40-48, bán trong Shop (15000-17500 Gold) và rơi từ boss 4, 5 (`Gameplay/UltimateSpells.cs`): Tempest (8 tia sét), Dragon Flame (rồng lửa quét sân), Mirror Aegis (giảm 50% sát thương + phản 60%), Asura Form (+45% ATK, Haste, hút máu), War Banner (cắm cờ: đứng gần được buff ATK, hồi máu, Mana), Phoenix Rebirth (hồi sinh 1 lần trong 15s), Sacred Rain (mưa thánh hồi máu + gây sát thương), Absolute Zero (đóng băng rồi đập vỡ), Phantom Blades (3 lưỡi bóng xoay quanh người tự chém), Black Hole (hố đen hút, choáng rồi nổ). Mỗi phép có Mastery riêng ở rank 3. Ô phép tối thượng trên cây có viền vàng nhấp nháy; khi dùng có vệt sáng + khựng hình + tên phép.
- Icon mới (24 cái) làm từ icon vẽ tay có sẵn (đổi màu, quầng sáng, lấp lánh, vòng vàng cho phép tối thượng): `Tools/Icons/make_icons.ps1`. Xem nhanh: `Tools/Icons/preview/new_icons.png`, `ultimates.png`.
- Cây phép tự co khoảng cách hàng để 6 hàng vừa khung.
- Test mới: `-mode ultimates` (dùng lần lượt 10 phép, chụp ảnh), `-mode legends` (bot đánh 1 màn với mỗi vũ khí huyền thoại).

### 3.10 Boss Rush và giáp huyền thoại (bản 2.9)
- **Chế độ Boss Rush** (thẻ thứ 4 ở màn chọn chế độ): đánh liên tiếp mọi boss đã hạ trong Campaign theo thứ tự, mỗi boss chỉ 1 hiệp; máu còn lại mang sang trận sau và được hồi thêm 30%. Sau mỗi boss chọn "Next Boss" hoặc "Give up". Lưu kỷ lục số boss hạ liên tiếp và số lần hạ hết. Hạ hết: thưởng 800 x (số boss)² Gold + 1 ngọc (cấp theo số boss). Mỗi trận vẫn nhận thưởng như chơi lại màn đó. Ảnh thẻ: `Backgrounds/mode_bossrush.png` (bóng boss cuối trên nền chương 5).
- **8 món giáp huyền thoại** (Shop, độ hiếm Mythic, chỉ số bằng 85% món cùng ô cùng bậc của bộ, không tính hiệu ứng bộ): Dragonscale Helm (+12% chí mạng), Kitsune Mask (hồi phép -15%, +20% Mana tối đa), Ronin's Haori (hút máu 5%), Shogun Plate (đỡ đòn chỉ nhận 15%, đỡ hoàn hảo dễ hơn), Wind Hakama (+12% tốc chạy, -8% hồi đòn), Bloodbound Greaves (dưới 40% máu: +25% ATK, hút máu 5%), Shadowstep Tabi (+10% tốc chạy, đỡ xong đòn kế +25%), Celestial Sandals (+12% sát thương lên Elite / Boss, phép +8%). Hiệu ứng áp sau hiệu ứng bộ nên không bị ghi đè. Icon làm cùng cách với vũ khí huyền thoại (`Tools/Icons/make_icons.ps1`).
- Test: `-mode bossrush` (bot đánh lượt Boss Rush với nhân vật cấp 58, đồ Eclipse): hạ Brute, Duelist, Marksman rồi thua Caster, kỷ lục ghi đúng 3. Campaign 50 màn sau thay đổi: thua 5 trận, không lỗi. Sửa công cụ chụp UI: nút tab "Gems" trong Backpack trùng tên nút Gems ở Home làm ảnh Spell Tree bị che.

### 3.11 Combo phép (dấu nguyên tố) và sổ Combo Notes
- Mỗi phép tấn công / khống chế có 1 nguyên tố: **Lightning** (Stun Bolt, Chain Lightning, Thunder Snare, Tempest), **Fire** (Flame Nova, Meteor Fall, Dragon Flame), **Ice** (Frost Zone, Absolute Zero), **Shadow** (Shadow Rain, Shadow Step, Venom Kunai, Thousand Cuts, Phantom Blades, Black Hole), **Holy** (Spear of Light, Radiant Burst, Sacred Rain), **Force** (Slash Wave, Quake, Repel Pulse, Gravity Well, Binding Chains). Phép buff / hồi máu không có nguyên tố.
- Phép có nguyên tố để lại **dấu** trên đối thủ 5 giây (thẻ màu dưới thanh máu đối thủ + vòng sáng trên đầu). Phép kế tiếp chạm dấu thì phản ứng ra combo, dấu bị tiêu hao. Giữa 2 combo cách nhau ít nhất 3 giây.
- 13 combo (`Core/SpellCombos.cs`, hiệu ứng ở `Gameplay/ComboSystem.cs`):

| Combo | Cách kích hoạt | Hiệu ứng |
|---|---|---|
| Steam Burst | dấu Băng → phép Lửa | phép Lửa +80%, choáng 0.6s (boss 0.3s) |
| Thermal Shock | dấu Lửa → phép Băng | phép Băng +60%, làm chậm 50% 3s |
| Shatter | Băng + Sét (thứ tự nào cũng được) | thêm 1 đòn 1.5x ATK, choáng 1s |
| Overload | Lửa + Sét | nổ: thêm 1 đòn 1.5x ATK, hất văng |
| Firestorm | Lực + Lửa | lốc lửa: thiêu 60% ATK/giây trong 4s |
| Conduction | Lực + Sét | sét nảy thêm 2 tia 0.6x ATK |
| Glacier Crush | Băng + Lực | thêm 1 đòn 1.2x ATK, quật ngã |
| Eclipse | dấu Bóng tối → phép Thánh quang | bỏ qua DEF, +20% |
| Twilight | dấu Thánh quang → phép Bóng tối | hồi 10% máu, +15 Mana |
| Night Chain | dấu Bóng tối → phép Bóng tối khác | hoàn 40% Mana, giảm 30% hồi chiêu |
| Execution | phép lớn (hệ số ≥ 2) lên đối thủ đang choáng / nằm đất | +50% |
| Empower | phép có nguyên tố khi đang có buff ATK | +25% |
| Resonance | 2 nguyên tố khác nhau còn lại | +15% |

- Khi combo nổ: tên combo to màu riêng, hiệu ứng riêng (hơi nước, mảnh băng vỡ, nổ điện, lốc lửa, nhật thực...), khựng hình, rung màn hình. Lần đầu kích hoạt mỗi combo được ghi vào sổ và thưởng 500 Gold.
- **Sổ Combo Notes** (nút "Combo Notes" góc trên bên phải Spell Tree), dạng icon: 6 ô nguyên tố (icon nguyên tố + icon các phép thuộc nguyên tố, phép chưa học mờ đi); mỗi combo 1 hàng icon A ▶/+ icon B = icon combo + tên + hiệu ứng rút gọn (▶ = phải đúng thứ tự, + = thứ tự nào cũng được). Combo chưa gặp hiện xám với dấu ?. Ô chi tiết phép trên cây cũng ghi nguyên tố của phép.
- Icon: 6 nguyên tố elem_*.png, 13 combo combo_*.png (ghép chéo 2 icon nguyên tố, viền màu combo), làm từ icon phép có sẵn: Tools/Icons/make_combo_icons.ps1.
- **Dấu trên đối thủ**: icon nguyên tố nổi trên đầu, phát sáng màu nguyên tố, nhấp nháy 1.5 giây cuối.
- **Mỗi combo một hiệu ứng riêng** (Gameplay/ComboFx.cs) + banner giữa màn hình (icon + tên + hiệu ứng ngắn, trượt vào, loé màu toàn màn hình; Eclipse làm tối, Execution loé đỏ) (UI/ComboBanner.cs): Steam Burst cột hơi nước phụt lên; Thermal Shock nứt nóng đỏ rồi vòng tinh thể băng; Shatter khối pha lê bọc người rồi vỡ tung; Overload cầu lửa nổ + 8 tia sét toả ra; Firestorm 3 dải lửa xoắn cao gấp đôi người; Conduction 4 cọc sét quanh người, sét nhảy giữa cọc; Glacier Crush hàng gai băng trồi từ chân Player tới đối thủ; Eclipse mặt trời đen vầng vàng + tia sáng giáng xuống; Twilight cột sáng tím vàng + cánh hoa, hạt hồi máu bay về; Night Chain chuỗi mắt xích tím nối 2 người, Mana bay về; Execution chữ X đỏ khổng lồ, khựng lâu; Empower lửa vàng bùng quanh Player; Resonance 2 vòng màu 2 nguyên tố.
- Test: `-mode combos` dùng lần lượt từng cặp phép, cả 13 combo nổ đúng; bot đánh 30 màn đầu tự kích hoạt 48 combo, không lỗi.

### 3.12 Bỏ khoá phép theo boss
- Mọi cuộn phép đều mua được bằng Gold trong Shop, không cần hạ boss. Phép trước đây chỉ rơi từ boss nay có giá cao: bậc 3 (Purify, Repel Pulse) 9000 Gold, bậc 4 (Shadow Rain, Phoenix Blessing, Binding Chains, Meteor Fall, Overdrive, Sanctuary, Time Rift, Counter Stance, Soul Link, Radiant Burst, Thousand Cuts, Twin Shadow) 14000 Gold; phép tối thượng giữ giá 15000 - 17500. Các phép có giá sẵn giữ nguyên.
- Thẻ cuộn trong Shop không còn dòng "Beat Boss N"; thay bằng "Learn now" hoặc "Learn at Lv X" (vẫn cần đủ cấp và đã học phép cha mới học được).
- Boss vẫn cho chọn 1 cuộn miễn phí ở lần thắng đầu và có 25% rơi cuộn ở các lần sau.

### 3.13 Vũ khí theo bậc đa dạng hơn (bản 3.0)
- Mỗi bậc đồ chỉ bán 3 loại vũ khí (trước đây bậc nào cũng đủ 7 loại, chỉ khác số), mỗi loại xuất hiện ở 2-3 bậc; phần lớn có 1 nội tại nhỏ theo chủ đề bộ (ATK 95% vì có nội tại):

| Bậc | Vũ khí |
|---|---|
| 1 Iron | Iron Katana (kiếm), Iron Tanto (dao găm), Iron Bo (gậy) |
| 2 Crimson | Bloodthorn (kiếm, chảy máu), Bloodspire (giáo), Crimson Knuckles (găng, Momentum) |
| 3 Nightfall | Nightfall Executioner (đại đao, 10% choáng), Nightreaper (xích liềm), Shadowneedle (dao găm, +25% lên đối thủ dưới 30% máu) |
| 4 Sun | Sunlance (giáo, +20% tầm, +2 Mana mỗi đòn), Sunstaff (gậy, Opener), Sunfist (găng) |
| 5 Eclipse | Eclipse Blade (kiếm, Momentum), Eclipse Doom (đại đao, kết liễu), Eclipse Reaper (xích liềm, chảy máu) |

- Mọi vũ khí của bậc đều tính vào hiệu ứng bộ của bậc đó. Vũ khí huyền thoại, vũ khí boss và món lẻ giữ nguyên, nên loại nào vắng ở một bậc vẫn có món huyền thoại / boss để dùng.
- Save cũ: vũ khí bộ đã bỏ (ví dụ `sun_sword`, `iron_spear`) tự đổi sang cùng loại ở bậc gần nhất (ưu tiên bậc thấp hơn khi cách đều), ngọc đã gắn chuyển theo, đang cầm thì cầm món mới.
- Test: `-mode weapons` in danh sách vũ khí từng bậc và thử chuyển save.
- Bot đánh 50 màn sau thay đổi: Dao găm thua 1 trận (dù bậc 4 không có dao găm, bot giữ Shadowneedle tới bậc 5), Giáo thua 3. Không lỗi.

### 3.14 Rèn đồ (Forge)
- Trong Backpack, chọn 1 món (vũ khí hoặc giáp) rồi bấm **Forge** để mở lò rèn. Mỗi lần rèn tốn Gold, thành công thì +1 cấp, tối đa +10. Mỗi cấp +7% ATK / DEF / HP gốc của món (mỗi cấp ít nhất +1).
- Tỉ lệ thành công khi rèn lên: +1 100%, +2 95%, +3 90%, +4 80%, +5 70%, +6 60%, +7 50%, +8 45%, +9 40%, +10 35%. Thất bại tới +5 chỉ mất Gold; thất bại khi rèn lên +6..+8 có 30% rớt 1 cấp; thất bại khi rèn lên +9, +10 chắc chắn rớt 1 cấp.
- Giá tăng theo cấp và theo giá món (ví dụ Bloodthorn: 220 → 5600 Gold mỗi lần; Eclipse Blade: 690 → 17410).
- Lò rèn hiện: chỉ số hiện tại → cấp sau, tỉ lệ thành công, hậu quả khi thất bại, giá; búa giáng 3 nhát (tiếng kim loại, rung, tia lửa) rồi hiện SUCCESS / FAILED; bảng tỉ lệ + giá cho cả 10 cấp ở đáy.
- Ô đồ trong Backpack hiện "+N" màu theo cấp; tên và chỉ số món, phần so sánh với đồ đang mặc đều tính cấp rèn. Bán món đã rèn được hoàn 30% Gold đã tốn để rèn. Save cũ không ảnh hưởng (chưa món nào có cấp rèn).
- Code: `Core/Forge.cs` (luật, giá, chỉ số), `PlayerProgress.ForgeItem / ForgeLevel / SellPrice`, `UI/ForgePanel.cs`. Test: `-mode forge`; bot Campaign tự rèn đồ đang mặc tới +6 khi dư Gold.
- Bot (kiếm, average) có rèn đồ: qua 50 màn không thua trận nào (trước khi có rèn: thua 3-8 trận), cuối game còn ~9700 Gold (trước ~16000-21000) vì tiền chuyển sang rèn. Rèn đồ làm game dễ hơn rõ; nếu thấy quá dễ có thể giảm `Forge.PerLevel` (7%/cấp) hoặc tăng giá.

### 3.15 Đợt rà soát giao diện + tối ưu (bản 3.1)
Bot tự chơi, chụp lại mọi màn hình (`-mode ui`, `-mode ui2`, `-mode forge`) và sửa những chỗ lỗi hiển thị:
- **Character / Backpack**: biểu tượng + chữ HP / ATK / DEF / Mana / Gain trên thanh chỉ số bị tràn ra ngoài khung -> dời vào trong, chữ 20.
- **Spell Tree**: nút Combo Notes dời lên góc phải trên, không đè lên cây phép.
- **Shop**: khung nhìn vừa khít 4 thẻ (trước đây thẻ thứ 5 bị cắt dở ở mép phải; bộ đếm "Items x - y" tính lại cho đúng 4 thẻ/trang); tab Gold có 3 gói thì dồn vào giữa, mỗi gói có hình đống xu, gói cuối gắn nhãn BEST VALUE; tên ngọc màu tối (Garnet) được làm sáng cho dễ đọc.
- **Bảng kết quả** (thắng boss, Boss Rush): khi có nhiều dòng thưởng + 3 cuộn phép để chọn thì giãn dòng nhỏ lại, bảng không còn tràn khỏi mép trên màn hình.
- **Training Mode**: bảng điều khiển gọn lại 430x656, nằm giữa nút Pause và thanh phép (trước đây che cả hai); đồng hồ sát thương 2 dòng có tô màu + nút Reset riêng (trước đây chữ đè lên nút); nút Backpack / Spell Tree / Home xếp 1 hàng.
- **Backpack**: tên món trong 5 ô trang bị nằm trên dải tối riêng, không còn đè lên viền vàng; món đã rèn hiện "+N" ở góc ô.
- **Lò rèn**: bảng tỉ lệ ở đáy chữ to hơn, cột của lần rèn kế tiếp được tô khung vàng, các cấp đã qua mờ đi, giá >= 10000 ghi gọn kiểu "17.4k", thêm chú thích hàng.

Cân bằng xích liềm:
- Bot người mới dùng xích liềm kẹt ở boss màn 40 (Caster), thua 18 trận. Nguyên nhân chính: bot không biết lùi giữ tầm khi bị áp sát (người chơi thật sẽ "thả diều"). Bot giờ lùi lại khi đối thủ đứng sát (người mới 35% số lần, trung bình 53%, giỏi 68%).
- Tăng nhẹ xích liềm: hệ số ATK 0.85 -> 0.9, sát thương khi bị áp sát 75% -> 80%. Vẫn giữ điểm yếu: chậm, không có bước lao, -10% tốc chạy.

Tối ưu:
- Game trước đây không giới hạn khung hình (bot đo được ~1000 fps) -> máy chạy hết công suất vô ích. Giờ khoá VSync + 60 fps trong `GameManager.Awake` (bot tự bỏ giới hạn để tua nhanh).
- Chip trạng thái của đối thủ không còn tạo chuỗi mới mỗi khung hình (`SpellCombos.ElementNameUpper` lưu sẵn tên viết hoa); đồng hồ sát thương Training chỉ cập nhật 5 lần/giây.
- Rà các vòng `Update`: không có `Find` / `GetComponent` / LINQ chạy mỗi khung hình; chữ HUD (máu, đồng hồ, combo) chỉ đổi khi giá trị đổi.

Kiểm tra:
- Bot người mới dùng găng tay trước đây kẹt ở màn 30 (Marksman) vì bậc 3 không có găng: bot giờ biết mua vũ khí huyền thoại (lg_*) và so ATK sau rèn -> qua 50/50 màn, thua 1 trận.
- Survival (wave 10), Training, Boss Rush (thắng 3 boss), 13/13 combo, rèn đồ: không lỗi.
- Harness: `Shot()` tự bỏ qua khi chạy không đồ họa (trước đây `-mode combos` không `-graphics` làm Unity crash).

### 3.16 Sao màn chơi, rương sao, Pause mới (bản 3.2)
- **Sao 1-3 cho mỗi màn Campaign** (không tính Boss Rush / Survival / Training):
  - 1 sao: thắng. 2 sao: thắng mà không mất hiệp nào (2-0). 3 sao: thắng 2-0 và có ít nhất 1 hiệp Perfect (không trúng đòn nào) hoặc còn >= 60% máu.
  - Lưu sao tốt nhất của từng màn (`PlayerProgress.levelStars`). Lần đầu đạt 3 sao ở một màn được thưởng thêm `20 + level x 8` Gold.
  - Bảng kết quả: 3 ngôi sao nảy lên lần lượt dưới chữ Victory (có tiếng), kèm gợi ý cách lấy đủ 3 sao nếu chưa đạt.
  - Màn chọn level: ô đã qua hiện hàng sao thay cho chữ CLEARED (save cũ chưa có sao vẫn hiện CLEARED); tiêu đề chương hiện "Stars x / 30" và mốc rương kế tiếp.
  - Ngôi sao được vẽ bằng code (`UI/StarIcon.cs`: thân vàng chuyển sắc, viền nâu, khử răng cưa), không cần thêm ảnh.
- **Rương sao theo chương**: đạt 10 / 20 / 30 sao trong một chương tự mở rương: 300 x chương x mốc Gold; mốc 20 thêm 1 ngọc cấp II, mốc 30 thêm 1 ngọc cấp III (ngẫu nhiên). Hiện trong bảng kết quả.
- **Pause**: thêm nút **Restart** (Campaign: đánh lại màn từ hiệp 1, không nhận thưởng) và 2 thanh chỉnh **Music / Sound** ngay trong trận; nền tối hơn để HUD phía sau không lộ qua tiêu đề.
- Bảng kết quả tự giãn dòng nhỏ hơn khi có từ 7 dòng thưởng trở lên.
- Bot: dòng báo cáo có thêm `kite` (số lần lùi giữ tầm) và `stars`; SUMMARY có tổng sao.

### 3.17 Hiệu ứng phép vẽ tay (ChatGPT) (bản 3.3)
- 16 ảnh hiệu ứng nét vẽ tay do ChatGPT vẽ (4 tấm 2x2, nền đen) thay cho hình vector vẽ bằng code: `slash` (vệt chém lửa), `lightning`, `fireburst`, `iceburst`, `void` (xoáy bóng tối), `holypillar` (cột sáng thánh), `shockwave` (sóng đất), `meteor`, `aura_fire`, `aura_shield`, `aura_heal`, `aura_wind`, `runecircle` (vòng phù chú), `poison`, `chain`, `arcane`; thêm `slash_white` (bản trắng để nhuộm màu).
- Ảnh gốc lưu ở `Tools/FxArt/source/*.jpg`. `Tools/FxArt/cut.ps1 -raw Tools\FxArt\source` tách nền đen thành trong suốt (alpha = độ sáng, giữ đúng sắc màu), cắt sát hình, thu về tối đa 512px, ghi ra `Assets/Resources/FxArt/*.png` (`FxCut.cs`).
- `Gameplay/PaintFx.cs`: `FxArt.Get(tên, pivotY)` nạp sprite (cao 1 đơn vị); `PaintFx.Play(...)` chạy 1 ảnh với phóng to ease-out, hiện/mờ, xoay, bay, nhấp nháy, bám theo nhân vật, lật theo hướng, nhuộm màu; `PaintFx.Strike` (sét đánh xuống), `PaintFx.Span` (kéo dài ảnh giữa 2 điểm, dùng cho xích). Thiếu ảnh thì tự bỏ qua, không lỗi.
- Mỗi lần niệm phép: vòng phù chú nằm trên đất dưới chân + vòng đứng quay sau lưng, nhuộm theo màu hệ phép (phép tối thượng: vòng to hơn).
- Phép đánh: Slash Wave (vệt chém lửa bay), Chain Lightning / Stun Bolt / Thunder Snare (sét giáng xuống), Flame Nova (nổ lửa), Meteor Fall (thiên thạch lao chéo + nổ + sóng đất), Frost Zone (bùng băng + gai băng mỗi nhịp), Quake / Repel Pulse (sóng đất), Shadow Rain (xoáy đen trên trời), Gravity Well (xoáy co lại), Time Rift (khe thời gian sau đối thủ), Shadow Step (xoáy ở chỗ đi và chỗ đến), Radiant Burst / Spear of Light (cột sáng), Venom Kunai (mây độc bám người), Binding Chains (xích bay tới + 2 xích chéo trói), Thousand Cuts (vệt chém tím mỗi nhát).
- Buff: hào quang vẽ tay bùng lên 1 nhịp rồi giữ 1 lớp mờ sau lưng suốt thời gian buff: lửa (ATK Buff, Battle Cry, Overdrive, Blood Pact), khiên lục giác (Iron Skin, Barrier, Sanctuary, Counter Stance), lá xanh hồi máu (Heal, Regeneration, Purify, Soul Link, Life Siphon), gió (Haste, Twin Shadow), cầu mana (Mana Surge, Mana Bloom), Phoenix (lửa + cột sáng).
- 13 combo dùng lại các ảnh trên (Firestorm: hào quang lửa + vòng phù chú bám đối thủ thay cho dải lửa vector; Shatter / Glacier Crush: băng; Overload: nổ lửa + sét; Eclipse: xoáy đen + vòng phù chú + cột sáng; Night Chain: xích; Execution: 2 vệt chém đỏ chéo...).
- 10 phép tối thượng: Tempest (xoáy mây giông + sét), Dragon Flame (đầu rồng là quả cầu lửa vẽ tay), Mirror Aegis (khiên lục giác), War Banner (vòng phù chú lớn trên đất), Sacred Rain (cột sáng mỗi nhịp), Absolute Zero (khối băng vẽ tay), Phantom Blades (lưỡi chém tím xoay quanh), Black Hole (xoáy + vòng phù chú tím).
- Test: `-mode spells -graphics` dùng lần lượt từng phép thường, chụp 3 khung hình mỗi phép (`captures/sp_<phép>_0..2.png`); `SW_ARG` = danh sách phép để chụp riêng.

### 3.18 Chân dung nhân vật + icon trang bị vẽ tay (bản 3.4)
- **Chân dung nhân vật** (Character, Backpack): thay khung hình sprite chiến đấu phóng to (đen, vỡ hạt) bằng chân dung toàn thân ChatGPT vẽ, đổi theo loại vũ khí đang cầm: `Resources/Portraits/hero_<sword|dagger|spear|greatsword|staff|kusarigama|gloves>.png` (thiếu thì dùng `hero.png`). Cùng một nhân vật: ninja-samurai đeo mặt nạ, băng đô và khăn đỏ, áo đỏ đen, giáp vai bạc, viền sáng xanh; có nhịp thở nhẹ (`PortraitBreath`). Code: `PortraitSync.TryPainted` (UI/BackpackPanel.cs), UpgradePanel dùng chung.
- **78 icon vũ khí / giáp** vẽ lại (bộ Iron, Crimson, Nightfall, Sun, Eclipse; 5 vũ khí boss; 16 món lẻ; 22 món huyền thoại). Mỗi bộ một chủ đề màu: Iron sắt xám mộc, Crimson thép tối sơn mài đỏ, Nightfall thép tím + trăng khuyết bạc, Sun vàng-trắng + đĩa mặt trời, Eclipse thép đen + vòng nhật thực xanh ngọc. Icon giữ đúng cách hiển thị cũ: món đồ tách nền + quầng sáng mờ màu theo bộ (món lẻ / huyền thoại: màu chủ đạo của món), 320x320.
- Quy trình (lặp lại được): ChatGPT vẽ tấm 2x2 trên nền chroma xanh lá #00FF00 (món màu xanh lá: nền hồng sen #FF00FF) -> `Tools/FxArt/make_gear.ps1 -sheet N -jpg <ảnh>` (danh sách món + mô tả ở `gear_roster.ps1`) -> `FxCut.Icon`: tách nền chroma (có unmix màu viền, khử ám), bỏ 2% mép ô, thêm quầng sáng, căn giữa. Ảnh gốc: `Tools/FxArt/gear_src/sheet_XX.jpg`, chân dung gốc `Tools/FxArt/source_hero_*.jpg`; icon cũ lưu ở `Tools/FxArt/icons_old/` để khôi phục.
- Chân dung: `FxCut.Chroma` tách nền xanh, giữ khối hình lớn nhất (`KeepMainBody`) để bỏ mẩu của hình bên cạnh.
- **Vệt chém đòn thường**: `HitFx.Slash` chồng thêm vệt trăng khuyết vẽ tay (`slash_white`, nhuộm màu đòn), lưng cong hướng theo chiều chém.
- **Hạt hiệu ứng boss**: 7 hình mẫu vẽ bằng code (lưỡi lửa, khói, vòng phép, bụi gai, mảnh băng, bong bóng khiên, vết nứt) thay bằng hạt vẽ tay trắng đơn sắc (`FxArt/p_*.png`, game tự nhuộm màu), cùng kích thước / điểm neo cũ; thêm `p_spark`, `p_orb`. Ảnh gốc `Tools/FxArt/source_particles.png`.
- **Vùng cảnh báo** (`WarnZone`): vùng chữ nhật thành cột sáng đậm ở chân mờ dần lên trên (thay khối màu đặc), vùng tròn dùng vòng phù chú vẽ tay nằm dẹt trên đất.

### 3.19 Hiệu ứng đòn đánh và chiêu của quái / boss (bản 3.5)
- Thêm 9 hình vẽ tay trắng đơn sắc (ChatGPT, game tự nhuộm màu): `p_arrow` (mũi tên có vệt đuôi), `p_shuriken`, `p_kunai`, `p_claw` (vết vuốt), `p_wave` (sóng chém bay), `p_soul` (hồn ma), `p_impact` (chớp va chạm), `p_portal` (cổng không gian), `p_enrage` (vòng cuồng nộ). Ảnh gốc `Tools/FxArt/source_enemyfx.png`.
- **Mọi đòn chém của quái** (đối thủ đấu tay đôi, quái Survival, boss): `EnemyController.SwingFx` vẽ vệt chém trăng khuyết phía trước khi vung đòn, kể cả lúc trượt. Màu khớp dấu cảnh báo: đòn cao tím (cúi né), đòn thấp đỏ (đỡ thấp / nhảy), đòn giữa cam sáng; Elite pha vàng; boss dùng màu riêng của boss và vệt to gấp rưỡi. Đòn nặng / quật ngã có thêm luồng gió phía sau.
- **Boss**: nện đất (sóng đất + chớp va chạm), lao húc (sóng gió vẽ tay), gầm (2 vòng cuồng nộ xoay), triệu hồi (cổng không gian), Duelist lướt chém (sóng chém bay tiếp về phía trước), phân thân (cổng nhỏ), Marksman (mũi tên vẽ tay cho cả mưa tên lẫn tên bắn thẳng, chớp ở đầu cung), Caster (quả cầu năng lượng vẽ tay xoay, thiên thạch vẽ tay lao theo đường bay, nổ lửa + sóng đất khi rơi, dịch chuyển = cột sáng + cổng), boss cuối (hút hồn có hồn ma bay về, Cataclysm nổ lửa lớn + sóng đất + vòng cuồng nộ), đổi giai đoạn (hào quang lửa + vòng cuồng nộ).
- **8 chiêu Elite**: Shadow Dash (xoáy bóng + sóng chém), Ground Spikes (vòng phù chú cảnh báo, gai vẽ tay trồi lên, vết nứt), Shuriken Volley (phi tiêu vẽ tay xoay, chớp khi trúng), Blood Rage (vòng cuồng nộ + hào quang lửa đỏ suốt thời gian nổi giận), Parry Stance (khiên lục giác bao quanh, chớp khi phản đòn), Leap Slam (sóng đất + chớp), Soul Drain (hồn ma bay từ người chơi về), Blink Strike (cổng không gian ở chỗ đi và chỗ đến).
- Quả cầu phép của quái Caster và boss Caster dùng `p_orb` vẽ tay xoay tròn, vỡ ra có chớp; mũi tên cung thủ dùng `p_arrow`.

### 3.20 Độ khó, quái mới, mini-boss, chân dung đối thủ (bản 3.6)
- **3 độ khó Campaign** (`Core/Difficulty.cs`): Normal / Hard / Hell, mỗi mức có tiến độ 50 màn riêng (`PlayerProgress.clearedHard / clearedHell`). Hard mở khi thắng màn 50 Normal, Hell mở khi thắng màn 50 Hard. Hard / Hell lấy chỉ số màn 50 Normal làm gốc rồi tăng theo màn (Hard x1.15 -> x2.2, Hell x2.4 -> x4.0; DEF tăng theo căn bậc hai), AI đọc đòn giỏi hơn (+0.22 / +0.38), Elite chương 1 cũng có chiêu, thưởng EXP / Gold tính trên màn 50 x1.0-1.8 (Hard) / x2.0-3.2 (Hell). Sao màn chơi chỉ tính ở Normal. Survival / Boss Rush / Training luôn Normal.
- Chọn độ khó: 3 nút Normal / Hard / Hell góc phải bảng Select Level (khoá thì mờ + "(locked)"), dòng mô tả dưới tên chương; thẻ "Next Duel" ở Home ghi độ khó đang chọn.
- **5 loại đối thủ mới** (dùng bộ hoạt ảnh vũ khí của nhân vật chính, `FighterRig.weaponSheets`): Spearman (giáo, tầm xa, hay lao đâm), Odachi Ronin (đại đao, chậm nhưng đau, máu trâu), Bo Monk (côn, đỡ đòn giỏi), Chain Reaper (xích liềm, giữ khoảng cách), Brawler (tay không, áp sát dồn dập). Mỗi chương giới thiệu 1-2 loại (`DuelRoster.OpponentFor`).
- **5 mini-boss** ở màn giữa chương (5, 15, 25, 35, 45): Kaito the Iron Fist, Hayato the Spear Saint, Goro the Mountain Ronin, Master Shen, Akane the Chain Reaper. To hơn (x1.28), máu x1.45, mỗi người một chiêu riêng (Blood Rage, Shadow Dash, Ground Spikes, Parry Stance, Blink Strike).
- **Chân dung đối thủ dạng bóng** (`UI/EnemyPortraits.cs`): bóng đen bán thân, viền sáng mỏng + quầng mờ giống phong cách trong trận, không vẽ chi tiết. Màu viền: quái thường đỏ, Elite cam, mini-boss tím, boss theo màu riêng (Brute đỏ, Duelist tím, Marksman xanh lá, Caster hồng tím, Final vàng). Chân dung nhân vật chính (Character / Backpack, màn VS) là bóng toàn thân viền xanh, mỗi loại vũ khí một dáng: ChatGPT vẽ thẳng dạng bóng đen nét gọn (`Tools/FxArt/hero_sil/`), rồi `FxCut.Silhouette(src, dst, 4, 12, -2)` (chỉ làm mượt mép, không lấp lỗ để giữ vòng xích / khe tay).
- Bóng nhân vật được ép ngang còn 90% cho dáng thon (ảnh nguồn `hero_sil/*.png` giữ nguyên tỉ lệ gốc).
- Thanh phép trong trận: phép dùng được thì icon + khung sáng, quầng vàng nhấp nháy sau ô và ô nảy nhẹ lúc vừa hồi xong; đang hồi chiêu hoặc thiếu mana thì icon / khung tối hẳn. Khi nhân vật đứng phía sau cả dãy chỉ mờ xuống 78%.
- Forge: sửa lỗi rèn xong (thành công hay thất bại) thì nút Forge bị khoá, phải đóng bảng mở lại mới rèn tiếp được.
  - Ô màn chơi trong Select Level: bóng đối thủ bên phải ô, nhãn ELITE / MINI-BOSS / BOSS, màn khoá thì bóng xám.
  - Trong trận: huy hiệu tròn góc phải cạnh thanh máu đối thủ (đối xứng avatar người chơi).
  - **Màn VS** đầu trận (`UI/VersusIntro.cs`, 1.8 giây): bóng nhân vật trượt vào từ trái, đối thủ từ phải, chữ VS bật giữa, tên + nhãn (BOSS / MINI-BOSS / ELITE, độ khó, số màn).
- Ảnh: `Resources/Portraits/enemy_<loại>.png`, `mini_<chương>.png`, `boss_<id>.png`, `hero*.png`. Quy trình: ChatGPT vẽ bán thân nền xanh -> `FxCut.Chroma` -> `FxCut.Silhouette(src, dst, 3, 9)` (thân đen, viền trắng để game nhuộm; mép bị cắt cụt của ô không có viền). Bản vẽ màu gốc lưu ở `Tools/FxArt/portraits_painted/` (muốn dùng lại bản màu thì chép đè vào `Resources/Portraits` và đặt `Image.color` trắng).
- Bot thử nghiệm: `run.ps1 -vars @{SW_DIFF=1}` chơi Campaign ở Hard (2 = Hell); `-mode portraits -graphics` chụp Home, Select Level (Normal / Hard), màn VS và HUD.

### 3.21 Hiệu ứng riêng từng phép, rồng lửa, cờ chiến, Training gọn (bản 3.7)
- **Mỗi phép một hình vẽ tay riêng** (ChatGPT, `Resources/FxArt/fx_*.png`, ảnh gốc `Tools/FxArt/spell_src/`), không còn cả nhánh dùng chung một hào quang:
  - Hồi máu: Heal `fx_healcross` (thập tự xanh + lá), Regeneration `fx_vines` (dây leo xoắn, giữ mờ suốt thời gian hồi), Purify `fx_purify` (lốc nước), Mana Bloom `fx_lotus` (hoa sen), Sanctuary `fx_dome` (vòm thánh vàng), Soul Link `fx_hearts`, Phoenix `fx_wings` (cánh phượng lửa), Life Siphon `fx_drain` (dòng rút máu đỏ -> xanh giữa đối thủ và người chơi), Radiant Burst `fx_sunburst`; Phoenix Rebirth thêm mặt trời vàng.
  - Cường hoá: ATK Buff `fx_swordsigil`, Iron Skin `fx_ironshell` (giáp lục giác), Battle Cry `fx_roar` (sóng gầm về phía trước), Overdrive `fx_redbolt` (cột sét đỏ), Blood Pact `fx_bloodsigil`, Counter Stance `fx_crossblades`, Haste `fx_feathers` + gió, Mana Surge `fx_crystal`, Twin Shadow `fx_shadow`; Mirror Aegis dùng khiên Barrier.
  - Code: `PlayerController.PlaySpellEffect` + `BodyArt` (bùng 1 nhịp, tuỳ chọn giữ lớp mờ suốt buff).
- **Dragon Flame**: con rồng lửa phương Đông vẽ tay (`fx_dragon`) bay lượn ngang sân, thân phập phồng, lửa rơi dọc thân (trước là quả cầu thiên thạch).
- **War Banner**: cờ nobori đỏ huy hiệu tomoe vàng (`fx_banner`, tách nền bằng `FxCut.Solid`) rơi cắm xuống chỗ người chơi, nảy nhẹ rồi phấp phới (trước là các khối màu vẽ bằng code).
- **Icon phép sẵn sàng sáng hơn ảnh gốc**: shader UI riêng `Resources/Shaders/UIBright.shader` (nhân độ sáng 1.55), nền ô chuyển màu ấm; đang hồi / thiếu mana thì icon tối hẳn.
- **Bảng Training**: thành dải ngang 880x272 ở giữa phía trên (dưới HUD), hai bên sân để trống cho quái và nhân vật.

### 3.22 Đồng bộ hình ảnh (bản 3.8)
- Tiêu đề bảng dùng chung kiểu chữ cọ kem trên vệt mực đỏ (`Resources/UI/title_*.png`): thêm Select Level, Select Mode, Settings (ảnh đã có nhưng trước dùng chữ thường). Pause, Victory / Defeat (Campaign) và bảng Training dùng `title_paused / title_victory / title_defeat / title_training` (ảnh gốc `Tools/FxArt/title_src/`); Survival / Boss Rush giữ tiêu đề chữ vì có số (Wave N, Boss 2 / 5).
- Huy hiệu đối thủ góc phải dùng đúng khung avatar người chơi (`UI/frame_medal.png` = `Sprites/UI/AvatarFrame.png` khoét lòng, lật gương), cỡ 196 đối xứng avatar trái; lòng khung nền hoàng hôn cam pha màu đối thủ + bóng chân dung.
- Bảng phím trong Pause dùng khung lớn vẽ tay như bảng kết quả.
- Thanh máu trên đầu quái (Survival): viền vàng, nền tối, dải sáng, vệt máu vừa mất màu kem tụt chậm, cùng kiểu thanh máu HUD.
- **Sửa lỗi méo ảnh**: ảnh trong `Resources/Portraits, FxArt, UI, Icons, Backgrounds` từng được nhập với `nPOTScale = ToNearest`, Unity kéo mọi ảnh không vuông về lũy thừa 2 (ảnh nhân vật 415x627 thành 512x512) nên chân dung bị bè / dị dạng, hiệu ứng và tiêu đề lệch tỉ lệ. `Editor/SpriteImportPostprocessor` nay đặt `npotScale = None` (tắt mipmap) cho các thư mục này; 380 file .meta đã sửa sẵn, Unity sẽ tự nhập lại khi mở project.
- Bóng nhân vật vẽ lại dáng thon tự nhiên (không ép ngang ảnh nữa); `FxCut.CloseGreenGaps` tô kín các khe xanh mảnh (vệt sáng lưỡi kiếm, mắt) trước khi tách nền để thân không bị chẻ đôi, `FillSmallHoles` lấp lỗ nhỏ nhưng giữ vòng xích.

### 3.23 Cân bằng lại độ khó và kinh tế (bản 3.9)
Đo bằng bot chơi cả 50 màn, tự mua đồ / cộng điểm / học phép / rèn đồ bằng đúng số Gold kiếm được (`Tools/PlayTest/summarize.ps1` tóm tắt kết quả theo loại màn).
- **Trước**: bot "trung bình" và bot "người mới" đều thắng 50/50 màn, 0 trận thua; boss cuối bị hạ trong 32-48 giây, quái thường người chơi chỉ mất 5-25% máu mỗi hiệp.
- **Đối thủ đấu tay đôi** (`Config/GameConfig.asset`): máu quái x1.6 -> x3.0, công x1.1 -> x1.6; boss máu x0.26 -> x0.4, công x0.8 -> x0.9; boss cuối thêm máu x1.25 -> x1.4.
- **Hệ số riêng từng boss** (`DuelManager.BossHpTune / BossAtkTune`): Brute (boss nhập môn) x0.85, Duelist x0.95, Marksman máu x2 / công x1.35 (đánh xa, trước đây bị áp sát hạ quá nhanh), Caster x0.85, Final máu x1.3 / công x1.2.
- **Mini-boss** không còn mạnh hơn boss chính: máu x1.45 -> x0.9, công x1.08 -> x0.85 (đã cộng sẵn hệ số Elite + loại quái). Odachi Ronin công x1.25 -> x1.12 (Elite màn 49 từng mạnh hơn boss cuối).
- **Gold**: mỗi trận giảm ~25% (`goldPerKillBase` 8 -> 6, `goldPerKillPerLevel` 2 -> 1.5) để không mua / rèn đồ vượt quá sức quái.
- **Hard / Hell** hạ dải hệ số tương ứng (Hard x0.85 -> x1.6, Hell x1.7 -> x2.8) vì gốc màn 50 Normal đã mạnh hơn.

### 3.24 Tuỳ chọn đồ họa cho máy yếu (bản 3.10)
Settings có 2 tab **General / Graphics**. Tab Graphics (lưu bằng PlayerPrefs, áp ngay khi đổi - `GameSettings.ApplyGraphics`):
- **Quality preset** Low / Medium / High: đổi mức chất lượng Unity (Low / Medium / Ultra) và đặt sẵn Effects + Background motion. Lần đầu mở game tự đoán theo RAM / bộ nhớ card đồ họa.
- **Resolution** Native / 1600x900 / 1280x720, **Display** Fullscreen / Windowed (chỉ có tác dụng ở bản build, không đổi cửa sổ Editor).
- **Frame limit** 30 / 60 / 120 / không giới hạn, **VSync** bật / tắt.
- **Effects** Full / Reduced / Minimal: số hạt lửa, tia, bụi, cánh hoa còn 100% / 55% / 25% (`GameSettings.Scale`); Minimal bỏ thêm lớp hào quang kéo dài sau phép và bóng mờ khi lướt.
- **Background motion**: tắt thì nền Home / bảng và sân đấu đứng yên, không sinh lá, tàn lửa, mưa, sương (nhẹ máy nhất).
- **Screen shake**, **Screen flash** (chớp trắng khi K.O.): bật / tắt.
### 3.25 Đồng bộ giao diện + hiệu ứng, đợt 2 (bản 3.11)
- **Ô vàng dùng chung** `UIKit.GoldBadge`: đồng xu vẽ tay (`UI/ico_coin`) + số có dấu phẩy (12,345 / 999,999,999), tự co chữ khi số dài. Thay ô vuông chữ "$" ở Home và chữ trơn "Gold: ..." ở Shop, Gems, Character.
- **Chữ tự co đúng nghĩa** `UIKit.Fit`: Best Fit của uGUI chỉ chạy khi chữ được xuống dòng + cắt dọc; các nhãn trước đây bật Best Fit nhưng vẫn để tràn nên tên dài lòi ra ngoài (Next Duel "Goro the Mountain Ror..." bị nút Fight che, tên đối thủ trên HUD, tên mini-boss trong ô màn, tên món đồ trong Backpack).
- **Thẻ chế độ chơi**: mô tả viết gọn, căn giữa, tự co; dòng kỷ lục (Best wave / Best) tô vàng.
- **Spell Tree**: tên phép / cấp yêu cầu nằm trên dải tối ở đáy ô, chữ đậm sáng theo màu nhánh (trước đây chữ nhỏ màu tối đè lên khung, gần như không đọc được).
- **Settings**: chữ Music / Sound / Redeem Code và số % không còn dính viền khung.
- **Training**: bỏ ô "Training" trên đỉnh màn hình (bảng Training đã có tiêu đề riêng).
- **Banner combo**: băng rôn mờ dần hai đầu (`UIStyle.Ribbon`) thay hộp chữ nhật cạnh cứng.
- **Số sát thương** có viền tối 4 hướng (Effects Minimal: 1 bóng đổ) để không chìm trên nền lửa / sét.
- **Shadow Rain**: cổng mưa bóng hạ thấp (trước nằm sát mép trên, bị thanh máu che). **Life Siphon**: vòng sóng xanh nhỏ và mờ hơn (vòng trơn 8 đơn vị trước lấn át cả cảnh). Phép tối thượng ở rank 3: chữ "Mastery!" nằm trên tên phép thay vì đè lên.
- Công cụ chụp thử (`Tools/PlayTest/SmokeDriver.Shot`) chụp đủ khung 16:9 và giữ UI nằm trên nhân vật như trong game thật (trước đây nhân vật / bóng nhân vật ở Home vẽ đè lên bảng, ảnh có viền đen trên dưới).
- Gợi ý chiêu Elite ("Elite skill · ...") hiện sau màn giới thiệu VS, không còn nằm sáng trên màn VS đã làm tối.
- **Thẻ Boss Rush** vẽ lại bằng ChatGPT cùng kiểu 3 thẻ còn lại (tranh vẽ, nhân vật là bóng đen không viền, tông cam hổ phách): người chơi đứng trước 3 boss khổng lồ trên bậc thành đổ nát. Ảnh gốc và ảnh cũ (bóng boss cắt dán viền cam) lưu ở `Tools/FxArt/mode_src/`.

### 3.26 Công thức mới, bỏ bảng số GDD cũ (bản 3.12)
Chi tiết và bảng số đầy đủ: `CONG_THUC.md`.
- **Giáp tính theo tỉ lệ** `ATK² / (ATK + 2·DEF)` (`CombatMath`), thay cho `ATK − DEF`. Giáp có lợi giảm dần khi chồng, không bao giờ chặn về 1 sát thương. Phép xuyên 50% giáp theo cùng công thức.
- **Chỉ số quái theo đường cong bậc 2** (`Balance.MeleeHP/ATK/DEF`), thay bảng 50 dòng. Hệ số 1v1 tăng đều từng màn (máu +1.8%, công +1% mỗi màn) thay vì nhảy bậc mỗi chương.
- **Boss = đối thủ chuẩn cùng màn × hệ số riêng** (`Balance.BossHp / BossAtk`). Boss 2-5 có **cuồng nộ** khi sang giai đoạn mới (công x1.15, boss cuối x1.22 ở giai đoạn 3). Brute (boss đầu) không cuồng nộ.
- **Thưởng trận tăng mượt theo màn**: `Gold = (6 + 1.5(n−1)) × (6 + 0.35(n−1)) × hệ số loại` (`Balance.DuelReward`). Loại đối thủ: thường x1, Elite x1.8, mini-boss x2.5, boss x4. Tổng Gold 50 màn giữ ~59,000. Hard/Hell hệ số thưởng 1.5-2.6 / 3.0-4.8.
- **Mini-boss** máu x0.9 → x0.8, Elite 1v1 máu x0.62 → x0.58 và công x0.88 → x0.84, để mini-boss và Elite luôn yếu hơn boss chương.
- **Kiểm thử bằng bot** chơi cả 50 màn: quái thường gần như không thua. Boss phải thử 1-3 lần (bot trung bình), riêng Caster và boss cuối khó nhất.
- **Đợt test lớn (bản 3.12b)**: khoảng 20 lượt bot chơi đủ 50 màn. Các biến thể: bot người mới / trung bình / giỏi; kiếm, dao găm, găng, thương, odachi, liềm xích; Normal / Hard / Hell. Script hàng đợi: `Tools/PlayTest/queue.ps1`; tổng hợp: `aggregate.ps1`; kết quả từng lượt: `Tools/PlayTest/results`. Chốt lại các điểm sau:
  - **Boss**: Brute máu x0.92 / công x0.80 (boss nhập môn, không cuồng nộ). Duelist x1.0 / x0.85. Marksman x2.5 / x1.6 (trước đây ai cũng hạ ngay lần đầu). Caster x0.56 / x0.64, không cuồng nộ (giai đoạn 2 đã thêm chiêu). Boss cuối x1.1 / x0.9.
  - **Hard / Hell** (người chơi đã kẹt cấp 60): Hard x0.95 → x1.5, Hell x1.4 → x1.7, công theo f^0.7. Bản trước (x1.7 → x2.8) chặn bot ngay màn 20 Hell.
  - **Mini-boss** máu x0.75, công x0.82; Iron Guard Elite máu x0.7.
  - **Dao găm**: sát thương mỗi nhát 56% → 60%.
  - **Sửa bot test**: bot dùng vũ khí khác kiếm cầm kiếm tạm trước khi mua được vũ khí đúng loại, không còn đánh tay không.
- **Bản 3.12c: độ khó tăng dần về cuối.** Thêm dốc cuối game ở Normal (`Balance.LateHp/LateAtk`): từ màn 20, đối thủ trâu và mạnh thêm theo t², tới màn 50 máu +18%, công +8%. Kết quả: quái cuối game làm mất 50-70% máu mỗi hiệp (trước 35-55%).
  - Chỉnh boss lần cuối: Duelist máu x0.95 / công x0.82; Caster x0.51 / x0.61 (đã gồm dốc, giữ ~6.7k máu vì chỉ +10% là chặn hẳn cả bot giỏi); boss cuối x1.0 / x0.85 (~22.5k máu, 282 công). Elite 1v1 công x0.80.
- **Rà hình ảnh trong trận (bản 3.12d)**: chụp toàn bộ 36 phép, 10 phép tối thượng và hoạt ảnh đòn của 7 vũ khí rồi sửa các chỗ sau:
  - **Số sát thương** bật ra liên tiếp tự xếp tầng lệch trái / phải (chuỗi sét 4 tia trước đây chồng thành một cục số).
  - **Găng**: chớp trúng đòn nhỏ gọn + 2 vệt lực thay cho quả cầu trắng to và vòng tròn đứng trên người đối thủ.
  - **Đòn quật** (`EnemyController.BeThrown`): hướng ngã tính trước khi dời vị trí (bản cũ có lúc đẩy đối thủ ngược vào người chơi). Đáp cách 1.7 thay vì 1.2; sát mép sân thì quật xuống phía trước.
  - **Gravity Well** hút đối thủ dừng cách người chơi 1.8 (1.0 cũ: hai hình bóng chồng nhau).
  - **War Banner** cắm sau lưng, lá cờ bay về phía sau và nằm sau nhân vật (trước che kín người chơi).
- **Bớt rối mắt khi buff đang chạy (bản 3.12e)**: lúc niệm phép vẫn bùng đầy đủ, nhưng trong thời gian hiệu lực:
  - Chỉ giữ MỘT lớp hình vẽ mờ của buff mới nhất (`PlayerController.KeepLinger`), độ đậm ~55%.
  - Quầng sáng `BuffAura` nhạt hơn, hạt bay 0.38 s/hạt (trước 0.14).
  - Vệt bóng Twin Shadow thưa và nhạt hơn.
  - Thanh trạng thái trên HUD vẫn cho biết buff nào đang chạy. Muốn tắt hẳn lớp kéo dài: Settings > Graphics > Effects = Minimal.
- **Hiệu ứng chuyển động mượt, có độ cong (bản 3.12f)**: `PaintFx` vẽ bằng lưới 17 hàng đỉnh + shader `Resources/Shaders/FxBend` (thiếu shader thì quay về SpriteRenderer):
  - Hiệu ứng bám nhân vật đuổi theo có quán tính (trễ ~0.07 s, không tụt quá 0.55).
  - Phần xa chân cong ngược hướng chạy (tối đa 32% chiều cao) và giãn dọc khi bật nhảy / rơi, theo lò xo mềm nên không giật.
  - Lượn sóng nhẹ liên tục (3% chiều cao).
  - Ảnh đang bay (`Move`) cong đuôi theo hướng bay.
  - Tuỳ chỉnh từng hiệu ứng bằng `.Sway(x)`.
- **Khiên thành lớp màng bám người (bản 3.12g)**: `FighterRig.Film` vẽ 16 bản sao khung hình nhân vật thành 2 vòng viền mịn và một lớp phủ trong suốt có gợn sáng, cùng tư thế với nhân vật.
  - Dùng cho Barrier (xanh), Iron Skin (thép), Sanctuary (vàng), Counter Stance (vàng nhạt), Phoenix (cam lửa), Mirror Aegis (bạc), khiên ngọc, khiên bộ Eclipse và khiên đỡ đòn của Elite.
  - Bong bóng / vòm / vỏ giáp to chỉ bùng lúc niệm phép.
  - **Thu nhỏ hiệu ứng quá to**:
    - Phoenix: cánh 2.1 → 1.5, cột sáng 6 → 4.2, bỏ cánh kéo dài suốt buff.
    - Overdrive: nhỏ lại một nấc.
    - Battle Cry: sóng gầm nhỏ lại.
    - Asura Form: lửa quanh người 20 → ~7 ngọn/giây, nhạt hơn.
    - Phoenix Rebirth: cánh hoa lửa thưa hẳn, mặt trời phía sau 4.4 → 3.2.
- **Gỡ phép trùng lặp + bớt phô trương hiệu ứng (bản 3.13)**:
  - **Gỡ 8 phép** có vai trò / hình ảnh trùng phép khác; nhánh cây phép giờ dài ngắn khác nhau:
    - Shadow Rain (trùng Thousand Cuts / Phantom Blades), Thunder Snare (= Stun Bolt + Chain Lightning), Overdrive (= Blood Pact / Asura Form), Sanctuary (= Barrier + Purify), Mana Bloom (= Mana Surge), Radiant Burst (= Life Siphon / Sacred Rain), Time Rift (= Frost Zone), Phoenix Blessing (cùng đôi cánh với Phoenix Rebirth).
    - Còn 38 phép: 28 thường + 10 tối thượng. Nối lại cây: Tempest ← Chain Lightning, War Banner ← Battle Cry, Soul Link ← Purify (hàng 3), Life Siphon ← Regeneration, Sacred Rain ← Life Siphon, Black Hole ← Gravity Well.
    - Id phép giữ nguyên trong enum (`SpellDef.removed`), nên save cũ không lệch. Save đã học / còn cuộn phép bị gỡ được hoàn Gold = giá cuộn × số rank (hoặc số cuộn) và tự gỡ khỏi ô phép (`PlayerProgress.MigrateRemovedSpells`).
    - Cây phép, Shop, sổ phép, ghi chú combo, boss pool và bot đều dùng `Spells.Active`. Boss 1 cho Shadow Step thay Mana Bloom.
  - **Hiệu ứng không còn che nhân vật**: hình bùng lúc niệm buff / hồi máu (hào quang lửa, thập tự, dây leo, cánh phượng, sóng gầm, lông vũ...) vẽ **sau lưng** nhân vật (lớp 9, trước là 33-36). Nhân vật luôn đọc rõ, hiệu ứng thành viền sáng quanh hình.
  - **Thu nhỏ phép vùng** và đặt sau nhân vật: Flame Nova (quả cầu lửa 4.2 → 3.0), Repel Pulse (vòng 9 → 5, băng 2.4 → 1.7), Binding Chains (vòng 14 → 4), Gravity Well (xoáy 5.5 → 3.8), Frost Zone (băng 3.4 → 2.5), Meteor Fall (thiên thạch 3.4 → 2.6, vụ nổ 5.2 → 3.8, rung màn hình nhẹ hơn), Spear of Light (cột sáng hẹp hơn).
  - **Phép tối thượng**: vòng sáng lúc niệm 4.5 → 2.8 và nằm sau nhân vật, vệt ngang 26 → 12 đơn vị, mờ hơn. Sacred Rain (cột sáng mỗi giây hẹp + mờ hơn), Black Hole (xoáy 3.4 → 2.6, vụ sụp 7 → 4.5), Absolute Zero (khối băng nhỏ hơn), War Banner (vòng phạm vi mờ hơn, lửa lúc cắm cờ nhỏ hơn), Phoenix Rebirth (mặt trời 3.2 → 2.4, cột sáng 4.2 → 3.4).
  - **Chữ trên màn hình**: "Mastery!" chỉ hiện lần đầu dùng mỗi phép trong trận. Phép tối thượng đã Mastery thì tên phép màu vàng, không thêm dòng chữ thứ hai đè lên tên.
  - Ít hạt bắn ra hơn khi niệm (10-14 → 8-10 hạt).
- **Nhánh hệ Nước (bản 3.14)**: 4 phép mới ở cột 10 của cây phép (mở từ Heal; nhánh không có hàng 3). Hình hiệu ứng và icon vẽ bằng ChatGPT (ảnh gốc: `Tools/FxArt/water_raw`).
  - **Aqua Lance** (T1, 450 Gold, cấp 4): giáo nước bay thẳng, trúng đối thủ đầu tiên: 1.5x ATK, chậm 20% trong 3s. Mastery: nước vỡ tung thêm 0.6x ATK.
  - **Mist Veil** (T2, 1,600 Gold, cấp 12): ẩn trong sương 5s, mỗi đòn đánh vào có 35% bị né trọn (hiện chữ "Evade", để lại bóng mờ), mỗi lần né hồi 6 Mana. Mastery: 8s, né 45%. Đây là cơ chế né mới (`PlayerController.AddMist`), không trùng phép nào.
  - **Flood** (T4, 14,000 Gold, cấp 33): nước dâng ngập sân 6s. Đối thủ dưới đất mất 0.3x ATK mỗi giây, chậm 30% (boss 15%); bạn rút 4 Mana mỗi giây từ nước (đối thủ không có Mana nên "rút mana" là bạn hút Mana về). Mastery: nước rút thì phun trào 1.2x ATK + choáng 1s (boss 0.5s). Nước gồm 2 lớp: lớp sau đậm sau nhân vật, lớp trước mỏng chỉ ngập tới ống chân.
  - **Tsunami** (T5 tối thượng, 16,500 Gold, cấp 45): sóng thần dâng sau lưng rồi quét ngang sân, 2.4x ATK. Đối thủ thường bị cuốn theo sóng dạt vào mép sân rồi quật ngã; boss bị đẩy lùi 2 và choáng 0.8s. Mastery: sóng thứ hai nhỏ hơn (1.0x ATK). Khác Dragon Flame ở chỗ cuốn đối thủ dạt vào tường. Sóng vẽ sau nhân vật.
  - **Nguyên tố Nước** (dấu "ướt sũng" trên đầu đối thủ): Aqua Lance, Flood, Tsunami. 2 combo mới: **Electrocute** (Nước + Sét, thứ tự nào cũng được): phép Sét +50% và choáng 0.8s (boss 0.4s). **Flash Freeze** (dấu Nước rồi phép Băng): đóng băng 1.5s (boss 0.6s), phép Băng +30%.
  - Sổ ghi chú combo xếp 7 nguyên tố, 15 combo (8 dòng mỗi cột). Cây phép tự co khoảng cách cột cho vừa 11 cột; gốc Heal dời sang cột 5.
  - Boss 1 có thể cho cuộn Mist Veil; boss 4-5 có thể cho Flood / Tsunami.
  - Ảnh chụp bộ test: cờ War Banner từng lọt vào ảnh Phoenix Rebirth vì cờ sống 10s; bộ chụp giờ dọn hiệu ứng còn sót giữa các phép tối thượng. Trong game Phoenix Rebirth không tạo cờ.
- **Làm lại đồ họa bằng ChatGPT (bản 3.15)** - toàn bộ ảnh mới vẽ trong cùng một cuộc trò chuyện ChatGPT để giữ một phong cách; ảnh cũ giữ lại để so sánh / quay về.
  - **Hiệu ứng phép**: 6 hình cơ bản trước đây vẽ bằng code nay là ảnh vẽ tay trắng đơn sắc (nhuộm màu trong game): chấm sáng `p_glow`, vòng sóng `p_ring`, vệt sáng `p_streak`, cánh hoa `p_petal`, tia sét `p_bolt`, sao lấp lánh `p_sparkle` (`Vfx.Painted`, thiếu ảnh thì quay về hình code). Mọi phép dùng các hình này tự đổi sang ảnh vẽ tay; tia sét `WeaponFx.Bolt` kéo ảnh `p_bolt` từ điểm đầu tới điểm cuối.
  - **Icon phép**: vẽ thật 10 icon phép tối thượng (vòng vàng), 7 icon nguyên tố, 15 icon combo (+ huy hiệu Mastery `badge_mastery`) thay cho bản đổi màu từ icon khác. Script tạo icon đổi màu cũ (`Tools/Icons/make_combo_icons.ps1`, phần `spell_*` của `make_icons.ps1`) đã chặn để không ghi đè.
  - **Giao diện**: 45 huy hiệu tròn (sơn mài đen, viền vàng hoa anh đào), khung / nút / ô đồ 5 màu độ hiếm, thanh tab, bảng chi tiết, khung bảng lớn, nút lọc, đường kẻ, vệt mực banner, khung tròn chân dung, 13 tiêu đề chữ cọ + logo. Mỗi mảnh giữ đúng kích thước cũ; khung co giãn được dựng lại theo đúng viền 9-slice trong code (`FxCut.Key` chế độ `slice`). Thanh máu boss mới có đầu rồng hai bên (rãnh khoét trong suốt, vị trí phần máu sửa trong `GameplayController`). Giữ nguyên `bp_statbar` (5 ô tròn sẽ bị méo nếu ép khổ). Ảnh cũ: `Tools/FxArt/ui_before_v315`.
  - **Ảnh nền**: vẽ mới 5 sân đấu (rừng trúc, làng núi, pháo đài sắt, đền tím, nhật thực máu - cùng một mặt sàn đá ướt ở 30% dưới), màn hình chính, nền bảng menu, sân khấu nhân vật, 3 thẻ chế độ (Campaign / Survival / Training; Boss Rush giữ bản vẽ trước). `chapter_N_play` nướng lại bằng `Tools/Backgrounds/bake_play.ps1`, 6 nền tab tạo lại bằng `make_tabs.ps1`. Ảnh cũ: `Tools/Backgrounds/before_v315`.
  - **Chân dung**: 28 chân dung (5 boss, 5 mini-boss, 10 kẻ địch, 8 tư thế nhân vật theo vũ khí) nhờ ChatGPT vẽ thẳng thành bóng đen nét sắc rồi thêm viền sáng (`FxCut.Silhouette`) - hết viền nhiễu / đốm trắng của bản chuyển từ tranh màu. Ảnh cũ: `Tools/FxArt/portraits_before_v315`.
  - **Hoạt ảnh nhân vật trong trận: giữ bộ gốc.** Bản thử vòng chạy 8 khung do ChatGPT vẽ có các khung gần như giống nhau và lặp lại, chân không luân phiên nên không dùng được (so sánh: `Tools/Charts/hoat_anh_thu.png`).
  - Công cụ mới trong `Tools/FxArt`: `icons_from_shots.ps1`, `iconfix.ps1` (khử ám tím nền hồng, bỏ mẩu ô bên cạnh), `ui_from_shots.ps1`, `mono.ps1`, `stitch.ps1`, `split_rows.ps1`, `portraits_from_shots.ps1`; `Tools/Backgrounds/bg_from_tiles.ps1`, `make_tabs.ps1`.
- **Sân đấu kiểu sương mờ (bản 3.16)** - vẽ lại 5 sân đấu theo hướng "nền nhạt để bóng đen nổi": ít bão hoà, tông sáng - trung bình, sương phủ 3-4 lớp xa gần, ít chi tiết, không đèn / hạt sáng, mặt sàn phẳng sáng hơn bóng đen ở ~28% dưới. Vẫn giữ 5 bối cảnh: rừng trúc + miếu (xanh ngọc nhạt), làng núi ruộng bậc thang (be / xám), sân pháo đài đá cổng sắt (xám thép), đền thần trên núi (tím oải hương), phế tích dưới nhật thực (hồng đất / hổ phách). Tranh tự vẽ mới, không mô phỏng game nào.
  - Bản đầu trông mờ đục như phủ bụi (sương trong tranh + bake nhoè / phủ sương thêm + tối xám dải trên và 4 góc). Đã sửa: `bake_play.ps1` bỏ nhoè và sương, thêm khử sương (`BgBake`: `dehaze` kéo điểm đen / trắng, `clarity` tăng tương phản cục bộ, `sharpen` làm nét nhẹ), tối dải trên / dưới và 4 góc nhẹ hơn; chương 3-4 khử ít hơn để nền không quá tối sau bóng đen. Nền tab chạy lại `make_tabs.ps1`.
  - `bg_from_tiles.ps1` bỏ 3 px mép mỗi ô chụp - trước đây chỗ ghép 4 ô có đường kẻ tối mảnh (dễ thấy trên nền sáng).
  - Xem thử: `Tools/Charts/nen_san_dau_suong.jpg` (ảnh nền), `Tools/Charts/nen_suong_trong_tran.jpg` (5 trận boss chụp trong game).
- **Màn Home mới: bình minh trên biển mây (bản 3.17)** - thay nền đêm trăng tối, rối, ánh xanh neon (lệch hẳn phong cách các sân đấu mới) bằng tranh bình minh: mặt trời vàng nhạt sau dãy núi có ngôi chùa nhỏ, biển mây, kiếm sĩ bóng đen tuyền (đúng kiểu nhân vật trong trận) đứng trên mỏm đá nhìn về phía mặt trời, cành thông nở hoa hồng góc trên phải. Tông đào / vàng / hồng nhạt / xám xanh. Nửa trái là trời và mây trống để cột nút dễ đọc; thẻ Next Duel nằm trên mỏm đá, không che nhân vật.
  - `SceneAmbience` (Home): lá phong đỏ + tàn lửa đổi thành cánh hoa hồng nhạt + bụi sáng vàng, sương tông ấm.
  - `HomeScreen`: dải tối bên trái giảm từ đen 55% xuống tím ấm 30% (nền sáng không còn vệt xám bẩn).
  - Nền cũ giữ ở `Tools/Backgrounds/home_bg_v315_night.jpg` (chép đè vào `Assets/Resources/Backgrounds/home_bg.jpg` để quay lại). Xem thử: `Tools/Charts/home_moi.jpg`.
  - **4 thẻ chế độ vẽ lại cùng phong cách** (một tấm 2x2 để đồng bộ; nhân vật bóng đen tuyền, tông sáng dịu, mỗi thẻ giữ màu riêng khớp dải tên): Campaign - kiếm sĩ đi trên đường núi về phía thành trên đỉnh lúc bình minh, hoa anh đào (hồng đào); Survival - kiếm sĩ thủ thế giữa vòng vây quân địch trong sương, cổng torii phía sau (tím oải hương); Training - chém hình nộm rơm trong sân võ đường buổi sáng (xanh nhạt); Boss Rush - kiếm sĩ nhỏ dưới bậc đá đổ nát trước 3 bóng boss khổng lồ trong sương vàng (hổ phách). Ảnh chụp gốc `Tools/FxArt/mode_src/mode_*_v317_shot.jpg`, thẻ cũ `mode_*_v315.png`. Xem thử: `Tools/Charts/the_che_do_moi.jpg`.
- **Thêm âm thanh chiến đấu (bản 3.18)** - 13 tiếng mới tổng hợp bằng code (`Assets/Editor/Audio/AudioGen.cs`, hàm `MakeSfx2`, hạt ngẫu nhiên riêng nên 53 file cũ không đổi một byte). Nghe thử: `Tools/Audio/nghe_thu_v318.wav`.
  - **Chém**: 3 biến thể tiếng lưỡi kiếm (`swing_blade`, `swing_blade2`, `swing_blade3` - thêm vệt "xoẹt" kim loại), chọn ngẫu nhiên, không lặp liền 2 lần (kiếm, giáo và vũ khí lưỡi khác).
  - **Chém trúng**: 3 biến thể `hit` / `hit2` / `hit3`; **chí mạng** thêm `hit_crit` (xé sắc + chớp thép + nổ trầm) đè lên tiếng trúng.
  - **Đối thủ / boss vung đòn**: `swing_enemy` (vù trầm, dày hơn tiếng của mình để phân biệt; boss / đòn nặng trầm và to hơn) - trước đây chỉ có tiếng khi đòn trượt.
  - **Bị đánh trúng**: thêm tiếng va `hit_taken` đi kèm tiếng "hự"; bị hạ gục thêm tiếng va mạnh.
  - **Hết mana** khi bấm phép: `mana_empty` (xì hơi rỗng) cùng lúc ô phép rung.
  - **Phép tối thượng**: mọi phép có thêm `ult_cast` (dâng năng lượng, nổ trầm, ngân) lúc hiện tên phép.
  - **Hệ Nước** có tiếng riêng thay cho tiếng gió / đất mượn tạm: `water_cast` (niệm), `water_splash` (giáo nước vỡ, sóng trúng / quật đối thủ vào mép sân, nước phun trào), `water_wave` (sóng thần ào dâng rồi đổ ập), `water_flow` (róc rách nối liền suốt 6s ngập sân, nhỏ dần khi nước rút).
  - `Sfx` tăng từ 10 lên 16 kênh phát cùng lúc để các lớp tiếng không cắt nhau.
- **Sửa lỗi hình ảnh + bộ giao diện mới không theo chủ đề Nhật (bản 3.19)**
  - **Mất icon phép trong trận**: khung ô phép `hud_slot` vẽ lại ở 3.15 có lòng đặc và nằm ĐÈ lên icon -> 4 ô trông trống trơn (nhất là lúc đủ mana). Khung giờ vẽ trước icon (`GameplayController.BuildSpellIcons`), ảnh khung mới có lòng trong suốt. Shader `UIBright` (icon phép sẵn sàng) chỉ cắt theo `_ClipRect` khi nằm trong RectMask2D (`UNITY_UI_CLIP_RECT`), như UI/Default.
  - **Đòn của quái nằm cao so với nhân vật**: `height` (2.0) là khung va chạm, đầu nhìn thấy chỉ ở ~0.75 x height. Vệt chém của quái hạ xuống (giữa = ngang ngực/bụng, cao = ngang vai/đầu, thấp = sát mắt cá, ảnh nhỏ hơn), dấu "!" cảnh báo và dấu nguyên tố đặt ngay trên đỉnh đầu thật (`BodyBounds.HeadY`), đối thủ ngã thì dấu hạ xuống theo (trước đây dấu Nước lơ lửng giữa trời).
  - **Flood (Nước)**: lớp nước thấp hơn, trong hơn, ngả xanh ngọc dịu thay cho dải cyan chói phẳng chạy suốt đáy màn hình; thêm gợn nước dẹt lan dưới chân người đang đứng trong nước.
  - **Chân dung theo vũ khí**: Character / Backpack nạp lại tư thế mỗi lần bảng làm mới (đổi vũ khí là đổi ngay; trước đây chỉ nạp 1 lần lúc dựng bảng). `hero_gloves`: nắm tay sau có vài khe trong suốt nên viền sáng chạy dọc khe, trông như chỉ một tay phát sáng -> vá khe rồi dựng lại bóng (`Tools/FxArt/fillholes.ps1`, ảnh cũ `portraits_before_v319`).
  - **Dải chỉ số dưới chân dung**: bỏ thanh có sẵn 5 vòng tròn (icon tròn bị lệch tâm, 2 vòng viền đè nhau, chữ đè vòng) -> khung phẳng, icon 62 px, chữ trên băng tối riêng (`HomePanel.BuildStatStrip`).
  - **Ô khảm ngọc** (Gems) nhỏ lại (94x92 trong hàng 120) và lùi vào trong, viền mảnh hơn -> không còn đè lên khung ngoài.
  - **Bộ khung UI mới** (ChatGPT, `Tools/FxArt/ui_kit_v319.ps1`): nền đá đen xám, viền thép xước + chỉ đồng, góc hình thoi nhỏ - bỏ hoa anh đào, dây tua, cổng torii. Gồm bảng chi tiết / khung bảng trái phải / ô trang bị / ô đồ 5 màu độ hiếm / khung lớn / ô phép trong trận / nút vàng, đỏ / tab bật, tắt / nút lọc / khung nút + nền nút. Icon chỉ số vẽ lại (HP tim hồng ngọc, ATK kiếm, DEF khiên, Mana giọt sapphire, Gain xoáy xanh ngọc có mũi tên - trước đây Mana và Gain cùng màu xanh) + ổ khoá. Ảnh cũ: `Tools/FxArt/ui_before_v319`, ảnh chụp gốc `Tools/FxArt/raw_v319`.
  - **Nền menu mới** (`Tools/Backgrounds/menu_bg_v319.ps1`): Backpack = kho vũ khí nắng xiên, Gems = hang pha lê tím, Shop = trại thương nhân lúc hoàng hôn, Spell Tree = đài thiên văn với cây rune xanh, Character = sân tập trên vách núi lúc rạng đông, Select Level = thung lũng núi sương sớm; sân khấu nhân vật = bệ đá tròn trên vách núi trên biển mây. Hạt bay (`SceneAmbience`) đổi theo cảnh: bụi nắng, lấp lánh tím, đốm sáng xanh... thay cho lá đỏ. Ảnh cũ: `Tools/Backgrounds/before_v319`.
  - **HUD trong trận**: thanh HP / Mana / máu boss viền thép + chỉ đồng (trước viền vàng); thanh boss bỏ khung đầu rồng, dùng cùng kiểu thanh xiên với 2 đinh hình thoi ở hai đầu. Vòng chân dung `frame_medal` vẽ lại (vòng thép rỗng, 4 đinh đồng; lòng đo lại: tâm 0.5/0.5, đường kính 0.74 - `EnemyPortraits.HoleX/HoleY/HoleD`), nút Pause mới. Avatar người chơi (trận + Home) dựng bằng `EnemyPortraits.HeroMedallion` - cùng vòng với đối thủ, bóng nhân vật lấy từ tư thế theo vũ khí đang cầm, đổi theo khi đổi vũ khí - thay ảnh `AvatarFrame` cũ (samurai nón lá, mặt trời đỏ, hoa anh đào; file vẫn giữ trong `Assets/Sprites/UI`).
    - Bản cắt nửa trên tư thế trông thô (đầu lệch, dải băng bị cắt) -> ChatGPT vẽ riêng tượng bán thân bóng đen (`Portraits/hero_bust`: nghiêng phải, băng đô bay, chuôi kiếm sau vai, viền sáng qua `FxCut.Silhouette`), đặt bằng `EnemyPortraits.FitHero`. Lòng mọi huy hiệu (cả đối thủ) là trời bình minh vẽ tay `UI/medal_sky` (cắt từ ảnh sân khấu nhân vật; đối thủ ám nhẹ màu riêng) thay cho đĩa màu cam phẳng.
  - **3 bộ đồ mới** (mỗi bộ 5 món: vũ khí + mũ / áo / quần / giày; giáp = 95% chỉ số bộ cùng bậc, giá x1.25; icon ChatGPT `Tools/FxArt/set_icons_v319.ps1`). Bộ không còn buộc theo bậc: `ItemData.setIndex` (5..7), `ItemCatalog.SetTierOf`.
    - **Zephyr - Né** (bậc 3, Epic, dao găm Zephyr Fang). 2: 8% né mọi đòn, +6% tốc chạy. 3: mỗi lần né (ngồi né đòn cao, né của bộ, né trong Mist Veil) +6 Mana và đòn kế trong 2s +30%. 4: né 15%, sau khi né +25% tốc đánh 2s. 5: né 20%, mỗi lần né phóng chém gió trả đòn 80% ATK.
    - **Thornguard - Phản đòn** (bậc 4, Legendary, găng Thornguard Knuckles). 2: +10% DEF, phản 15% sát thương nhận. 3: đỡ được đòn thì đánh trả 50% ATK. 4: đỡ hoàn hảo hồi 5% máu. 5: sau khi đỡ, đòn kế trong 2s +40%.
    - **Wraith - Chí mạng** (bậc 5, Mythic, kiếm Wraith Katana). 2: +8% chí mạng. 3: chí mạng x2.5 (thay x2). 4: chí mạng hồi 4 Mana + 2% máu. 5: +10% chí mạng, đòn thứ 5 liên tiếp chắc chắn chí mạng.
  - **Settings: bỏ New Game, thêm Log in / Log out** - tài khoản lưu trên máy (`Core/Accounts.cs`, `UI/LoginDialog.cs`): tên 3-16 ký tự, mật khẩu >= 4 (lưu băm SHA-256 + muối trong `accounts.json`), mỗi tài khoản một file save `shadow_warrior_save_<tên>.json`; chưa đăng nhập = Khách (file save cũ). Tạo tài khoản khi đang là Khách thì tiến trình hiện tại chuyển sang tài khoản mới; lần mở game sau tự vào lại tài khoản cũ. Không phải tài khoản online (chưa có máy chủ).
  - **Mỗi phép một tiếng riêng**: 42 tiếng niệm mới `Audio/sp_<tên phép>.wav` tổng hợp bằng code (`AudioGen.MakeSfx3`, hạt ngẫu nhiên riêng -> 69 file cũ không đổi byte nào). `Sfx.Spell` ưu tiên tiếng riêng, thiếu file mới dùng tiếng theo hệ như cũ (trước đây 42 phép chỉ có ~12 tiếng: `spell_dark` cho 7 phép, `heal` cho 4...). Phép tối thượng vẫn có thêm `ult_cast`. Nghe thử cả 42 tiếng theo thứ tự Tấn công / Cường hoá / Hồi máu / Khống chế: `Tools/Audio/nghe_thu_phep_v319.wav`.
  - **Mỗi phép một hình riêng**: 20 hình hiệu ứng mới (ChatGPT, `Tools/FxArt/spell_fx_v319.ps1`) cho các phép trước đây dùng chung ảnh: Slash Wave (lưỡi gió lưỡi liềm), Quake (đá trồi), Stun Bolt (cầu điện), Frost Zone (vòng gai băng), Repel Pulse (vòng xung lực), Flame Nova (vòng lửa), Spear of Light (giáo ánh sáng bay), Meteor Fall (thiên thạch), Gravity Well (xoáy trọng lực), Shadow Step (khói bóng tối), Venom Kunai (kunai độc), Thousand Cuts (chùm vệt chém), Barrier (khiên lục giác), Tempest (lốc giông + sét), Mirror Aegis (vòm pha lê gương), Asura Form (bóng Asura sáu tay), Sacred Rain (cột mưa sáng), Absolute Zero (khối băng giam), Phantom Blades (quạt kiếm ma), Black Hole (hố đen có đĩa bồi tụ). Các phép buff / hồi máu / nước vốn đã có hình riêng (fx_healcross, fx_vines, fx_ironshell, fx_swordsigil...).
  - **Hiệu ứng hợp nền, không chọi nhau**: mọi ảnh hiệu ứng (61 ảnh, cả cũ lẫn mới; trừ ảnh hạt trắng p_* / slash_white dùng để nhuộm) qua một bước chỉnh màu chung `Tools/FxArt/fx_harmonize_v319.ps1`: bão hoà x0.55, nén vùng trắng chói, ám nhẹ màu sương sân đấu, phần tối trong suốt hơn (đọc như ánh sáng trong sương thay vì mảng neon đặc). Asura là hồn ma đỏ mờ sau lưng. Bản gốc: `Tools/FxArt/fx_before_v319h` (chạy lại script luôn tính từ bản gốc).
    - `PaintFx`: hiệu ứng lớn (cao >= 2.4) vẽ đè lên người (lớp >= 24) nhạt 18%; nhiều hiệu ứng lớn cùng lúc (phép + combo) tự nhạt dần theo số lượng. Tempest, Asura, Black Hole thu nhỏ lại.
  - Công cụ chơi thử: chế độ `sets319` (mặc từng bộ mới, ghi chỉ số thưởng; thử tạo / đăng xuất / sai mật khẩu / đăng nhập), chế độ `enemyatk` (đứng yên cho quái đánh, chụp mỗi 0.2 s, kèm 4 phép + đầy mana để kiểm tra icon).
  - **Cân lại thang số (không đổi độ khó)**: trước đây người chơi ~500 máu đấu đối thủ ~11.000 máu - trận vẫn cân nhưng nhìn lệch 20 lần. Giờ (`Balance.EnemyHpScale / PlayerDamageScale / EnemyDamageScale`): máu đối thủ x0.45 và sát thương người chơi gây ra x0.45 (số đòn để hạ đối thủ như cũ); máu người chơi ~x2 (gốc 100 -> 200, mỗi điểm HP 10 -> 16, cộng thêm máu tự tăng theo cấp) và sát thương đối thủ gây ra x2 sau công thức giáp (DEF giữ nguyên giá trị). Hút máu / Life Siphon x2, phản đòn ÷2, hút máu của quái Vampiric x0.45 để % so với máu tối đa giữ như cũ. Ví dụ boss màn 10 (bot): người 421 máu / boss 615 máu. Bot "average" đánh màn 1-20 sau khi đổi: thắng 2-0 mọi màn thường, boss màn 20 thắng ở lần thứ 3 - giống đường cũ.
  - **Mana nhiều hơn, phép tối thượng rẻ hơn**: mana gốc 50 -> 70, +1 mỗi cấp (`Balance.AutoMana`); phép bậc 5 (tối thượng) giá x0.8 (85-120 -> 68-96). % mana hồi mỗi đòn trúng / bị đánh / đỡ hạ nhẹ (7.5/6/3% -> 6.2/5/2.5%) vì thanh mana đã dài hơn - tính chung vẫn nạp đầy nhanh hơn trước.
  - **Điểm chỉ số có giá trị tăng dần (bản 3.19b)**: mỗi cấp vẫn 3 điểm, nhưng giá trị 1 điểm tăng mỗi 10 cấp theo cấp NHẬN được điểm đó (`Balance.PointTier`, `PlayerProgress.NextPointLevel`): ATK +2/+3/+4/+5/+6/+7, HP +16/+20/+24/+28/+32/+36, DEF +1/+1.5/+2/+2.5/+3/+3.5, Mana +5/+6/+7/+8/+9/+10 (cấp 1-10 / 11-20 / ... / 51-60). Điểm cũ giữ giá trị lúc nhận (không tự mạnh lên), Reset Stats rồi cộng lại cho đúng tổng như trước - không lợi dụng được. Lưu bằng `hpVal/atkVal/defVal/manaVal`; save cũ được quy đổi 1 lần theo giá trị trung bình các điểm đã cộng. Bảng Character hiện "+X per point" cho điểm kế tiếp và cấp mà điểm bắt đầu mạnh hơn; màn kết quả báo khi lên bậc mới. Ngoài điểm, mỗi cấp tự cộng máu 6 + cấp/5 và +1 Mana.
    - Người chơi "trung bình" ở màn 50 vì thế có ATK cao hơn ~55%, chịu đòn hơn ~43% -> quái bù ~80% (`Balance.PointCompHp/Atk`: máu +1.4%, ATK +0.6% mỗi màn từ màn 6). Bot "average" kiếm, cả 50 màn: 51 trận thua 1, 139 sao (trước: 57 trận thua 6 - 5 lần ở boss cuối, 142 sao); boss cuối dễ hơn trước.
  - **Chân dung trong Character / Backpack đứng trên bục đá** (trước đây chân rơi xuống dưới mép bục): hạ khung 520 -> 400 và nâng chân lên mặt bục.
- **Âm thanh: kiểm tra toàn bộ + nâng cấp (bản 3.19c)** - kiểm tra 111 file (độ to, đỉnh, lệch DC, chỗ nối vòng lặp, file thiếu / thừa) + cách phát trong code.
  - Kết quả kiểm tra: không file nào vỡ tiếng, không thiếu file, chỗ nối vòng lặp nhạc / tiếng nền đều liền. Lỗi tìm thấy: `lose.wav` lệch DC -0.058 (và 22 file lệch nhẹ); tiếng niệm phép chênh nhau 13 dB (Dragon Flame -5 dB, Venom Kunai -18 dB); 3 biến thể tiếng chém / trúng lệch nhau ~2.5 dB (đánh liên tục nghe chỗ to chỗ nhỏ); mọi thứ là mono; kênh phát xoay vòng nên có thể cắt cụt tiếng đang ngân; cùng một tiếng gọi nhiều lần trong 1 khung hình bị cộng dồn; nhạc không nhường tiếng cho khoảnh khắc lớn; nhạc 3 bài nạp giải nén cả bài vào RAM.
  - `Assets/Editor/Audio/AudioGen.cs` (chạy lại `gen.ps1`, 15 s): nhạc 3 bài và 5 tiếng nền thành **stereo** - nhạc tách nhạc cụ trái / phải (dây 2 lớp 2 bên, koto trôi qua lại, trống con trái, gõ vành phải, vang stereo 2 kích thước), trận đấu thêm shaker 2 bên và dồn trống cuối mỗi câu; tiếng nền 2 kênh khác hạt ngẫu nhiên (rộng, tiếng dế / giọt mưa / tiếng tách rơi về từng bên; tiếng lửa tách mềm hơn). **Bước chân** mới: `step1..3` (đất sỏi), `step_heavy` (boss dậm). **Hậu kỳ** `Post`: khử DC, cân 3 biến thể chém / trúng / bước bằng nhau, cân tiếng niệm phép về một mức (phép thường -13 dB, tối thượng -10.5 dB). Các tiếng khác giữ nguyên từng byte (47 file). Bản cũ: `Tools/Audio/old_backup/before_v319c`.
  - `Sfx`: 20 kênh, chọn kênh rảnh trước rồi mới lấy kênh cũ nhất; cùng một tiếng trong 35 ms thì lần 2 nhỏ lại, lần 3 bỏ; tiếng trong trận đặt **trái / phải theo vị trí trên màn hình** (vung, trúng, đỡ, né, nhảy, bị đánh, phép, bước chân - tối đa lệch 50%); **nhạc tự nhỏ xuống** khi tối thượng / KO / boss đổi giai đoạn / thắng / thua / lên cấp rồi to lại từ từ; **Pause** lọc thấp nhạc + tiếng nền (nghe như sau cánh cửa). Nhạc nạp kiểu Streaming, tiếng nền CompressedInMemory.
  - `FighterRig.Footsteps`: bước chân theo tốc độ chạy thật (chạy nhanh bước dày), người chơi to hơn đối thủ, boss dậm nặng.
  - Chế độ chơi thử `audio319`: kiểm tra clip stereo nạp đúng, bước chân, pan, chặn chồng tiếng (4 lần gọi -> 2 kênh), mức ra loa trái / phải thật (tiếng ở mép phải: phải 0.33 / trái 0.20), nhạc nhỏ khi tối thượng (0.42 -> 0.19), Pause lọc 750 Hz.
  - Nghe so sánh cũ / mới: `Tools/Audio/nghe_thu_v319c.wav` (nhạc trận / boss / menu, mưa, rừng, 5 tiếng phép cũ rồi mới, bước chân).
  - **Nạp trước tiếng (bản 3.19c)**: mọi clip để `preloadAudioData = 0` nên lần phát đầu của mỗi tiếng phải nạp + giải nén ngay giữa trận (đo trong editor 1-14 ms / clip, 8 clip lớn = 37.5 ms -> khựng hình đúng lúc tung tối thượng / KO). `Sfx.Warmup()` chạy ở Home: giải nén dần ~4 ms mỗi khung hình, 112/112 clip sẵn sàng sau < 3 s; lần phát đầu còn 0.6 ms cho cùng 8 clip. Tốn ~10 MB RAM cho tiếng đã giải nén (nhạc vẫn Streaming). Bỏ ghép chuỗi mỗi bước chân / mỗi lần niệm phép (bớt rác GC).
- **Kiểm tra tổng thể (bản 3.19c)** - chụp 21 màn UI, 11 phép tối thượng, 5 boss; chạy combo, vũ khí, Survival, Boss Rush, đo hiệu năng.
  - Sửa: tên đối thủ dài chui dưới vòng huy hiệu + ô trạng thái đối thủ (BLEED / SLOW) đè lên vòng huy hiệu -> cả hai lùi vào dưới thanh máu (`DuelHud`, `GameplayController`); dòng gợi ý skill Elite đè lên hàng ô trạng thái người chơi -> hạ xuống; dòng chú thích dấu cảnh báo trong Pause tràn khung -> chữ nhỏ lại; tiêu đề "Sets worn" (Backpack) đè viền trên -> lùi xuống.
  - Không phải lỗi game: combo Execution trong test lúc được lúc không vì dựa vào cú khựng 0.35s trùng giờ -> test choáng đối thủ chủ động (13/13). Survival trong test chậm vì save test cấp 60 không đồ, ATK 12. Ảnh "ko_banner" không có chữ KO vì chụp đúng lúc giữa 2 banner.
  - Hiệu năng (chế độ `perf`, bot "good" đánh boss màn 40 / 50 ở tốc độ thật, 20 s): trung bình 1.2 ms / khung, p99 2.7 ms; khựng chỉ trong 0.5 s đầu trận (nạp sân, nằm dưới màn giới thiệu VS), giữa trận không có khung > 33 ms.
- **Màn hình mở game: đăng nhập + loading (bản 3.19d)** - `UI/TitleScreen.cs`, hiện 1 lần mỗi lần mở game (về Home từ trận không hiện lại; chạy test batchmode tự bỏ qua trừ khi `SW_TITLE=1`).
  - Logo + nền riêng `Backgrounds/title_bg` (ChatGPT, cảnh đêm trăng tròn: biển mây, thành trên núi thắp đèn, người chiến binh trên vách đá; ảnh chụp `Tools/FxArt/raw_v319/title_0..3.jpg`) -> vào Home thành bình minh; nền chuyển động nhẹ; hộp đăng nhập: đã nhớ tài khoản -> "Signed in as ..." + Play / Switch account / Log out; chưa -> Username / Password + Log in / Create account / Play as Guest. Enter = đăng nhập / chơi, Tab đổi ô. Tạo tài khoản luôn nhận tiến trình Khách (đang đăng nhập thì đăng xuất trước, không sao chép tài khoản khác).
  - Loading thật: nạp sẵn mọi tiếng hiệu ứng (112 clip) + 86 ảnh hiệu ứng (`Resources/Preload/fx_list.txt`, tự cập nhật bởi `Editor/PreloadManifest.cs` khi thư mục FxArt đổi) -> lần đầu dùng phép giữa trận không còn khựng. Thanh tiến độ theo số mục đã nạp, mỗi khung hình làm tối đa 8 ms nên thanh + mẹo chơi chạy mượt; tối thiểu ~1.6 s, thực tế ~2.5 s. Xong mờ dần vào Home.
  - Chế độ test `title`: tạo tài khoản sai / đúng, chụp thanh loading, đăng xuất, sai mật khẩu, đăng nhập lại.
- **Hoạt ảnh nhân vật (bản 3.19e)** - chụp từng khung (chế độ `anim`, kiếm / đại đao / găng / giáo), giữ nguyên bộ hình gốc, chỉ sửa cách dùng khung + biến đổi trong code (`FighterRig.PoseXf`; nén / giãn, quay người, giật lùi vốn đã có ở `VisualMotion` nên không thêm lần 2):
  - **Nhảy**: bộ hình không có khung nhảy -> trước cả cú nhảy là 1 khung đang bước (như chạy trên không). Giờ: vừa bật = khung sải chân chúi nhẹ, phần lớn thời gian trên không = khung ngồi thủ (co gối, cuộn người) chúi về trước 10°, rơi nhanh = khung duỗi chân ngả nhẹ ra sau.
  - **Trúng đòn**: trước phủ đỏ cam đặc cả thân ~0.3 s (mất hình bóng đen, càng lâu khi bị đánh liên tiếp). Giờ loé trắng ~0.05 s + viền sáng bừng, rồi sắc đỏ nhạt tắt nhanh; tính theo thời gian thật nên khựng hình (hit-stop) không kéo dài (`HitFlash.Impact`). Nháy trạng thái (hồi máu, buff, cảnh báo) giữ như cũ.
  - **Hai đấu sĩ không lồng vào nhau**: khoảng cách tối thiểu 0.55 -> 0.64 x (bề ngang 2 bên) (`DuelManager`), vẫn trong tầm vật. Bot đánh màn 1-12: thắng như trước (boss màn 10 thua 1 lần).
- **Camera + ánh sáng sân đấu (bản 3.19f)**
  - `DuelCamera` (đấu 1v1): hai bên áp sát thì khung thu gần tối đa 8%, xa thì trả về khung gốc; tâm trôi về giữa hai đấu sĩ; nhảy cao nâng khung lên. Chỉ thu gần (không lộ mép ảnh nền), mép dưới giữ cố định; biên sân khoá theo khung gốc (`ArenaBounds.SetBase`) nên luật chơi không đổi; nhường cho camera K.O.; tắt "Screen shake" thì khung đứng yên.
  - `ArenaLight`: tia sáng mềm xiên từ trên (nắng rừng trúc, nắng sớm làng thác, trăng đền tím, quầng đỏ toả quạt từ nhật thực; tường thành mưa không có) thở + trôi chậm sau nhân vật; vignette ám màu theo sân ở 4 góc. Ảnh vẽ bằng code, không thêm file. Effects "Minimal" bỏ tia sáng, vignette nhạt hơn.
  - Kiểm tra: bot đánh màn 1-10 thắng cả 10; `perf` màn 40 / 50: trung bình 0.9 ms / khung, p99 2 ms. Chụp boss ở preset High (`bosses` giờ tự đặt High).
  - Đã soát tối ưu ảnh: mọi texture đã nén, không mipmap, kích thước hợp lý (icon 256-320 px, nền 1920x1080) - tổng ~80 MB bộ nhớ đồ hoạ, không cần đổi.
- **Boss cùng cỡ người chơi (bản 3.19g)** - trước boss to gấp ~1.7-1.9 lần (khung va chạm 3.4 x 2 nhân 0.85, cộng bộ hình boss vốn vẽ to hơn 15-26%). Giờ khung va chạm boss 2 x 1.2 (`GameConfig` + prefab, và EnemyController tự lấy theo GameConfig khi sinh boss nên không phụ thuộc prefab cũ), hệ số riêng từng bộ hình `FighterRig.BossSize` = chiều cao đứng người chơi / boss đo từ pixel khung IDLE (Brute 0.867, Duelist 0.815, Marksman 0.792, Caster 0.861, Final 0.812). Khoảng cách tối thiểu giữa 2 bên dùng chung công thức với đối thủ thường. Mọi hiệu ứng / cảnh báo / vùng đánh của boss tính theo `height` nên tự co theo. Vùng nhận đòn (collider) của boss giữ rộng 2.0 như cũ - đòn người chơi dò theo collider, để 1.2 thì trượt nhiều (bot thua Duelist 7 lần). Kiểm tra: Boss Rush bot thắng Brute, Duelist, Marksman, thua Caster; bot màn 1-20: 22 trận thua 2, Duelist thắng ngay lần đầu - như trước khi đổi.
- **Bục nhân vật, bổ nhào, kiểu vung theo vũ khí (bản 3.19h)**
  - Character / Backpack: chân nhân vật đặt giữa mặt bục (trước đứng sát mép trước), hình nhỏ lại 400 -> 370 để bục lộ quanh chân.
  - Nhảy + đánh (Air Slash): bỏ cú lộn tròn 360° - giờ chúi người về trước 34° giữ suốt cú lao (xoay quanh giữa thân, `VisualMotion.Tilt`), dùng khung bổ mạnh (giơ cao rồi bổ xuống) thay cho khung chém hất lên.
  - Mỗi vũ khí một kiểu vệt, dài đúng tầm thật (`FighterRig.PlayerSwingFx`, `HitFx.Stab`): giáo = đâm thẳng dài (đòn kết 2 mũi), găng = cú đấm ngắn + vòng bung, dao găm = 2 nhát chéo chữ X sát người, đại đao = bổ dọc từ sau đầu xuống (đòn kết có bụi + sóng chấn), gậy = xoay trước + sau lưng, xích liềm = sợi xích + lưỡi liềm (đã có theo tầm thật), kiếm = chém chéo. Hiệu ứng lúc trúng cũng theo vũ khí: giáo xuyên thẳng, gậy chớp tròn (đòn tù), găng lực đi thẳng - không còn trăng khuyết cho mọi vũ khí. Tầm đánh vốn khác nhau (giáo x1.4, găng x0.7, xích liềm x2.3) giờ nhìn thấy được.
- **Training (bản 3.19i)**: hình nộm luôn quay mặt về phía người chơi (trước đứng quay lưng nếu người chơi vòng ra sau); bật "No spell cooldown" là các phép đang chờ hồi ngay (trước phải đợi hết lượt chờ cũ). Chế độ test `training` kiểm tra cả hai (hình nộm: phải -> 1, trái -> -1; phép đang chờ 4.1 s -> 0 s sau khi bấm nút).
- **Tầm vũ khí + Mastery riêng (bản 3.19j)**
  - Tầm đánh (x1.5 đơn vị): găng 1.05, dao 1.2 (0.85 -> 0.8), kiếm 1.5, đại đao 1.95, gậy 2.1 (1.2 -> 1.4), giáo 2.4 (1.4 -> 1.6), xích liềm 3.45. Gậy đánh 2 phía trước đây đặt hộp đòn giữa người nên phía trước chỉ ~1.53 (ngắn như kiếm) -> giờ trước 100% tầm, sau 70%. Vũ khí huyền thoại giữ phần hơn cũ so với loại (Stormpiercer 1.7, Dawnbreaker 1.45, Whisper Twins 0.8). Vệt vung gậy dài theo tầm mới.
  - 8 Mastery chỉ "đánh thêm 1 lần" đổi thành hiệu ứng riêng (kiểm tra bằng chế độ test `mastery`): Slash Wave đẩy lùi + chảy máu 25% ATK/s 4s; Quake khiên đá 15% máu 5s; Chain Lightning hoàn nửa Mana; Meteor Fall các phép khác hồi nhanh 3s; Stun Bolt hết choáng vẫn chậm 50% thêm 3s; Thousand Cuts mỗi nhát hồi 1.5% máu; Dragon Flame hồi 15% máu + 25% ATK 5s; Tsunami nước rút kéo đối thủ về sát người chơi rồi choáng 1.2s (boss 0.6s).
  - Chế độ test `bench` sửa lại: bậc không có đủ 7 loại vũ khí thì lấy vũ khí cùng loại bậc gần nhất và quy ATK về bậc đang đo (trước 4 loại đánh tay không vì tìm theo tên món đồ cũ). CHƯA chạy xong lần đo cân bằng sau khi đổi tầm.
- **Âm thanh trong Unity + Audio Mixer (bản 3.19k)**
  - Bộ tạo âm thanh chuyển từ `Tools/Audio` vào `Assets/Editor/Audio` (không vào bản build). Menu **Shadow Warrior > Audio**: Sound Generator (Generate all / Sounds only, tìm và chọn từng tiếng), Open Generator Code, Check Mixer. Tạo vào thư mục tạm rồi chỉ chép file thật sự đổi. `Tools/Audio/gen.ps1` vẫn chạy, dùng chung file code.
  - Mono trong Unity tính số lẻ chính xác hơn .NET nên lúc đầu 114/115 file ra khác; ép `(float)` ở các chỗ tính độ dài / thời điểm -> chạy trong Unity lệch tối đa 2/32767, bấm Generate không đổi file nào; chạy `gen.ps1` vẫn trùng từng byte 115/115.
  - `Sfx` tự nối vào `Assets/Resources/Audio/GameMixer.mixer` nếu có, 5 nhóm: Music, Ambience, SFX, Spells, UI (suy từ tên file: `Sfx.GroupNameOf`). Chưa có mixer thì phát thẳng ra loa như cũ. Mixer đã tạo trong Editor (Master + 5 nhóm, đều 0 dB); Check Mixer báo OK. Chế độ test `audio319` phát thử 107 tiếng: 107 đúng nhóm, 0 sai; nhạc ra nhóm Music, tiếng nền ra nhóm Ambience.
  - Chế độ test `audiogen`: chạy bộ tạo trong Unity, so với file đang dùng, đếm nhóm.
- **Đưa toàn bộ code vào Unity (bản 3.19l)**
  - Không còn file code nào ngoài `Assets`. 43 script cũ trong `Tools` cất ở `Tools/old_scripts.zip`. Các mục phía trên còn nhắc tên `.ps1` / `.py` là nói về script cũ này.
  - Menu **Shadow Warrior > Art Tools** (`Assets/Editor/ArtTools`): 21 công cụ làm ảnh. `ArtJobs.cs` = từng công việc, `FxCut` / `BgBake` / `IconRemix` / `BossSheet*` / `ArtPost` = phần xử lý ảnh, `GearRoster.cs` = danh sách icon trang bị. Công cụ tên "Old" ghi đè ảnh mới hơn, chỉ để tham khảo.
  - Menu **Shadow Warrior > Play Test** (`Assets/Editor/PlayTest`, bot ở `Assets/PlayTest`): bot chơi trên bản sao ở `%LOCALAPPDATA%\ShadowWarriorPlayTest`, không đụng project và save thật. `SmokeRunner` từ chối chạy nếu không phải bản sao.
  - 4 script Python vẽ / tạo tiếng đời đầu không chuyển vì ảnh và tiếng đó đã bị thay hết.
  - Code công cụ nằm trong thư mục Editor hoặc `#if UNITY_EDITOR` nên không vào bản build. Ảnh gốc và ảnh cũ để khôi phục vẫn ở `Tools` (không phải code; đưa vào Assets thì Unity phải nhập thêm hàng trăm ảnh).
  - So script cũ với code mới trên cùng đầu vào (878 file kết quả): trùng hoặc lệch tối đa 2/255 mức nhìn thấy được, nền trận lệch tối đa 5/255 do nén JPG. Riêng các icon huyền thoại kiểu cũ (không dùng nữa) lệch vị trí tia lấp lánh.
- **Nhạc trận mới, bỏ cảnh báo đòn thường, sửa mũi tên (bản 3.19m)**
  - Nhạc trong trận soạn lại: `music_battle` (93 giây), `music_battle2` (88 giây, mới), `music_boss` (84 giây). Chương 1, 3, 5 và Training dùng bản 1; chương 2, 4 và Survival dùng bản 2. Code: `Assets/Editor/Audio/AudioBattleMusic.cs`. Bản cũ: `Tools/Audio/old_backup/before_v319m`.
  - Nhạc cũ phô 24-60 cent vì hàm `Pluck` làm tròn chu kỳ; `PluckT` mới đúng cao độ. `music_menu` chuyển sang `PluckT` ở bản 3.19n.
  - Cảnh báo (dấu "!", nháy màu, tia ngắm, âm báo, vệt dưới đất) chỉ còn ở chiêu của boss. Đòn thường của quái và boss, chiêu của Elite không còn dấu báo; vòng đất của Ground Spikes và vòng nổ của Elite Explosive giữ lại vì là một phần của chiêu. `AttackTelegraph` vẫn ghi trạng thái cho bot.
  - Mũi tên: `ArrowProjectile` đặt `localPosition = 0` lên chính object gốc nên tên bị dời về (0,0), bay quá đầu. Giờ bắn từ cung, cao 0.45 x height (ngang ngực). Boss cung và quả cầu của Caster dùng cùng độ cao.
  - Cân bằng lại vì tên giờ trúng thật: boss 30 (Marksman) BossHp 2.30 -> 0.95, BossAtk 1.50 -> 0.42; một loạt 5 tên chỉ trúng 1 mũi; loạt tên của boss 50 giảm từ 0.7 xuống 0.3. Bot trung bình, kiếm, Normal: boss 30 thắng lần đầu (lv33); boss 50 thua 10 lần trước khi giảm, sau khi giảm thắng ở lần thứ 6 (lv57-60); màn 49 thua 6 lần mới thắng (không sửa).
- **Hoàn thiện hình ảnh, âm thanh, giao diện (bản 3.19n)**
  - Nền: vệt nối (đường kẻ dọc giữa ảnh cột 952-961 và đường ngang quanh hàng 539) do ghép 4 ô đã được xoá ở `chapter_1..5.png`, `home_bg.jpg`, `bp_stage.jpg`, `title_bg.jpg`; `chapter_N_play.jpg` làm lại từ ảnh đã sửa bằng `BgBake` (cùng thông số, trước khi sửa làm lại cho ra trùng từng điểm ảnh). Công cụ mới: `Assets/Editor/ArtTools/SeamHeal.cs`, Art Tools > **Fix: background seams**; công cụ ghép nền 4 ô tự sửa luôn. Chỗ có chi tiết thật vắt qua đường nối (cờ chương 3) không bị kéo màu. Bản cũ: `Tools/Backgrounds/before_v319n`. Nền menu (`tab_*`, `panel_bg`) chỉ lệch 1-2 mức sáng, nằm sau bảng nên để nguyên.
  - Thanh máu quái: đặt ngay trên đỉnh đầu nhìn thấy (0.75 x height + 0.3) thay vì trên khung va chạm (treo cao ~0.8 ô); rộng 0.8-1.05.
  - Màn thắng boss: 3 nút chọn cuộn phép giữ nền thép như mọi nút, có hình phép, tên tô màu hệ, dòng "Tier N scroll", vạch màu hệ phía dưới (trước tô cả nút vàng / xanh sáng, chữ trắng gần như không đọc được).
  - Bảng Training: 920 x 300, chữ nút 20 -> 24, đồng hồ sát thương 17 -> 21, chữ dài tự co.
  - Hết hiệp thì dòng gợi ý skill Elite tắt dần (trước còn nằm cạnh chữ K.O. / PERFECT tới hết 8 giây). Banner K.O. / PERFECT kiểm lại trên ảnh chụp: hiện đúng.
  - Âm thanh: koto trong `music_menu` và nhạc ngắn `win` / `lose` đổi sang `PluckT` (đúng cao độ; trước lệch tới 17-60 cent). `PluckT` thêm bản chọn tần số lấy mẫu. Tiếng `regeneration` giữ `Pluck` cũ vì đổi sẽ làm lệch chuỗi ngẫu nhiên của mọi tiếng phép phía sau. Bấm Generate trong Unity chỉ đổi 3 file này. Bản cũ: `Tools/Audio/before_v319n`.
  - Tự kiểm sau khi sửa: chế độ test ui, ui2, modes, training, audio319 (107/107 đúng nhóm), title, homecheck, audiogen đều errors=0, log không có lỗi biên dịch hay exception; bot chiến dịch (trung bình, kiếm, Normal) màn 1-10 thắng 10/10, không thua trận nào.
- **Soát lại chữ khó đọc trên menu (bản 3.19o)** — chụp lại mọi màn hình menu, sửa chỗ chữ bị cụt / chìm:
  - Shop: mô tả vũ khí cho co tới 16 (trước 19 nên câu cuối bị cụt); câu mô tả liềm xích (`DuelData`, Kusarigama) rút từ ~260 xuống ~145 ký tự, giữ đủ ý.
  - Backpack: nút lọc và 4 ô phép đang chọn (nền xanh sáng) có chữ trắng hẳn, viền chữ xanh đen (hàm `Filt`); tên đồ dưới ô trang bị rộng 162 px, cỡ 14-20, màu sáng hơn (trước co xuống ~13 px).
  - Spell Tree: tên phép rộng hơn ô (cỡ 13-18 thay 11-17, có viền chữ đen; "Chain Lightning" trước chỉ còn 11 px); nút Combo Notes bỏ nền vàng nhạt, chữ vàng trên nút thép.
  - Gems > Combine: mỗi hàng còn 2 dòng (tên + loại ngọc, rồi số lượng I / II / III) thay 3 dòng; dòng số lượng trước đè lên viền dưới khung.
  - Chọn màn: nửa trái thẻ có lớp tối đều rồi mới mờ dần (`EnemyPortraits.Frame`), viền sáng của chân dung không còn chạy ngang qua chữ "Level 25" / tên đối thủ.
  - Trong trận: số phím 1-4 dưới ô phép đổi từ vàng (chìm trên dải khung vàng) sang trắng ngà, đậm, viền đen.
  - Nền menu `tab_*`, `panel_bg`: đo lại thì chỗ "vệt nối" chỉ là ô vuông 8 x 8 của file JPG, không phải đường ghép, nên giữ nguyên ảnh gốc.
  - Mũi tên quái cung (Survival, đứng yên cho bắn): tên bay ở y -2.02, thân nhân vật -2.90..-0.90 (ngang ngực), trúng đều; không còn dấu cảnh báo ở đòn thường.
  - Tự kiểm: ui, ui2, homecheck, survdiag đều errors=0, log không có lỗi biên dịch / exception; bot chiến dịch màn 1-10 qua cả 10 màn (boss màn 10 thua lần đầu 1-2, thắng lần 2; bản này chỉ đổi giao diện và chữ nên đó là may rủi của bot).
- **Mỗi vũ khí một bộ đòn riêng, đòn đánh và lúc niệm phép rõ hơn (bản 3.19p)** — vẫn dùng nguyên bộ hình gốc của từng vũ khí (ATTACK1 / ATTACK2 / HIT / WALK, 8 khung mỗi dải), chỉ đổi cách chọn khung, dáng thân và hiệu ứng:
  - Trước: mọi đòn chỉ chạy lại 1 trong 2 dải ATTACK1 / ATTACK2 từ đầu tới cuối. Combo 5 đòn của găng là A1 A2 A1 A2 A2 (cú đá cao ở mọi đòn chẵn), đòn kết giống đòn thường, 1 lần bấm găng đánh 3 nhát / dao găm 2 nhát nhưng hình chỉ vung 1 lần, niệm phép là 1 khung đứng im giống nhau cho mọi phép.
  - Giờ (`FighterRig`, bảng `MvBuild`): mỗi vũ khí có bảng đòn riêng, mỗi đòn là một chuỗi khung chọn tay từ các dải gốc, đánh dấu khung trúng. Khung gồng chia nhau thời gian trước nhát đầu (khung gồng cuối giữ lâu nhất), mỗi khung trúng hiện ra đúng lúc nhát đó trúng, giữ một nhịp rồi thu về. Combo mỗi nhịp một đòn khác nhau (kiếm: chém chéo xuống -> thụt người chém hất lên -> đòn kết thu thấp, giơ cao, lao chém sâu; găng: đấm thẳng x3 / đấm thân + móc / đấm + gối / gối + đấm + móc / đòn kết móc lên + đá cao; dao găm: đâm đôi / chém chữ X / đâm từ trên + rạch ngang...). Đòn theo hướng (lao, chém lùi, quét chân, trên không, vật) cũng có chuỗi riêng từng vũ khí; vũ khí đánh 2 nhát (dao, gậy, găng) hiện đủ 2 nhát.
  - Dáng thân: gồng thì ngả + lùi nhẹ + nén người, trúng thì chúi + đẩy tới + giãn, nảy nhẹ mỗi nhát; viền sáng loé trắng và dày lên một thoáng ở mỗi nhát; đòn kết / vật để lại bóng mờ của khung gồng. `VisualMotion` không còn tự hẹn giờ lò xo xoay / lao cho đòn của người chơi (trước lệch với nhát thật) mà nhận `StrikeKick` đúng lúc từng nhát.
  - Vệt đòn theo nhát: găng vẽ từ vai tới đúng nắm đấm / gối / bàn chân của khung đang hiện (vị trí đầu vũ khí đo sẵn từ ảnh, `SheetLib.Tips`); nhát 2 của dao là đường rạch ngang thấp, nhát 2 của gậy quét ra sau lưng; đòn thường của đại đao là chém ngang nên vệt ngang, bổ dọc dành cho đòn kết.
  - Niệm phép: phép đánh / khống chế = chĩa vũ khí tới, phép buff / hồi máu = giơ vũ khí lên (mỗi vũ khí khung riêng). Lúc niệm viền người đổi sang màu hệ phép và dày lên, ở đầu vũ khí loé sáng + vòng sóng + đốm sáng giữ suốt lúc niệm; phép đánh có thêm vệt phóng tới, phép buff / hồi có quầng sáng sau lưng (ảnh vẽ tay `p_sparkle`, `p_ring`, `p_glow`, `p_streak`).
  - Chỉ áp dụng cho người chơi; quái dùng bộ hình vũ khí giữ cách cũ. Thời điểm trúng đòn, sát thương, tầm đánh không đổi.
  - Chế độ test mới `moves` (SmokeCustom): chụp combo, lao, quét, chém lùi, trên không, vật, niệm phép đánh + buff của từng vũ khí (`mv_<vũ khí>_<đòn>.png`).
  - Tự kiểm (3.19p): `moves` chụp đủ 7 vũ khí, errors=0, log không có lỗi biên dịch / exception; xem lại từng dải ảnh để chắc mỗi nhịp combo là một đòn khác nhau và khung trúng hiện đúng lúc trúng. Bot chiến dịch (trung bình, kiếm, Normal) màn 1-10 thắng 10/10, không thua trận nào, errors=0.
- **Quái và boss cũng có bộ đòn riêng, âm thanh qua FMOD, trọng tài hô hiệp (bản 3.19q)**
  - Đòn quái (`FighterRig`, cuối `MvBuild`): quái cầm vũ khí có bộ hình riêng (giáo, đại đao, gậy, xích liềm, găng) dùng luôn bảng đòn của vũ khí đó; Warrior / Blade Dancer (bộ hình gốc), Iron Guard, cung thủ, pháp sư và 5 boss có bảng riêng (`BASE`, `SHIELD`, `ARCHER`, `CASTER`, `BOSS`/`B1`..`B5`). Chữ cái thêm: t = ATTACK, y = HEAVY, s = SLAM, l = LUNGE, r = RAISE, c = CAST, m = SUMMON, d = DASH; khoá thêm M (dậm đất), O (bắn), U (giơ tay gọi phép).
  - Đòn liền nhau của quái tự tăng nhịp combo (trong 0.45s sau đòn trước) -> chuỗi đòn mỗi nhát một kiểu. Lúc gồng, viền quái nóng dần sang vàng cam ở nửa sau thời gian gồng rồi tắt ngay khi nhát đánh ra: nhìn là biết sắp bị đánh để né / đỡ. Đòn lớn để bóng mờ, mỗi nhát viền loé + thân giật tới như người chơi.
  - Đòn theo hướng của đối thủ (lao, quét, chém lùi...) báo đúng thời điểm trúng cho rig (`EnemyController.PlayMove` -> `NextMove`), nên khung trúng hiện đúng lúc gây sát thương. `FighterRig.Play` xoá tỉ lệ trúng của đòn trước (trước đây đòn theo hướng có thể dính nhịp của đòn thường vừa đánh). Sát thương, thời điểm trúng thật, AI không đổi.
  - Chế độ test mới `emoves` (SmokeCustom): chụp đối thủ / boss từng màn tự đánh (`SW_ARG2` = danh sách màn, mặc định 1,3,7,13,21,22,31,32,10,20,30,40,50 = mọi loại đối thủ + 5 boss).
  - Âm thanh: project FMOD ở `FMODProject/ShadowWarrior.fspro` (FMOD Studio 2.03.15), dựng lại hoàn toàn bằng `fmodstudiocl.exe -script Tools/build_sw.js ShadowWarrior.fspro` (script cũng build bank ra `FMODProject/Build`). Mỗi tiếng của game = 1 event `event:/<Nhóm>/<tên>` (Music, Ambience, SFX, Spells, UI, Voice); có vang chung (Reverb), nén nhạc, giới hạn âm lượng tổng. Tiếng trúng đòn / đỡ / bước chân / vung vũ khí trộn thêm lớp tiếng Kenney (chọn ngẫu nhiên mỗi lần phát), tiếng giao diện thay bằng Interface Sounds, nhạc trận / boss / menu thay bằng nhạc tải về. Nguồn (đều CC0): Kenney Impact Sounds, RPG Audio, Interface Sounds, Voiceover Pack (Fighter); OpenGameArt: battleThemeA (cynicmusic), Epic Boss Battle (Juhani Junkala), Oriental (Shadowfire452) — ghi ở `FMODProject/Assets/Music/CREDITS.txt`.
  - Code: `Sfx.cs` thêm `Sfx.IBackend`; `FmodAudio.cs` (chỉ biên dịch khi có define `SW_FMOD`, tức sau khi cài plugin FMOD for Unity) tự đăng ký, tiếng nào có event thì phát qua FMOD, không có thì vẫn phát AudioSource như cũ. Lệch trái / phải = event 3D trước listener cố định, khoảng cách tối thiểu lớn để không nhỏ đi; đổi nhạc nhỏ dần / to dần; Pause = lọc thấp trên bus Music + Ambience.
  - Lưu ý khi sửa project FMOD bằng script: không xoá AudioFile (FMOD xoá luôn file trên đĩa), không để script trong `FMODProject/Scripts` (FMOD Studio tự chạy mọi file ở đó mỗi lần mở project).
  - Trọng tài hô (`Sfx.Voice`, file `Resources/Audio/vo_*.ogg` dự phòng khi chưa có FMOD): "Round 1..5" / "Final round" đầu hiệp, "Fight!", "Time" khi hết giờ, "Flawless victory" khi thắng hiệp không mất máu, "You win" / "You lose" khi hết trận.
  - Tự kiểm: `emoves` chụp đủ 13 màn errors=0 (Brawler gồng viền vàng rồi đấm, boss vác đao rồi bổ); bot chiến dịch màn 1-3 errors=0 sau khi thêm code âm thanh. Kiểm tra độ khó nhanh (bot trung bình, kiếm, Normal, màn 1-50, tối đa 6 lần mỗi màn): qua 49 màn, thua 16/68 trận; màn thường gần như thắng ngay lần đầu, độ khó dồn vào boss: màn 20 Duelist thua 4/5, màn 30 Marksman thua 3/4, màn 40 Caster thua 1/2, màn 49 thua 2/3, boss cuối màn 50 thua cả 6 lần (0-2, mỗi trận ~50s). Chưa chỉnh cân bằng.
  - Plugin FMOD for Unity 2.03.15 đã cài (`Assets/Plugins/FMOD`), define `SW_FMOD` bật cho Standalone / Android / WebGL. Cài đặt FMOD: không dùng project nguồn, đường dẫn bank `FMODProject/Build` (Editor đọc thẳng `FMODProject/Build/Desktop`), bản build đọc `StreamingAssets` (Master, Master.strings, SW). **Mỗi lần build lại bank trong FMOD Studio: chạy menu Shadow Warrior > Âm thanh > Nối FMOD** (`Assets/Editor/FmodSetup.cs`) để chép bank mới sang StreamingAssets. `run.ps1` chép thêm `FMODProject/Build` vào bản sao test. Thử chơi màn 1-2 qua FMOD: bank nạp được, nhạc menu / trận / tiếng rừng và hơn 400 tiếng trong trận phát qua FMOD, errors=0 (log có dòng `[ShadowWarrior] FMOD ...`). Chưa nghe bằng tai: kiểm tra âm lượng và độ hợp tai thì m mở game nghe thử.

- **Cài đặt đồ họa có tác dụng thật (bản 3.19r)**
  - Quality preset trước đây chỉ đổi mức chất lượng của Unity (bóng đổ, LOD, lọc xiên...), game 2D không dùng mấy thứ đó nên gần như không đổi gì ngoài khử răng cưa ở High. Giờ preset đặt luôn độ phân giải vẽ: Low 1280x720, Medium 1600x900, High = độ phân giải màn hình (màn hình nhỏ hơn mức chọn thì dùng màn hình), cùng Effects và Background motion như cũ. Vẫn chỉnh riêng từng mục sau khi chọn preset được.
  - Frame limit: khi VSync bật, Unity bỏ qua giới hạn khung hình, nên trước đây chọn 30 / 60 / 120 không có tác dụng. Giờ VSync bật thì ô Frame limit hiện "VSync (monitor)", bấm vào là tắt VSync để giới hạn có tác dụng, bấm tiếp mới đổi mức.
  - Đo bằng chế độ test mới `gfxbench` (màn 23 trời mưa, bot đánh 6 giây mỗi mức, thời gian vẽ cảnh ở đúng độ phân giải của mức, lấy lần nhanh nhất): Low 0.25 ms (44 sprite), Medium 0.33 ms (89 sprite), High 0.79 ms (118 sprite, MSAA 2x). Low nhẹ hơn High khoảng 3 lần; riêng độ phân giải 720p so với 1080p đã giảm một nửa. Máy test mạnh nên mức nào cũng trên 1000 FPS; khác biệt chỉ thấy rõ trên laptop yếu. Ảnh `gfx_Low/Medium/High.png`: High có mưa, cánh hoa, nền trôi; Low nền đứng yên, không mưa.

- **Âm thanh lúc đánh nhau dày hơn + Home bố cục mới (bản 3.19s)**
  - Tham khảo cách các game đối kháng / hành động làm tiếng đòn (Mortal Kombat 1, Star Wars Jedi: Survivor, bài GDC "Fighting Legos", hướng dẫn FMOD): mỗi cú trúng ghép nhiều lớp (tiếng chát đầu đòn + thân đòn + lớp trầm "thịch" + lớp riêng theo vũ khí), mỗi lớp lệch cao độ / âm lượng ngẫu nhiên để không lần nào giống hệt; tiếng đòn mạnh thì nhạc và tiếng môi trường tự nhỏ đi một chút (sidechain) để đòn nổi lên; giới hạn số tiếng cùng lúc để đánh nhanh không bị rè.
  - FMOD (`FMODProject/Tools/build_sw.js`): bus mới `SFX/Impacts` mang Sidechain, nén Music (-20 dB) và Ambience (-22 dB) khi có tiếng đòn (attack 4 ms, release 260 ms). Event mới `hit_slash` (kiếm, đao, xích...) và `hit_pierce` (giáo, dao găm); `hit_heavy`, `hit_crit`, `hit_blunt`, `hit_taken`, `block`, `perfect`, `ko`, `boss_slam`, `boss_meteor` thêm lớp. Vung vũ khí có lớp tiếng vải. Tiếng đòn / vung: tối đa 5 tiếng cùng lúc, cách nhau tối thiểu 20 ms; bước chân / tiếp đất 3 tiếng, 40 ms. Lớp trầm do `FMODProject/Tools/make_sub.ps1` tự tổng hợp (sóng sin quét xuống, không dùng file ngoài). Bank build lại (164 event) và đã chép sang StreamingAssets.
  - Code: `Sfx.Hit` chọn tiếng theo loại vũ khí (giáo / dao găm = đâm, chuỳ / găng = đập, còn lại = chém), đòn mạnh của vũ khí lưỡi thêm tiếng chém nhỏ phía sau; quái vung vũ khí giờ ra tiếng đúng loại vũ khí của nó (`Sfx.EnemySwing`) thay vì một tiếng chung. Khi chưa có FMOD, đòn mạnh vẫn làm nhạc nhỏ đi ngắn (ducking bằng AudioSource).
  - Tự kiểm: bot chiến dịch màn 1-3 (cầm giáo) errors=0, log FMOD có `hit_slash` và các event mới. Chưa nghe bằng tai.
  - Home: tham khảo menu chính của 2XKO, Ghost of Tsushima và các bài phân tích menu game (menu tạo không khí bằng cảnh + nhân vật, đưa người chơi vào trận nhanh nhất, chia nhóm rõ ràng). Trước đây có hai nút đỏ ngang nhau (Play bên trái, Fight ở góc dưới phải che vách đá), sáu nút chức năng to bằng nhau xếp dọc. Giờ:
    - thanh trên: huy hiệu + Lv + EXP gọn ở góc trái; vàng + cài đặt góc phải;
    - cột trái: logo, thẻ "Next Duel" (tên đối thủ, chương, bóng đối thủ bên phải thẻ), nút **FIGHT** to duy nhất màu đỏ (vào thẳng trận kế tiếp), nút phụ **Game Modes** (Campaign / Survival / Training / Boss Rush - thay nút Play cũ);
    - thanh menu dưới: 5 ô vuông icon + chữ (Character, Backpack, Spell Tree, Gems, Shop), chấm đỏ báo điểm / cuộn phép giữ nguyên;
    - nửa phải để trống cho cảnh hoàng hôn và bóng kiếm sĩ; phủ tối nhẹ ở trái / trên / dưới cho chữ dễ đọc. Nền, icon, khung giữ nguyên bộ hình cũ.
  - Tự kiểm: `homecheck` mở / đóng đủ 6 bảng, chấm báo hiện "4", FIGHT vào đúng màn 7; `portraits` errors=0.  - Bản 3.19t: bỏ logo khỏi Home (logo vẫn ở màn tiêu đề lúc mở game). Chỗ đó thành "đường chương" kiểu bản đồ chặng của game hành động trên điện thoại: dòng "CAMPAIGN · CHAPTER n", tên chương to, 10 mốc hình thoi nối bằng đường (vàng = đã thắng, đỏ phát sáng = trận kế tiếp, xám = chưa mở, mốc cuối là đầu lâu boss), dưới là số màn đã thắng / sao / tên boss chương. Bấm vào khu này mở bảng chọn level. Dòng phụ trong thẻ Next Duel đổi thành gợi ý trận (boss / mini-boss / elite có chiêu / best of 3) vì tên chương đã ở trên. Tự kiểm: `homecheck` và `portraits` errors=0.
- **Thẻ chọn phép sau boss có hình + mô tả, bỏ nhảy (bản 3.19u)**
  - Bảng thắng boss lần đầu: 3 thẻ chọn cuộn phép giờ cao 270 px: hình phép to (104 px) góc trái trên, bên phải là tên (màu hệ), "Tier n · hệ", "Mana / CD"; nửa dưới là mô tả phép (cùng chữ ở Spell Tree / Shop); vạch màu hệ ở đáy. Nhiều dòng thưởng thì các dòng tự ép sát lại để bảng không vượt màn hình.
  - Bỏ nhảy hoàn toàn: Space / W / ↑ không còn tác dụng, không còn tư thế "Jump" khi lơ lửng, bỏ đòn Air Slash (chỉ đánh được trên không). Bị hất lên không thì chờ chạm đất mới đánh tiếp. Sửa chữ hướng dẫn: ô phím đầu trận, bảng MOVES lúc Pause, mẹo ở màn tiêu đề, gợi ý chiêu Elite (Ground Spikes: tránh ra xa; Leap Slam / dấu đỏ boss: ngồi + đỡ thấp).
  - Tự kiểm: `ui2` errors=0 (ảnh `ui2_boss_result.png`); bot chiến dịch thắng liền màn 1-22 không lỗi sau khi bỏ nhảy.
- **Dọn code thừa, test chạy câm (bản 3.19v)**
  - Xoá 11 hàm không còn chỗ nào gọi (`UIKit.SpriteBar`, `GameplayController.SliceBar`, `RewardCalculator.Calculate`, `GameManager.SellScroll` / `LevelFor`, `PlayerController.SpendMana`, `HomeScreen.ConfirmNewGame`, `UltimateSpells.DragonReturn`, `EnemyController.MoveBoss`, `PlayerProgress.ClearedCount`, `SpellController.RankAt`) và file `WeaponAnimOverride.cs` (không gắn vào scene / prefab nào).
  - Gỡ phần nhảy còn sót sau 3.19u: tư thế / khung "Jump" trong `FighterRig`, `RigDefs.JumpUp/JumpDown`, hiệu ứng nhảy + nghiêng / lộn trong `VisualMotion`, đòn Air Slash (`PlayerMove.AirSlash`), `GameConfig.playerJumpVelocity`.
  - Chú thích: bỏ nhãn phiên bản ("bản 3.19p: ...") và các đoạn kể "trước đây ..." đầu dòng; giữ nguyên phần giải thích code.
  - Code game (`Assets/Scripts`): 99 file / 26.678 dòng -> 98 file / 26.414 dòng (code 23.184 -> 22.964).
  - Test chạy câm: `SmokeDriver` tắt loa (AudioListener + FMOD MuteAllEvents) khi chạy bot; tiếng vẫn phát và ghi log như thường. Muốn nghe: `run.ps1 -sound`.
  - Tự kiểm: `homecheck` và `ui2` errors=0; bot chiến dịch màn 1-44 không lỗi (dừng ở màn 44 vì hết giờ chạy 25 phút).

- **Hiệu ứng hình + tiếng phép theo hệ (bản 3.19w)**
  - Tham khảo: hướng dẫn VFX của League of Legends (độ "ồn" của hiệu ứng tương xứng với sức mạnh đòn; giữ dễ nhìn), bài 80.lv về hình dạng / màu / chuyển động, nhịp 3 pha của hiệu ứng (gồng - nổ - tan, nổ mạnh nhất ở phần đầu), cách Path of Exile / Diablo cho mỗi hệ một "ngôn ngữ hình" riêng, hit-stop theo độ mạnh của Street Fighter V (đòn nhiều hit thì dừng ngắn hơn), siêu chiêu kiểu Street Fighter (màn tối lại + thu gần), rung màn hình kiểu "trauma" (GDC 2016), và cách ghép tiếng phép nhiều lớp (trầm + thân + cao + đuôi vang) trong các bài làm lại tiếng phép của Baldur's Gate 3 / gói RPG Magic.
  - `SpellFx.cs` (mới): mỗi phép thuộc 1 trong 10 hệ hình (lửa, băng, sét, bóng tối, ánh sáng, nước, đất, gió, độc, thép). Phép trúng thì nổ đúng kiểu hệ: lửa có tàn lửa bay lên + khói; băng có mảnh vỡ rơi + vòng băng; sét chớp trắng + tia điện ngắn; bóng tối hút vào trong; ánh sáng có cột sáng dọc; nước có giọt rơi + gợn sóng; đất có đá văng + bụi; gió có vệt ngang; độc có bọt nổi; thép có tia lửa. Mỗi lần nổ có lớp khói mờ để tan dần thay vì biến mất đột ngột.
  - Độ lớn theo sức mạnh: đòn yếu / nhiều hit thì hiệu ứng nhỏ, tiếng nhỏ; đòn mạnh (hệ số ≥ 0.8) mới có hit-stop (35-60 ms, theo bậc phép) và rung màn hình, tối đa 1 lần / 0.3 giây để phép nhiều hit không giật liên tục.
  - Lúc niệm phép (vòng phép dưới chân) có hạt sáng màu hệ tụ vào tay = pha "gồng" trước khi phép bung ra.
  - Phép tối thượng: màn hình tối lại theo màu hệ (0.7 giây) + camera thu gần thêm 5% về phía người chơi rồi trả lại (`DuelCamera.Punch`). Tắt "Screen shake" trong Settings thì không thu gần / không rung.
  - Rung màn hình (`CameraShake`) viết lại: độ rung = trauma² (mạnh lúc đầu, tắt êm), dùng nhiễu Perlin thay cho số ngẫu nhiên mỗi khung (không bị giật như lag), thêm xoay nhẹ tối đa 1.4°; cú rung yếu không cắt ngang cú đang mạnh.
  - Tiếng trúng theo hệ: 10 file `Resources/Audio/imp_<hệ>.wav` (tự tổng hợp trong `Assets/Editor/Audio/AudioGenImpacts.cs`, không dùng file ngoài). Mỗi tiếng 3 lớp: "thịch" trầm + thân tiếng đúng chất liệu (lửa phụt, pha lê vỡ, sét nổ + xẹt điện, tiếng hút ngược, chuông sáng, toé nước, đá rạn, gió vút, bọt sủi, keng kim loại) + lớp cao lách tách / rít, thêm đuôi vang ngắn. Trước đây phép trúng không có tiếng riêng. Đi qua nhóm mixer "Spells", lệch cao độ ±7% mỗi lần. Tạo lại: Sound Generator (tạo luôn cùng các tiếng khác) hoặc `-executeMethod AudioGen.BatchImpacts` (chỉ tạo tiếng trúng).
  - Tự kiểm (chạy câm): `spells` 31 phép errors=0, `ultimates` 11 chiêu errors=0 (có ảnh chụp), bot chiến dịch màn 1-6 thắng hết errors=0. Chưa nghe bằng tai và chưa xem chuyển động trực tiếp (ảnh chụp chỉ là 1 khung): m mở game thử vài phép rồi nói t chỉnh to / nhỏ / nhanh / chậm.
- **Sửa Iron Guard không đánh, ảnh đối thủ ở màn VS bị ngược, tắt tiếng mở / đóng Backpack (bản 3.19x)**
  - Iron Guard (khiên) đứng đẩy người chơi mà không ra đòn: `DuelManager` giữ hai thân người cách nhau tối thiểu 0.64 x (bề ngang người chơi + bề ngang địch) = 1.28, còn AI chỉ đánh khi khoảng cách < tầm x 0.85 = 1.45 x 0.85 = 1.23 -> không bao giờ đủ gần. Brawler (găng, tầm 1.1) cũng bị: đòn thường luôn hụt, chỉ còn đòn lao / vật trúng. Giờ AI coi "đã sát thân" là trong tầm (`DuelManager.MinSeparation`, `DuelBrain.HitReach`). Đo bằng mode test mới `guarddiag` (người chơi đứng yên / dồn góc phải / dồn góc trái / bấm đánh liên tục, mỗi kiểu 12 giây, màn 44): trước 0 đòn ở cả 4 kiểu, sau 7-10 đòn, có đòn quét ngã.
  - Màn VS đầu trận: chân dung đối thủ vẽ quay mặt sang phải nên đứng bên phải màn thì nhìn ra ngoài. Giờ lật gương ảnh (tên + dòng phụ giữ nguyên) như huy hiệu HUD vẫn làm. Soi đủ 20 ảnh (10 loại quái, 5 mini-boss, 5 boss): tất cả đều vẽ quay sang phải; sửa luôn chú thích sai trong `EnemyPortraits` ("nhìn sang trái"). Mode test mới `versus` chụp màn VS với từng ảnh.
  - Backpack: mở / đóng không còn tiếng "ui_open" / "ui_close" (các bảng khác giữ nguyên; tiếng bấm nút vẫn còn).
  - Tự kiểm: bot chiến dịch màn 1-21 (thua màn 10 boss 2 lần rồi thắng), errors=0; màn 21 Iron Guard: bot mất 1546 máu (Iron Guard giờ đánh thật), thắng 2-0 trong 159 giây. `versus` chụp đủ 20 màn VS, ảnh nào cũng nhìn sang trái, chữ không bị lật.
  - Bỏ luôn tiếng mở / đóng của Character, Spell Tree (kể cả nút Combo Notes), Gems, Shop. Còn giữ: Settings, hộp xác nhận, Forge, đăng nhập. `homecheck` errors=0, mở / đóng đủ 6 bảng; trong log chỉ còn 1 lần phát `ui_open` (lúc mở Settings).
