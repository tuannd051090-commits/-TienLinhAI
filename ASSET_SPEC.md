# Tiểu Thanh Y • Đặc tả bàn giao tài nguyên v1

Dành cho ChatGPT và người thiết kế hình ảnh của Tiên Linh AI Desktop. Gói giao phải gồm các tệp PNG đúng kích thước và một tệp `animations.json`. Không gửi ảnh ghép có nhãn thay cho sprite sheet. Không cần sửa C#, SVG, XAML hoặc biên dịch khi thay tài nguyên.

## 1. Bàn giao nhanh

1. Tạo PNG RGBA trong suốt 720 × 840 px. Đặt điểm tiếp xúc trung tâm ở (360, 736). Lưu thành `sprites/idle_000.png`.
2. Sao chép `animations.starter.json` thành `animations.json` trong cùng thư mục nhân vật. Nếu chỉ nhận được tài liệu này, dùng nguyên JSON ở mục 4.
3. Khởi chạy `TienLinhAI.exe --preview` hoặc chọn **Xem trước hoạt ảnh** ở khay. Đường dẫn trong cửa sổ là nơi ứng dụng đang đọc. Kiểm tra cả hai nền, hai hướng nhìn, tốc độ 0,25× và 1×.
4. Mở rộng dần bằng các trạng thái đã có ảnh. Với đủ 23 sheet theo mục 5, chép `animations.full.json` thành `animations.json`. Không kích hoạt mẫu đầy đủ trước khi đủ ảnh.

## 2. Cấu trúc và tên

```text
assets/characters/thanh-y/
├── manifest.json             # metadata cũ của ứng dụng, giữ nguyên
├── animations.json           # tệp duy nhất kích hoạt gói mới
├── animations.schema.json    # JSON Schema 2020-12
├── animations.starter.json   # một PNG rời
├── animations.example.json   # ba cách đóng gói
├── animations.full.json      # 23 sheet theo bảng
├── sprites/
│   ├── idle_000.png
│   └── idle_001.png
├── sheets/
│   ├── idle.png
│   ├── walk.png
│   └── ...
└── atlases/
    └── emotes.png
```

- Bản portable ưu tiên thư mục `assets/characters/thanh-y` ngay cạnh EXE nếu thư mục tồn tại. Nếu không có, ứng dụng tìm thư mục cha chứa `TienLinhAI.sln` và dùng tài nguyên ở gốc dự án. Nếu cũng không có solution, tạo thư mục trên cạnh EXE. Khởi động lại nếu thay đổi vị trí gốc.
- Gói bàn giao chỉ cần các PNG được tham chiếu và `animations.json`. Đặt các thư mục ảnh trước, thay JSON cuối cùng. Các tệp mẫu không được tự động kích hoạt.
- Đường dẫn tương đối dùng dấu /, đúng một thư mục con trong ba thư mục trên. Không đường dẫn tuyệt đối, URL, ký tự .., liên kết, thư mục lồng hoặc dấu cách. Tên cơ sở 1–80 ký tự ASCII, bắt đầu bằng chữ thường hoặc chữ số, các ký tự tiếp theo có thể thêm _ và -. Đuôi .png viết thường. Quy ước PNG rời là tên trạng thái viết thường và số thứ tự từ 000. Thứ tự hiển thị theo JSON.
- Tên trạng thái phân biệt hoa thường. JSON UTF-8 chuẩn, không chú thích, không dấu phẩy thừa, không khóa trùng. Các trường số nguyên ghi dạng số nguyên thập phân. Không thêm trường ngoài schema, kể cả khóa $schema trong tệp hoạt ảnh.

## 3. Chuẩn hình ảnh, điểm neo và chuyển động

**Nhận diện.** Dùng cùng thiết kế Tiểu Thanh Y đã duyệt qua mọi frame. Tóc đen dài, mắt tím, tiên y trắng tím, trâm hoa, dải lụa và linh kiếm. Giữ tỷ lệ đầu, mắt, trang phục, hướng chiếu sáng và độ dày nét. Không nền, khung viền, chữ, watermark, tên frame hoặc lưới kẻ. Không vẽ ô caro giả trong suốt.

