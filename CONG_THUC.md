# Công thức chỉ số, sát thương, độ khó, phần thưởng (bản 3.12)

Bản 3.12 bỏ bảng số của GDD cũ, thay bằng công thức tự thiết kế (tham khảo nhiều game, xem mục 9) rồi cân bằng bằng bot chơi thử cả 50 màn. Tất cả lấy trực tiếp từ code hiện tại. Số nào nằm trong `Config/GameConfig.asset` thì chỉnh ở đó (mở trong Unity: Project > Resources > Config > GameConfig), không cần sửa code.
Làm tròn: `round` = làm tròn gần nhất.

---

## 1. Nhân vật

| Chỉ số | Công thức | Gốc | Mỗi điểm cộng |
|---|---|---|---|
| HP | `(100 + 10 × điểmHP + HP đồ) × statMult` | 100 | +10 |
| ATK | `(12 + 2 × điểmATK + ATK đồ) × statMult × (1 + %ATK)` | 12 | +2 |
| DEF | `(4 + 1 × điểmDEF + DEF đồ) × statMult` | 4 | +1 |
| Mana | `(50 + 5 × điểmMana) × statMult × maxManaMult` | 50 | +5 |

- `statMult` = 1, bộ Eclipse 2 món = 1.07, 5 món = 1.12. `maxManaMult` = 1.2 khi mặc 3 món bộ Sun. `%ATK` đến từ ngọc.
- Mỗi lần lên cấp: **+3 điểm chỉ số**. Cấp tối đa **60** (tổng 177 điểm). Reset điểm: 100 Gold.
- **EXP lên cấp** (từ cấp L lên L+1): `100 + 45 × (L-1) + (L-1)²`
  - Lv1→2: 100 · Lv10→11: 586 · Lv20→21: 1,316 · Lv30→31: 2,246 · Lv40→41: 3,376 · Lv50→51: 4,706 · Lv59→60: 6,074
  - Tổng từ 1 lên 60: **149,624 EXP**.
- **Mana** không tự hồi theo giây. Nhận theo % Mana tối đa:
  - đánh trúng: +7.5%;
  - bị đánh: +6%;
  - đỡ đòn: +3%.
  - Các mức trên nhân thêm hệ số mana của đồ (giày) và bộ Sun 4 món (x1.3).
- Ô phép: 2 ô, thắng màn 10 thêm ô 3, thắng màn 20 thêm ô 4.

## 2. Sát thương

**Công thức giáp (bản 3.12):** `sát thương = ATK² / (ATK + 2 × DEF)`. DEF bằng nửa ATK thì giảm một nửa sát thương, DEF bằng ATK giảm 2/3, DEF gấp 1.5 lần ATK giảm 75%. Càng chồng giáp càng ít lợi thêm, nhưng không bao giờ về 1 sát thương như kiểu `ATK − DEF` cũ.

| DEF / ATK | 0 | 0.1 | 0.25 | 0.5 | 1 | 1.5 |
|---|---|---|---|---|---|---|
| Sát thương còn | 100% | 83% | 67% | 50% | 33% | 25% |
| (cũ ATK − DEF) | 100% | 90% | 75% | 50% | 1 | 1 |

### Đòn đánh thường (người chơi → đối thủ)
```
gốc   = ATK² / (ATK + 2 × DEF đối thủ)        (tối thiểu 1)
sát thương = ceil(gốc × hệ số đòn × dmgScale vũ khí × các hệ số cộng thêm)
```
- **Hệ số đòn** của từng loại vũ khí, áp cho mỗi lần chém:
  - Dao găm: lần đầu 1.0, lần sau 0.6.
  - Găng: 0.45 ở 2 lần đầu, 0.55 ở các lần sau.
  - Vũ khí đánh 2 lần mỗi chiêu: 0.7 / 0.6.
- **dmgScale theo vũ khí**:

  | Vũ khí | dmgScale | Combo | Ghi chú |
  |---|---|---|---|
  | Kiếm | 1.00 | 3 | |
  | Dao găm | 0.60 | 4 | 2 lần/chiêu |
  | Thương | 1.06 | 3 | |
  | Odachi | 1.30 | 2 | phá thủ |
  | Gậy | 1.00 | 3 | 2 lần/chiêu, đánh 2 bên |
  | Liềm xích | 1.00 | 3 | x0.8 khi bị áp sát |
  | Găng | 0.72 | 5 | 2 lần/chiêu, quật x1.5 |
