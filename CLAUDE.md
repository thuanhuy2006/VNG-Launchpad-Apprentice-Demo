# CLAUDE.md

Game giải đố chạy trên web, **tái hiện** lối chơi của *Maze Out! – Tap Puzzle* (Grand Games), có 5 màn khó dần.

- Luật chơi và phạm vi: `docs/superpowers/specs/2026-12-15-maze-out-design.md`. Đọc trước khi sửa gameplay.
- Việc cần làm: `docs/superpowers/plans/2026-12-15-maze-out.md`. Làm theo thứ tự task, tick checkbox khi xong.

## Yêu cầu của đề bài

1. **Cơ chế chính chơi được:** đúng luật của game đã chọn, có thắng, có thua, có nút chơi lại. Không cần đồ họa đẹp, khối màu đơn giản là đủ. Cảm giác điều khiển phải mượt.
2. **5 màn độ khó tăng dần:** màn 1 người mới chơi hiểu ngay, màn 5 phải suy nghĩ thật sự.
3. **Dữ liệu màn tách khỏi code:** mỗi màn là một file hoặc một bản ghi dữ liệu. Thêm màn thứ 6 thì không phải sửa code.
4. **Engine nào cũng được,** miễn người chấm chơi được.
5. **Điểm cộng:** công cụ tự kiểm một màn có giải được không, hoặc tìm số bước tối thiểu để giải.

## Ưu tiên

1. Game chơi được: mượt, không lỗi, đúng luật game mẫu.
2. **Công cụ sinh màn tự động, chỉnh được bằng toán và xác suất. Đây là phần trọng tâm.**
3. Công cụ kiểm tra màn giải được và số bước tối thiểu.

- Màn 1–4 tăng dần số mũi tên, màn 5 khó hẳn. Màn do công cụ sinh, người dùng chọn bàn cuối cùng.
- Cơ chế đã thêm theo yêu cầu: mũi tên đi chéo, cổng dịch chuyển một chiều. Cơ chế khác người dùng sẽ báo sau. **Không tự thêm.**

## Luật chơi cốt lõi

- Mũi tên là đường gấp khúc nằm trên các điểm lưới. Chạm vào thì nó trườn theo hướng đầu mũi tên, thân bám theo như con rắn.
- Ấn giữ thì hiện tia ngắm, **thả tay** mũi tên mới đi; trượt ngón ra xa rồi thả là huỷ. Tia không báo đúng hay sai.
- Đường thẳng từ đầu mũi tên ra mép bàn trống thì mũi tên thoát. Bị chặn thì nó nảy lại và mất 1 tim.
- Có mũi tên đi chéo. Đường ra chéo bị chặn khi đi qua điểm có mũi tên **hoặc cắt ngang một thân chéo**; lách qua khe giữa hai điểm thì không bị chặn.
- Cổng dịch chuyển chiếm một ô, đi một chiều: bay vào **cổng vào** đúng phía miệng thì ra ở **cổng ra**, bay tiếp theo hướng miệng cổng ra. Mọi phía khác của cổng, cả cổng ra, đều là vật cản. Cổng vào chéo chỉ nhận mũi tên chéo, cổng thẳng chỉ nhận mũi tên thẳng; cổng ra luôn thẳng. Nhiều cổng vào có thể chung một cổng ra.
- Mỗi cổng vào có số lần dùng; mũi tên thoát qua cổng thì trừ 1, nảy lại thì không trừ. Hết lượt thì cổng thành vật cản. Tia ngắm đi xuyên mũi tên nhưng đi theo cổng và dừng ở vật cản là cổng.
- Gỡ đúng liên tiếp, mỗi lần cách nhau dưới 2 giây, thì tính chuỗi (combo). Chỉ là hiệu ứng, không ảnh hưởng thắng thua.
- Thắng khi bàn trống. Thua khi hết 3 tim hoặc hết giờ.
- Với luật trên, gỡ mũi tên chỉ làm bàn trống thêm, nên màn giải được thì **không bao giờ đi vào ngõ cụt** và solver chỉ cần gỡ tham lam. Cổng không phá điều này: đường bay của mỗi mũi tên chỉ phụ thuộc vị trí cổng, nên mỗi cổng vào luôn được cùng những mũi tên dùng, theo thứ tự nào cũng vậy; đủ lượt thì giải được, thiếu thì không. Nếu thêm cơ chế mới, phải xét lại điều này.