**Định dạng.** PNG tĩnh, RGBA 8 bit mỗi kênh (32 bit/pixel, PNG color type 6), alpha thẳng, khuyến nghị sRGB. Không dùng ảnh indexed, RGB thiếu alpha, APNG, JPEG hoặc WebP đổi đuôi. Pixel nền phải có alpha 0, mép khử răng cưa sạch trên cả nền sáng và tối. Ảnh tối đa 4096 × 4096 và 32 MiB mỗi tệp. Tổng diện tích các PNG nguồn khác nhau tối đa 64.000.000 pixel, kể cả ô trống, mọi biến thể và hiệu ứng. Manifest tối đa 1 MiB. Đây là giới hạn nạp, không đảm bảo mức RAM khi chạy. Ưu tiên atlas cắt gọn và dùng lại frame.

**Hệ tọa độ.** Canvas chuẩn 720 × 840, tỉ lệ 6:7, gốc trên trái. X tăng sang phải, Y tăng xuống dưới. Ở chiều cao mặc định 200 DIP, cả canvas rộng khoảng 171 DIP. Kích thước PNG tính bằng pixel, bỏ qua DPI nhúng. Chiều rộng và chiều cao trong JSON chỉ vùng ảnh nguồn, không dùng để phóng to ảnh nhỏ.

- Với ảnh nguyên khung, dùng `"anchor":[360,736]`. Đây là tâm đường chân đứng, cách đáy 104 px để chừa chỗ cho kiếm, mây, vạt áo. Tư thế ngồi căn theo bề mặt nâng đỡ. Giữ đủ khoảng trống cho tóc và vệt sáng. Nên giữ chi tiết quan trọng cách biên ít nhất 16 px.
- Với frame đã cắt bỏ nền thừa, anchor là tọa độ cục bộ bên trong vùng cắt, tính từ góc trên trái vùng đó. Nếu bỏ 90 px bên trái và 56 px bên trên của khung chuẩn, anchor mới bằng [270,680]. Giữ điểm neo trong vùng kể cả khi phải thêm khoảng trong suốt. Không lấy tọa độ trên cả atlas làm anchor.
- Renderer đặt góc trái frame tại (360 − anchorX, 736 − anchorY). Phải thỏa 0 ≤ anchorX ≤ width, 0 ≤ anchorY ≤ height, anchorX ≤ 360, anchorY ≤ 736, width − anchorX ≤ 360, height − anchorY ≤ 104. Khung nguyên 720 × 840 chỉ có một anchor phù hợp.
- `facing` là hướng gốc của hình. Khi hướng yêu cầu khác hướng gốc, renderer lật toàn khung quanh X = 360. Chỉ cần vẽ một hướng cho mỗi clip. Đừng đưa chữ vào ảnh. Không nhúng quãng đường đi bộ, đường nhảy hoặc độ rơi toàn màn hình vào PNG. Bộ di chuyển Desktop đã xử lý các tọa độ này.
- Ảnh là hình hoàn chỉnh gồm nhân vật, đồ mặc và hiệu ứng. Chưa ghép layer PNG tại runtime, chưa có neo xương bàn tay hoặc kiếm độc lập. Các neo trong manifest.json cũ không được đọc bởi renderer PNG. Vẽ cả kiếm vào Fly, mây vào Sleep và sen vào Meditation. Chế độ yên tĩnh không thể bóc hiệu ứng đã nằm trong pixel.

## 4. Animation Manifest

### Gói tối thiểu

```json
{
  "version": 1,
  "animations": {
    "Idle": {
      "fps": 1,
      "loop": true,
      "facing": "right",
      "frameCount": 1,
      "frames": [
        {
          "file": "sprites/idle_000.png",
          "width": 720,
          "height": 840,
          "anchor": [
            360,
            736
          ],
          "x": 0,
          "y": 0
        }
      ]
    }
  }
}
```

### Ví dụ kết hợp ba cách đóng gói