- **Hệ số cộng thêm** (nhân dồn):
  - đối thủ đang hở sau đòn: x1.2
  - chí mạng: x2
  - đánh Elite/Boss khi mặc bộ Eclipse 3 món: x1.1
  - đòn thứ 6 liên tiếp khi mặc bộ Nightfall 5 món: x1.4
  - hiệu ứng riêng của vũ khí huyền thoại: Execute, Momentum, Opener...
- Đối thủ đỡ được: chỉ nhận `gốc × 0.2` (Odachi: `× 0.4`).

### Đòn của đối thủ → người chơi
```
sát thương = max(1, round(ATK² / (ATK + 2 × DEF người chơi) × hệ số chiêu))      (ATK = công đối thủ)
```
- Đỡ đòn: chỉ nhận **30%** (bộ Iron 3 món: 25%). Iron Skin giảm thêm.

### Phép
```
thô = floor(ATK × hệ số phép × hệ số rank × spellDmgMult × (Arcane? 1.15) × (Elite/Boss & Eclipse3? 1.1))
sát thương = max(1, floor(thô² / (thô + 2 × DEF đối thủ × 0.5)))
```
- Phép xuyên một nửa DEF (DEF tính một nửa trong công thức).
- **Hệ số rank**: R1 x1.0 · R2 x1.3 · R3 x1.6.
- **Hồi chiêu theo rank**: R1 100% · R2 88% · R3 76%.
- **Mana theo rank**: R3 rẻ hơn 15%.
- R3 mở thêm hiệu ứng **Mastery**.
- `spellDmgMult` = 1.15 khi mặc bộ Sun 4 món.
- Giá cuộn phép đặt riêng từng phép trong `SpellData.cs`, ví dụ nhánh Attack: Slash Wave 400 · Quake 1,500 · Chain Lightning 5,200.
- **Bản 3.13 còn 38 phép** (28 thường + 10 tối thượng). Đã gỡ 8 phép trùng vai trò: Shadow Rain, Thunder Snare, Overdrive, Sanctuary, Mana Bloom, Radiant Burst, Time Rift, Phoenix Blessing. Save cũ đã học / còn cuộn các phép này được hoàn **giá cuộn × số rank (hoặc số cuộn)** bằng Gold.
- **Bản 3.14 thêm nhánh Nước** (42 phép: 31 thường + 11 tối thượng): Aqua Lance 1.5x · Mist Veil né 35% (R3: 45%), +6 Mana mỗi lần né · Flood 0.3x ATK/s trong 6s, chậm 30%, +4 Mana/s · Tsunami 2.4x, cuốn vào mép sân. Combo Electrocute (Nước + Sét: phép x1.5, choáng 0.8s), Flash Freeze (Nước → Băng: phép x1.3, đóng băng 1.5s).

## 3. Trang bị

### Ngân sách chỉ số theo bậc
| Bậc | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| ATK vũ khí (kiếm) | 10 | 24 | 42 | 65 | 95 |
| Tổng DEF cả bộ | 6 | 14 | 24 | 36 | 50 |
| Tổng HP cả bộ | 20 | 60 | 120 | 200 | 300 |
| Giá cả bộ | 1,200 | 4,500 | 8,500 | 12,500 | 17,500 |

- **Chia theo ô**:

  | Ô | Phần DEF / HP | Phần giá |
  |---|---|---|
  | Vũ khí | 0% | 30% |
  | Mũ | 20% | 15% |
  | Áo | 35% | 25% |
  | Quần | 25% | 18% |
  | Giày | 20% | 12% |
- **Hệ số ATK theo loại vũ khí** (so với kiếm): dao găm 0.5 · thương 1.0 · odachi 1.8 · gậy 0.95 · liềm xích 0.9 · găng 0.6. Vũ khí khác kiếm đắt hơn 20%.
- **Đồ huyền thoại**:
  - Giáp: chỉ số x0.85, giá x1.5, không có thưởng bộ.
  - Vũ khí: ATK x0.92, giá bằng 45% giá cả bộ cùng bậc.
- Bán lại: 50% giá.

### Rèn đồ (tối đa +10)
- **Chỉ số sau rèn**: `max(gốc + cấp, round(gốc × (1 + 0.07 × cấp)))`, tức +7% mỗi cấp và tối thiểu +1 mỗi cấp.
- **Giá rèn** từ cấp k lên k+1:
  ```
  round((60 + giá món × 0.12) × (1 + 0.55k) × (1 + 0.04k²) / 10) × 10
  ```
  Giá món tối thiểu tính là 200.