## Công nghệ

- Unity **6000.7.0f1**, URP 2D, C#, uGUI + TextMeshPro, Input System, Unity Test Framework.
- Đích build: **Web**, màn hình dọc 1080×1920, đưa lên itch.io.
- Không dùng physics, không thêm package hay asset ngoài khi chưa hỏi.

## Cấu trúc

```
Assets/_Project/
  Scripts/Core/    MazeOut.Core   – luật chơi thuần C#, noEngineReferences
  Scripts/Game/    MazeOut.Game   – view, input, UI, âm thanh
  Tests/EditMode/  MazeOut.Tests
  Tests/Shared/    MazeOut.TestSupport – bàn nhỏ dùng chung cho test, viết gọn "4x3: 0 0 UR, 3 0 UU"
  Tests/PlayMode/  MazeOut.PlayTests – chạy bằng `unity command test run --mode playmode --async-tests true`
  Scripts/Editor/  MazeOut.Editor – công cụ sinh màn và kiểm tra màn; `MazeOut > Build Start Screen` dựng lại màn hình bắt đầu trong Main.unity
  Resources/Levels/  mỗi màn một file level_NN.json
  Scenes/Main.unity
  Prefabs/Arrow.prefab   màu, độ dày, đầu mũi tên, tia ngắm, tốc độ, hiệu ứng đúng/sai chỉnh tại đây
  Prefabs/SuccessBurst, BlockedBurst.prefab   tia và vòng sáng khi chọn đúng, chọn sai
  Prefabs/Portal.prefab, PortalLink.prefab   cổng (các lớp hình trắng trong Sprites/Portal, tô màu theo cặp) và đường nối mờ giữa cổng vào và cổng ra
  Scenes/Main.unity › Start Screen   màn hình bắt đầu (canvas riêng, StartScreen): tên game, nút Play, nút chọn màn; màu và nhịp chỉnh tại đây. Test tắt nó qua `StartScreen.ShowOnLaunch`
  Prefabs/FireworkBurst.prefab   một quả pháo hoa; số lượng, nhịp, cỡ, màu chỉnh ở Fireworks trong Main.unity
  Audio/           tiếng khi thoát, khi bị chặn, pháo nổ, nhạc thắng, tự tổng hợp; phát bởi Sfx trong Main.unity
  Fonts/GameFont.asset   font cho mọi chữ trong game, chỉ có ký tự ASCII vẽ sẵn; không dùng font mặc định của TextMeshPro
  Sprites/         biểu tượng và hình nền nút, tự vẽ, màu trắng để đổi màu trong Image
docs/              spec, kế hoạch, AI_LOG.md
```

- Luật chơi chỉ nằm trong `Core`. View hỏi `GameSession` rồi diễn hoạt, không tự quyết định đúng/sai.
- Sinh màn phải lặp lại được: cùng thông số và cùng seed cho ra cùng một bàn. Không dùng `UnityEngine.Random` hay `System.Random` trong `Core`, dùng `Rng` của dự án.
- Không viết cứng số màn ở bất cứ đâu. Game đọc mọi file trong `Resources/Levels/` theo thứ tự tên.
- Mũi tên thoát được xoá khỏi `Board` ngay khi chạm, không đợi animation xong.

## Định dạng màn chơi

Mỗi màn là một file JSON `Resources/Levels/level_NN.json`. Thêm file là thêm màn, không sửa code.

```json
{
    "width": 5, "height": 6,
    "timeSeconds": 180,
    "mechanics": [],
    "shape": [],
    "arrows": [ { "x": 0, "y": 0, "moves": "RRU" } ],
    "portals": [ { "x": 4, "y": 5, "mouth": "R", "entrances": [ { "x": 2, "y": 1, "mouth": "L", "uses": 1 } ] } ],
    "recipe": { "arrows": 5, "difficulty": 0, "complexity": 20, "seed": 2 }
}
```