Mẫu này cần đúng ba ảnh. PNG rời `sprites/idle_000.png` có kích thước 720 × 840. Sheet `sheets/walk.png` trong **ví dụ này** có 8 frame, 4 cột, 2880 × 1680. Atlas `atlases/emotes.png` có kích thước 1140 × 780, chứa hai vùng cắt. Không dùng thông số Walk ví dụ cho mẫu 23 sheet ở mục 5.

```json
{
  "version": 1,
  "animations": {
    "Idle": {
      "fps": 1,
      "loop": true,
      "facing": "right",
      "frameCount": 1,
      "frames": [
        {
          "file": "sprites/idle_000.png",
          "width": 720,
          "height": 840,
          "anchor": [
            360,
            736
          ],
          "x": 0,
          "y": 0
        }
      ]
    },
    "Walk": {
      "fps": 12,
      "loop": true,
      "facing": "right",
      "frameCount": 8,
      "sheet": {
        "file": "sheets/walk.png",
        "columns": 4,
        "width": 720,
        "height": 840,
        "anchor": [
          360,
          736
        ]
      }
    },
    "Happy": {
      "fps": 8,
      "loop": false,
      "facing": "left",
      "frameCount": 2,
      "frames": [
        {
          "file": "atlases/emotes.png",
          "x": 0,
          "y": 0,
          "width": 540,
          "height": 760,
          "anchor": [
            270,
            680
          ]
        },
        {
          "file": "atlases/emotes.png",
          "x": 540,
          "y": 0,
          "width": 600,
          "height": 780,
          "anchor": [
            300,
            700
          ]
        }
      ]
    }
  }
}
```

- Mỗi clip có `fps` từ 1 đến 60, `loop` kiểu boolean, `facing` là `right` hoặc `left`, `frameCount` nguyên từ 1 đến 240. Phải có đúng một trong hai trường `sheet` hoặc `frames`.
- `sheet` là lưới ô đều, đọc trái sang phải rồi trên xuống dưới, không viền hoặc khoảng cách. Rộng ảnh = columns × width, cao ảnh = ceil(frameCount / columns) × height. Các ô thừa cuối hàng cuối để trong suốt. Một anchor chung cho mọi ô.
- `frames` là mảng dài đúng frameCount. Mỗi phần tử có file, x, y, width, height và anchor. Vùng cắt bắt đầu tại (x,y), rộng width và cao height. Vùng phải nằm trọn trong ảnh. PNG rời dùng x = y = 0. Atlas dùng nhiều vùng có thể khác kích thước trong cùng PNG. Được phép trộn nhiều PNG, lặp frame để giữ tư thế, dùng lại một atlas giữa nhiều clip. Không hỗ trợ vùng xoay, tự đọc TexturePacker JSON, plist hoặc thời lượng riêng từng frame.
- Frame đầu là 0. Chỉ số = floor(giây × fps), chia lấy dư theo frameCount khi lặp, hoặc giữ frame cuối khi không lặp. Logic Desktop quyết định thời điểm đổi trạng thái, có thể cắt ngắn clip. Nhấp **Từ đầu** trong công cụ xem trước để phát lại.
- Chỉ bắt buộc Idle. Với trang phục D và kiếm S, thứ tự tìm là `Pose@D-S`, `Pose`, `Idle@D-S`, `Idle`. Ví dụ `Fly@1-2` là Bích Thủy với Hồng Liên kiếm. D và S từ 0 đến 3 theo thứ tự danh sách costumes và artifacts trong manifest.json. Không có PNG riêng thì trang bị vẫn lưu nhưng hình dùng bản chung. Cửa sổ xem trước cho phép thử tất cả biến thể, không thay đổi trang bị thật.
- Khi dùng gói thiếu trạng thái, Idle có thể hiển thị khi di chuyển. Idle nên có nhịp chớp mắt riêng vì bộ hành vi không tự phát mọi trạng thái. Dùng xem trước để kiểm tra đủ 23 trạng thái.

## 5. Danh sách sản xuất cho mẫu đầy đủ