- **Tỉ lệ thành công** từ +0 đến +9: 100, 95, 90, 80, 70, 60, 50, 45, 40, 35 (%).
- **Thất bại**: dưới +5 giữ nguyên cấp; từ +5 đến +7 có 30% rớt 1 cấp; từ +8 chắc chắn rớt 1 cấp.

### Thưởng bộ (đếm số món cùng bộ đang mặc)
| Bộ | 2 món | 3 món | 4 món | 5 món |
|---|---|---|---|---|
| Iron | +20 HP | đỡ chỉ nhận 25% | Perfect block dài hơn (0.3s) | sau khi đỡ +30% đòn kế |
| Crimson | hút máu 3% | đòn kết hồi 4% HP | máu thấp: +15% ATK, hút 6% | 10 đòn liên tiếp hồi 8% |
| Nightfall | +10% tốc chạy | hồi đòn nhanh 8% | hạ địch: +20% tốc | +12% tốc, đòn thứ 6 x1.4 |
| Sun | hồi phép -10% | Mana tối đa x1.2 | Mana nhận x1.3, phép x1.15 | buff Sun |
| Eclipse | chỉ số x1.07 | +10% lên Elite/Boss | khiên khi máu thấp | chỉ số x1.12, hồi sinh 1 lần |

## 4. Đối thủ Campaign (Normal)

### Chỉ số gốc theo màn n (thay bảng 50 dòng của GDD cũ)
Đa thức bậc 2: tăng đều từng màn, không nhảy bậc giữa các chương, tăng nhanh dần về cuối (người chơi mạnh lên theo cả điểm chỉ số lẫn bậc đồ). Code: `Balance.cs`.
```
k = n − 1
HP gốc  = 45 + 9.5k + 0.30k²
ATK gốc = 10 + 1.85k + 0.012k²
DEF gốc = 3 + 0.85k
Cung thủ / Caster dùng: HP x0.75, ATK x0.9, DEF x0.5
```

### Đối thủ đấu tay đôi
```
HP  = round( round(HP gốc × hsLoại × hsElite × 2.75) × 3.0 × (1 + 0.018 × (n − 1)) × Dốc(n) × hsElite1v1 )
ATK = round( round(ATK gốc × hsLoại × hsElite) × 1.6 × (1 + 0.010 × (n − 1)) × DốcATK(n) × hsEliteAtk1v1 )
Dốc cuối game (chỉ Normal): t = (n − 20) / 30 (0 trước màn 20, 1 ở màn 50)
Dốc(n) = 1 + 0.18 t²   ·   DốcATK(n) = 1 + 0.08 t²      → màn 30 +2% / +1%, màn 40 +8% / +4%, màn 50 +18% / +8%
DEF = round(DEF gốc × hsLoại × hsElite)
```
- Mức tăng theo màn thay cho cách cũ "nhảy x1.2 mỗi khi sang chương mới" (màn 9 → 11 từng tăng 40% máu).
- **Dốc cuối game** (bản 3.12c): người chơi cuối game mạnh lên rất nhanh (gold, rèn, ngọc, phép rank 3), nên đối thủ từ màn 20 trâu / mạnh thêm dần theo bình phương. Các màn cuối buộc phải nâng đồ bằng gold và đánh kỹ.
- **hsLoại** (HP / ATK / DEF):

  | Loại | HP | ATK | DEF |
  |---|---|---|---|
  | Warrior | 1 | 1 | 1 |
  | Rusher | 0.8 | 1.1 | 0.8 |
  | Iron Guard | 1.3 | 0.9 | 1.3 |
  | Spearman | 1 | 1.05 | 1 |
  | Odachi Ronin | 1.15 | 1.12 | 1.1 |
  | Bo Monk | 1.05 | 0.9 | 1.15 |
  | Chain Reaper | 0.9 | 1 | 0.85 |
  | Brawler | 1.1 | 0.85 | 1 |
  | Caster | 0.7 | 1 | 0.5 |
- **Elite**:
  - HP x2.2, ATK x1.25, DEF x1.2.
  - Iron Guard Elite chỉ nhân HP x0.7 so với mức trên (vừa trâu, vừa đỡ nhiều).
  - Elite kiểu Armored: thêm DEF x1.12.
  - Khi đấu 1v1: HP nhân thêm x0.58, ATK nhân thêm x0.80.