- `x`, `y`: ô đuôi; gốc (0,0) ở góc dưới trái. `moves`: các bước từ đuôi tới đầu, bước cuối là hướng bay. `U D L R` = lên xuống trái phải; chéo: `Q` ↖ `E` ↗ `Z` ↙ `C` ↘.
- `shape`: hình của bàn, mỗi dòng một chuỗi từ trên xuống, `#` là ô, `.` là khoảng trống, ví dụ `["##.", "###"]`. Rỗng hoặc không có là cả bàn. Mũi tên chỉ nằm trên `#` nhưng bay qua `.` được.
- `mechanics`: tên cơ chế thêm, hiện có `"portals"`. Tên không nằm trong `Mechanics.Known` sẽ bị báo lỗi.
- `portals`: mỗi phần tử là một cổng ra (`mouth` thẳng `U D L R`) kèm các cổng vào dẫn tới nó (`mouth` thẳng hoặc chéo, `uses` ≥ 1). `mouth` là phía mở. Cần `"portals"` trong `mechanics`. Cổng không được nằm trên mũi tên.
- `recipe`: thông số đã sinh ra màn (gồm cả mũi tên vẽ tay trong `drawn`), để mở lại trong công cụ. Game không đọc phần này, màn làm tay không cần có.

Sinh màn: menu `MazeOut > Level Generator`. Tô hình bàn và vẽ sẵn mũi tên cũng ở đây. Kiểm tra màn: menu `MazeOut > Check Levels` (giải được, số chạm tối thiểu, xem lời giải, chỗ kẹt, xuất CSV, chọn được thư mục khác). Máy build thì gọi `-executeMethod MazeOut.Editor.LevelCheckCommand.Run`, mã thoát 1 là có màn hỏng.

Mọi file màn phải qua `LevelAssetsTests`: không chồng ô, không cắt chéo nhau, không tự chặn mình, giải được hết. Không sửa tay file màn mà không chạy lại test này.

## Lệnh

Đóng Unity Editor trước khi chạy test hoặc build bằng dòng lệnh, vì project bị khoá khi Editor đang mở.

```bash
unity test --mode EditMode                      # toàn bộ test
unity test --mode EditMode --filter BoardTests  # một nhóm
unity build --list-profiles                     # tên profile Web
unity build --profile <profile Web> -o Builds/Web
```

Khi Editor đang mở, điều khiển bằng `unity command` (package `com.unity.pipeline`). Chạy test bằng `unity command test run --mode editor`, biên dịch lại bằng `unity command script recompile`. Sau khi sửa script, kiểm tra console không còn lỗi rồi mới làm tiếp.

## Quy ước

- Viết test trước cho mọi thứ trong `Core`.
- Code, tên file, chữ trong game: tiếng Anh. Tài liệu và nhật ký: tiếng Việt.
- Luôn commit file `.meta` cùng asset. Không commit `Library/`, `Builds/`.
- Sửa scene/prefab qua Editor, không sửa YAML bằng tay.
- Hỏi trước khi push, deploy hoặc đổi repo.
- Không chép hình, âm thanh, logo hay bố cục màn của game gốc. Chỉ tái hiện cơ chế; hình và âm thanh tự tạo.

## Nhánh và commit

| Nhánh | Dùng cho |
|---|---|
| `main` | Bản ổn định để nộp. Chỉ merge từ `dev` khi người dùng đồng ý |
| `dev` | Nơi gộp mọi phần, luôn phải chạy được |
| `feat/ui` | Màn hình, HUD, nút, popup |
| `feat/algorithm` | `Core`: luật chơi, bộ giải, công cụ sinh màn, đo độ khó |
| `feat/assets` | Prefab, material, âm thanh, hiệu ứng, hình ảnh |

- **Xong mỗi task thì commit ngay**, không cần hỏi: test xanh, console không lỗi, một commit cho một việc.
- Trước khi làm: chọn nhánh đúng phần việc rồi `git merge dev` để lấy bản mới nhất. Việc đụng nhiều phần hoặc chỉ sửa tài liệu thì làm thẳng trên `dev`.
- Xong việc: merge vào `dev` bằng `git merge --no-ff`, rồi chạy lại toàn bộ test trên `dev`.
- `Main.unity` và file prefab rất khó gộp khi xung đột. Mỗi lúc chỉ một nhánh được sửa chúng, và merge vào `dev` trước khi nhánh khác đụng tới.
- Lưu scene và thoát Play mode trước khi đổi nhánh.

## Nhật ký dùng AI (bắt buộc nộp)

Xong mỗi task, thêm tối đa một dòng vào `docs/AI_LOG.md` theo mẫu đề bài:

`| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |`

- Cột cuối chỉ ghi lỗi và chỉnh sửa **có thật**. Không có thì ghi "Không". Không bịa, và hỏi người dùng nếu họ tự sửa.
- Cả file giữ trong 5–15 dòng, gộp dòng khi cần.