Bảng dưới là cấu hình chính xác của `animations.full.json`. Tất cả ảnh nằm trong sheets/, hướng gốc phải, ô 720 × 840 và neo [360,736]. Tổng 95 khung, 57.456.000 pixel nguồn. Có thể thay đổi số khung và nhịp bằng cách cập nhật JSON đồng bộ với hình ảnh. Nên bàn giao trước Idle, Walk, Fly, Sit, Meditation và Sleep.

| Trạng thái | PNG | Frame | Cột | Ảnh px | FPS | Lặp | Nội dung |
|---|---|---:|---:|---|---:|---|---|
| Idle | idle.png | 4 | 4 | 2880 × 840 | 5 | Có | Thở nhẹ, chớp mắt định kỳ |
| Blink | blink.png | 2 | 2 | 1440 × 840 | 12 | Không | Khép rồi mở mắt |
| Walk | walk.png | 6 | 3 | 2160 × 1680 | 10 | Có | Một chu kỳ bước chân |
| Run | run.png | 6 | 3 | 2160 × 1680 | 14 | Có | Chạy, tay áo bay |
| Jump | jump.png | 4 | 4 | 2880 × 840 | 9 | Không | Lấy đà, bật lên và co chân |
| Fall | fall.png | 2 | 2 | 1440 × 840 | 6 | Có | Tóc và lụa hất lên |
| Landing | landing.png | 3 | 3 | 2160 × 840 | 8 | Không | Chùng gối rồi đứng lại |
| Fly | fly.png | 6 | 3 | 2160 × 1680 | 10 | Có | Ngự kiếm, gồm cả kiếm và vệt sáng |
| Sit | sit.png | 4 | 4 | 2880 × 840 | 6 | Có | Ngồi, đung đưa chân |
| Climb | climb.png | 4 | 4 | 2880 × 840 | 8 | Có | Leo mép cửa sổ |
| Meditation | meditation.png | 4 | 4 | 2880 × 840 | 5 | Có | Đả tọa trên sen |
| Sleep | sleep.png | 4 | 4 | 2880 × 840 | 4 | Có | Ngủ trên mây |
| Magic | magic.png | 6 | 3 | 2160 × 1680 | 10 | Có | Thi pháp, cả hiệu ứng |
| Happy | happy.png | 4 | 4 | 2880 × 840 | 8 | Có | Vẫy tay và trái tim |
| Angry | angry.png | 3 | 3 | 2160 × 840 | 6 | Có | Phụng phịu |
| Sad | sad.png | 3 | 3 | 2160 × 840 | 5 | Có | Buồn |
| Thinking | thinking.png | 3 | 3 | 2160 × 840 | 5 | Có | Nghiêng đầu suy nghĩ |
| Talking | talking.png | 3 | 3 | 2160 × 840 | 8 | Có | Nói chuyện |
| Dragged | dragged.png | 3 | 3 | 2160 × 840 | 6 | Có | Đang bị kéo |
| Working | working.png | 4 | 4 | 2880 × 840 | 7 | Có | Làm việc |
| Celebration | celebration.png | 4 | 4 | 2880 × 840 | 8 | Có | Chúc mừng |
| Error | error.png | 3 | 3 | 2160 × 840 | 6 | Có | Gặp lỗi |
| Breakthrough | breakthrough.png | 10 | 5 | 3600 × 1680 | 2 | Không | Đả tọa, hội tụ, pháp trận, thiên lôi, phát sáng |

## 6. Kiểm tra và thay nóng