- **Mini-boss** (Elite có tên riêng giữa chương): trên nền Elite nhân thêm HP x0.75, ATK x0.82, để luôn yếu hơn boss của chương.
- **Ví dụ Warrior thường**:

  | Màn | 1 | 5 | 9 | 11 | 19 | 25 | 31 | 39 | 41 | 49 |
  |---|---|---|---|---|---|---|---|---|---|---|
  | HP | 372 | 778 | 1,321 | 1,657 | 3,420 | 5,271 | 7,623 | 11,655 | 12,843 | 18,331 |
  | ATK | 16 | 30 | 45 | 53 | 89 | 121 | 158 | 216 | 231 | 298 |
  | DEF | 3 | 6 | 10 | 12 | 18 | 23 | 29 | 35 | 37 | 44 |

### Boss (màn 10, 20, 30, 40, 50)
Boss = **đối thủ chuẩn cùng màn × hệ số riêng của boss** (`Balance.BossHp / BossAtk`), cộng **giai đoạn cuồng nộ**:
```
HP  = HP gốc(n) × 2.75 × 3.0 × (1 + 0.018(n−1)) × hsHP boss
ATK = ATK gốc(n) × 1.6 × (1 + 0.010(n−1)) × hsATK boss
DEF = DEF gốc(n) × 1.35
Cuồng nộ (Duelist, Marksman, boss cuối): sang giai đoạn 2 (còn 50% máu, boss cuối 66%) công x1.15; giai đoạn 3 của boss cuối (còn 33%) công x1.22. Brute (boss nhập môn) và Caster (giai đoạn 2 đã thêm thiên thạch đôi + loạt cầu) không tăng công.
```
| Boss | hsHP | hsATK | Cuồng nộ | **HP** | **ATK** | DEF |
|---|---|---|---|---|---|---|
| Brute (màn 10) | 0.92 | 0.80 | không (boss nhập môn) | 1,366 | 39 | 15 |
| Duelist (20) | 0.95 | 0.82 | x1.15 | 3,511 | 76 | 26 |
| Marksman (30) | 2.30 | 1.50 | x1.15 | 16,882 | 230 | 38 |
| Caster (40) | 0.51 | 0.61 | không | 6,743 | 140 | 49 |
| Final (50) | 1.00 | 0.85 | x1.15 rồi x1.22 | 22,551 | 282 | 61 |

(HP / ATK đã gồm dốc cuối game. Caster để hệ số thấp vì chỉ cần +10% là boss này chặn hẳn cả bot giỏi.)
- **Kết quả bot vòng cuối (bản 3.12c, Normal, số lần thử tới khi thắng)**:

  | Bot | Brute | Duelist | Marksman | Caster | Boss cuối | Quái thường mất máu/hiệp |
  |---|---|---|---|---|---|---|
  | Trung bình, kiếm | 2 | 1 | 1 | 1 | 6 | 47% |
  | Người mới, kiếm | 2 | 1 | 1 | 1 | 1 (Elite màn 49: 10) | 78% |
  | Giỏi, kiếm | 1 | 1 | 10* | 1 | 1 | 22% |
  | Trung bình, dao găm | 1 | 10 | 6* | 1 | kẹt | 30% |

  \*Marksman đo ở mức x2.5 / x1.6; sau đó hạ còn x2.3 / x1.5, chưa chạy lại. Dao găm yếu hơn kiếm rõ rệt (công cấp 59: 187 so với ~250); đây là chuyện cân bằng vũ khí, chưa chỉnh.
- **Boss khó hơn bản cũ ở đâu**:
  - Cuồng nộ ở giai đoạn sau.
  - Công thức giáp mới làm đòn người chơi lên boss nhẹ hơn khoảng 10%.
  - Marksman (trước đây ai cũng hạ ngay lần đầu) trâu và mạnh hơn hẳn.
- Brute và Caster được hạ nhẹ sau khi bot người mới kẹt ở hai boss này qua nhiều lượt.
- **Kiểm thử (bản 3.12, đợt cuối)**: khoảng 20 lượt bot chơi đủ 50 màn. Biến thể: bot người mới / trung bình / giỏi; kiếm, dao găm, găng, thương, odachi, liềm xích; Normal / Hard / Hell. Số liệu từng lượt: `Tools/PlayTest/results`, tổng hợp bằng `Tools/PlayTest/aggregate.ps1`.
- **Mục tiêu đã chốt**:
  - Quái thường gần như không thua, nhưng mỗi hiệp mất 20-70% máu.
  - Boss thường phải thử 1-7 lần: người giỏi 1-3, người mới nhiều hơn.
  - Hard: mọi trận đều sát nút, mất 60-200% máu mỗi hiệp.
  - Hell: boss cuối là thử thách khó nhất game. Bot (kể cả bot giỏi) chưa hạ được boss này, nhưng bot không biết tiêu gold sau khi max cấp: còn ôm 576k gold chưa dùng để rèn / gắn ngọc. Đỉnh Hell đã hạ x1.8 → x1.7 sau lượt cuối; mức này chưa được bot chạy lại.