- EXE chính tự kiểm tra tên, kích thước byte và thời điểm sửa đổi mỗi giây trong thư mục được chọn. JSON mới chỉ được áp dụng sau khi đọc được trọn bộ. Nếu đang ghi file hoặc gặp lỗi, sửa theo thông báo xem trước rồi chọn **Tải lại**. Nút này cũng hữu ích nếu phần mềm sao chép bảo toàn thời gian và độ dài file.
- Khi JSON hỏng hoặc ảnh thiếu, giữ gói hợp lệ gần nhất trong phiên. Khi không có bản hợp lệ, dùng nhân vật tích hợp sẵn. Đổi tên hoặc gỡ animations.json sẽ quay về nhân vật tích hợp. Không thay manifest.json để đổi PNG.
- Mở **Xem trước hoạt ảnh** ở khay hoặc chạy riêng với cờ --preview. Xác nhận tên clip đang phát, số khung, FPS và vòng lặp. Nếu chọn Walk mà nhãn ghi Idle, kiểm tra tên và nội dung animations.json. Kiểm tra tóc, chân, kiếm ở biên, không lệch neo khi lật hướng và không bị viền trắng ở nền tối.
- Kiểm tra schema trước, sau đó kiểm tra bằng EXE. Schema không đối chiếu được kích thước PNG, số phần tử so với frameCount, tài nguyên trên đĩa, giới hạn tổng pixel hoặc các quan hệ hình học nêu trên.

## 7. JSON Schema đầy đủ

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "title": "Tiểu Thanh Y • Animation Manifest v1",
  "type": "object",
  "additionalProperties": false,
  "required": [
    "version",
    "animations"
  ],
  "properties": {
    "version": {
      "type": "integer",
      "const": 1
    },
    "animations": {
      "type": "object",
      "required": [
        "Idle"
      ],
      "additionalProperties": false,
      "patternProperties": {
        "^(Idle|Blink|Walk|Run|Jump|Fall|Landing|Fly|Sit|Climb|Meditation|Sleep|Magic|Happy|Angry|Sad|Thinking|Talking|Dragged|Working|Celebration|Error|Breakthrough)(@[0-3]-[0-3])?$": {
          "$ref": "#/$defs/clip"
        }
      }
    }
  },
  "$defs": {
    "clip": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "fps",
        "loop",
        "facing",
        "frameCount"
      ],
      "properties": {
        "fps": {
          "type": "number",
          "minimum": 1,
          "maximum": 60
        },
        "loop": {
          "type": "boolean"
        },
        "facing": {
          "enum": [
            "left",
            "right"
          ]
        },
        "frameCount": {
          "type": "integer",
          "minimum": 1,
          "maximum": 240
        },
        "sheet": {
          "type": "object",
          "additionalProperties": false,
          "required": [
            "file",
            "width",
            "height",
            "anchor",
            "columns"
          ],
          "properties": {
            "file": {
              "type": "string",
              "pattern": "^(sprites|sheets|atlases)/[a-z0-9][a-z0-9_-]{0,79}\\.png$"
            },
            "width": {
              "type": "integer",
              "minimum": 1,
              "maximum": 720
            },
            "height": {
              "type": "integer",
              "minimum": 1,
              "maximum": 840
            },
            "anchor": {
              "type": "array",
              "items": {
                "type": "integer",
                "minimum": 0,
                "maximum": 840
              },
              "minItems": 2,
              "maxItems": 2
            },
            "columns": {
              "type": "integer",
              "minimum": 1,
              "maximum": 240
            }
          }
        },
        "frames": {
          "type": "array",
          "minItems": 1,
          "maxItems": 240,
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": [
              "file",
              "width",
              "height",
              "anchor",
              "x",
              "y"
            ],
            "properties": {
              "file": {
                "type": "string",
                "pattern": "^(sprites|sheets|atlases)/[a-z0-9][a-z0-9_-]{0,79}\\.png$"
              },
              "width": {
                "type": "integer",
                "minimum": 1,
                "maximum": 720
              },
              "height": {
                "type": "integer",
                "minimum": 1,
                "maximum": 840
              },
              "anchor": {
                "type": "array",
                "items": {
                  "type": "integer",
                  "minimum": 0,
                  "maximum": 840
                },
                "minItems": 2,
                "maxItems": 2
              },
              "x": {
                "type": "integer",
                "minimum": 0,
                "maximum": 4095
              },
              "y": {
                "type": "integer",
                "minimum": 0,
                "maximum": 4095
              }
            }
          }
        }
      },
      "oneOf": [
        {
          "required": [
            "frames"
          ]
        },
        {
          "required": [
            "sheet"
          ]
        }
      ]
    }
  }
}
```