- Hệ số khác nhau theo độ khó cơ chế của từng boss:
  - Marksman đánh xa, dễ bị áp sát nên cần trâu hơn.
  - Caster có dịch chuyển, gọi lính và mưa thiên thạch nên máu thấp hơn.
- Mỗi trận đánh thắng 2 hiệp trong 3 (Best of 3), mỗi hiệp 150 giây.

## 5. Độ khó Hard / Hell

Hard mở khi thắng màn 50 Normal, Hell mở khi thắng màn 50 Hard. Lúc này nhân vật đã kẹt cấp 60, chỉ mạnh thêm nhờ rèn đồ / ngọc, nên Hard / Hell tăng chậm và nối tiếp nhau. Chỉ số **không** lấy theo màn tương ứng mà lấy **màn 50 Normal làm gốc**:
```
t = (màn − 1) / 49
f = Hard: 0.95 → 1.5 theo t   |   Hell: 1.4 → 1.7 theo t
HP gốc x f   ·   ATK gốc x f^0.7   ·   DEF gốc x √f
```
- Sau đó vẫn nhân các hệ số 1v1 theo màn như ở Normal.
- Boss = đối thủ chuẩn (đã nhân f) × hệ số boss, giống Normal.
- AI đọc đòn giỏi hơn: Hard +0.22, Hell +0.38.
- Elite chương 1 cũng có chiêu riêng.

## 6. Phần thưởng

### Thưởng một trận thắng 1v1 (bản 3.12)
```
Giá trị trận  W(n) = (6 + 0.35 × (n − 1)) × hsLoại
EXP  = (15 + 3 × (n − 1)) × W(n)
Gold = (6 + 1.5 × (n − 1)) × W(n)
hsLoại: thường 1 · Elite 1.8 · mini-boss 2.5 · boss 4
```
- **Lý do đổi**: cách cũ cộng dồn cả đội hình wave của màn nên thưởng giật cục. Màn 10 cho 687 Gold nhưng màn 11 chỉ 235, màn 1 chỉ 13. Tổng Gold thắng 50 màn giữ gần như cũ (~59,000).
- Ví dụ:

  | Màn | 1 | 5 (mini) | 9 | 11 | 25 (mini) | 41 | 49 |
  |---|---|---|---|---|---|---|---|
  | Gold | 36 | 222 | 158 | 200 | 1,512 | 1,320 | 1,778 |
  | EXP | 90 | 500 | 343 | 428 | 3,133 | 2,700 | 3,625 |

  | Boss | Brute | Duelist | Marksman | Caster | Final |
  |---|---|---|---|---|---|
  | Gold | 714 | 1,746 | 3,198 | 5,070 | 7,362 |
  | EXP | 1,537 | 3,643 | 6,589 | 10,375 | 15,001 |
- **Hard / Hell**: tính theo giá trị màn 50 rồi nhân hệ số: Hard 1.5 → 2.6, Hell 3.0 → 4.8 (tăng dần theo màn).
- **Hệ số theo kết quả trận**:

  | Kết quả | Hệ số |
  |---|---|
  | Thắng | x1 |
  | Thua, thắng được 1 hiệp | x0.25 |
  | Thua trắng | x0.1 |
- Chơi lại màn đã thắng: x0.5.

### Giá trị một quái trong Survival (giữ nguyên)
```
EXP  = (15 + 3 × (wave level − 1)) × hsThưởng
Gold = (6 + 1.5 × (wave level − 1)) × hsThưởng
```
- **hsThưởng theo loại quái**:

  | Loại | hsThưởng |
  |---|---|
  | Warrior | 1 |
  | Archer | 1.2 |
  | Rusher | 1.1 |
  | Iron Guard | 1.3 |
  | Caster | 1.5 |
  | Odachi Ronin | 1.3 |
  | Spearman, Monk, Brawler | 1.15 |
  | Chain Reaper | 1.25 |
  | Boss | 5 |
- Elite: hsThưởng x3.

### Sao (Normal)
- **Số sao**:
  - 1 sao khi thắng.
  - +1 sao nếu thắng 2-0.
  - +1 sao nếu thắng 2-0 và có hiệp Perfect hoặc còn ≥ 60% máu.
- Lần đầu đạt 3 sao: thưởng **20 + 8 × màn** Gold.
- Đủ số sao của chương thì mở rương sao.

### Rơi đồ
- Ngọc: thắng quái thường 8%, Elite 25%.
- Boss lần đầu: cuộn phép, đồ boss.

## 7. Survival
- Wave dùng cùng đường cong chỉ số ở mục 4, theo cấp chỉ số của wave. Đường cong tự tăng tiếp sau màn 50.
- Mỗi 10 wave có boss: `HP = HP gốc(10 × id) × 8.5`, `ATK = ATK gốc × 1.9`, `DEF = DEF gốc × 1.35`.
- Sau mỗi 5 vòng boss, chỉ số boss +25%. Cấp chỉ số vượt 50 thì boss mạnh thêm 4% mỗi cấp.
- Số quái mỗi wave: `min(2 + n/2, 14)`.
- Elite ở mỗi wave chia hết cho 5.

## 8. Muốn chỉnh ở đâu
| Muốn đổi | Chỗ sửa |
|---|---|
| Chỉ số gốc nhân vật, điểm mỗi cấp, giá reset | `GameConfig.asset`: baseHP/ATK/DEF/Mana, hpPerPoint..., statPointsPerLevel |
| Đường cong chỉ số quái theo màn | `Scripts/Core/Balance.cs`: MeleeHP / MeleeATK / MeleeDEF |
| Hệ số đối thủ 1v1 | `GameConfig.asset`: duelEnemyHpMult (3), duelEnemyAtkMult (1.6), duelChapterHpGrowth (0.18 mỗi 10 màn), duelChapterAtkGrowth (0.10), duelEliteHpMult (0.58), duelEliteAtkMult (0.80) |
| Boss | `Balance.cs`: BossHp, BossAtk, BossDef, EnrageAtk |
| Công thức giáp | `CombatMath.cs`: DefWeight (2) |
| Gold / EXP | `Balance.DuelWorth`, `Balance.KindMult`; `GameConfig.asset`: goldPerKillBase, goldPerKillPerLevel, expPerKillBase, expPerKillPerLevel, loseMultiplier, replayMultiplier |
| Hard / Hell | `Scripts/Core/Difficulty.cs` (`Scale`, `RewardMult`) |
| EXP lên cấp | `PlayerProgress.ExpToNext` |
| Trang bị, rèn | `ItemDatabase.cs` (bảng đầu file), `Forge.cs` |

Các mục `duelBossHpMult`, `duelBossAtkMult`, `duelFinalBossHpMult`, `duelBossChapter*` trong GameConfig không còn dùng từ bản 3.12 (boss tính trong `Balance.cs`).

## 9. Tham khảo khi thiết kế
- **Giáp giảm sát thương theo tỉ lệ** thay vì trừ thẳng. League of Legends nhân sát thương với `100 / (100 + giáp)`. Diablo III giảm theo `giáp / (giáp + 50 × cấp quái)`. Cả hai cho lợi ích giảm dần khi chồng giáp và không bao giờ chặn hết sát thương. Shadow Warrior dùng `ATK² / (ATK + 2·DEF)`: cùng ý tưởng nhưng tự co theo độ lớn ATK nên không cần hằng số theo cấp. Trong Pokémon, sát thương cũng tỉ lệ với Atk/Def chứ không trừ.
- **Chỉ số quái tăng nhanh dần** (đa thức bậc 2), giống đường cong máu quái của đa số game nhập vai và idle. Lý do: người chơi mạnh lên theo cả cấp lẫn bậc đồ.
- **Boss nhiều giai đoạn và cuồng nộ**: boss sang giai đoạn mới thì đánh mạnh và nhanh hơn, giống cơ chế "enrage" của boss World of Warcraft và giai đoạn 2 của boss Dark Souls. Boss đầu tiên (Brute) đóng vai trò dạy chơi nên không cuồng nộ.
- **Thưởng theo màn tăng mượt** và boss cho thưởng gấp 4 trận thường, để trận khó đáng công đánh.
- **EXP lên cấp bậc 2** `100 + 45(L−1) + (L−1)²`: đường cong vừa phải. Pokémon dùng bậc 3, RuneScape dùng hàm mũ.