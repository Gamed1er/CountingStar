# CountingStar — 參考資料與使用授權

最後更新：2026-12-12。新增或移除外部資料、字型、套件時，請一併更新這份文件。
這是整理，不是法律意見；上架前請再確認各授權的原文。

## 1. 會隨遊戲發佈的外部內容

| 名稱 | 用途 | 專案中的位置 | 授權 | 需要做的事 |
|---|---|---|---|---|
| [HYG Database v4.1](https://github.com/astronexus/HYG-Database)（astronexus） | 星星的位置、亮度、顏色、英文專名、拜耳／佛氏編號 | `Assets/Data/Stars/hyg_v41.bytes`、`star_names.txt` | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | 標註來源、附授權連結、註明有修改；衍生資料以相同授權分享 |
| [Stellarium Sky Cultures：Chinese](https://github.com/Stellarium/stellarium-skycultures/tree/master/chinese) | 中國星名與繁體中文翻譯 | `Assets/Data/Stars/star_names.txt` | CC BY-SA（原文沒有寫版本號） | 同上 |
| [Noto Sans TC Regular](https://github.com/notofonts/noto-cjk) 2.004（© 2014–2021 Adobe） | 遊戲內所有文字 | `Assets/Art/Font/` | [SIL OFL 1.1](https://openfontlicense.org/) | 隨遊戲附上著作權聲明與授權全文（`NotoSansTC-LICENSE.txt`）；不可單獨販售字型 |
| [Astronomy Engine](https://github.com/cosinekitty/astronomy) 2.1.19（© 2019–2023 Don Cross） | 計算太陽、月亮、行星的位置與亮度 | `Assets/ThirdParty/AstronomyEngine/` | MIT | 隨遊戲附上著作權聲明與授權全文（`LICENSE.txt`） |
| Liberation Sans | TextMeshPro 內建的預設字型 | `Assets/TextMesh Pro/Fonts/` | SIL OFL 1.1 | 同上（`LiberationSans - OFL.txt`） |

### 我們對資料做的修改
- `hyg_v41.bytes`：從 HYG 只取 HIP 編號、赤經、赤緯、視星等、B−V 與專名，去掉太陽，依亮度排序後轉成二進位。缺少 B−V 的星補 0.65。
- `star_names.txt`：合併 HYG 與 Stellarium。中國星名由英文星官名、繁中翻譯與編號組成（Three Stars IV → 參宿四），並統一部分異體字（葢 → 蓋、鈎 → 鉤）。

### 中國星空文化的貢獻者（依 Stellarium 的說明）
最初由 Karrie Berglund（Digitalis Education Solutions, Inc.）提供；Sun Shuwei 補上 200 多個星官與 3,000 多顆星；文字由 Stellarium 團隊改寫。

## 2. Unity 與套件

Unity 編輯器與執行環境適用 [Unity 服務條款](https://unity.com/legal)。下表依各套件隨附的 LICENSE 檔整理。

| 授權 | 套件 |
|---|---|
| [Unity Companion License](https://unity3d.com/legal/licenses/unity_companion_license) | URP 17.3.0、Input System 1.20.1、uGUI 2.0.0（含 TextMeshPro）、AI Navigation、Timeline、Test Framework |
| [Unity Package Distribution License](https://unity3d.com/legal/licenses/Unity_Package_Distribution_License) | Visual Scripting、Version Control（collab-proxy）、Multiplayer Center |
| MIT | JetBrains Rider Editor、Visual Studio Editor（只在編輯器使用） |
| Unity 服務條款 | AI Assistant 2.23.0-pre.1 |

部分套件另附第三方聲明（`Third Party Notices.md`，例如 URP），上架前要檢查是否有需要列出的項目。

## 3. 只供查閱，沒有放進專案
- [中西星名對照表](https://zh.wikipedia.org/wiki/中西星名對照表)、[List of proper names of stars](https://en.wikipedia.org/wiki/List_of_proper_names_of_stars)（Wikipedia）：了解星名，沒有複製內容。
- *Find The Needle*（Steam 5160800）、*Outer Wilds*：玩法靈感，沒有使用其素材。

## 4. 上架前待辦
- [ ] 在遊戲內加入製作名單／授權頁（可用下方文字）。
- [ ] 確認 CC BY-SA 的「相同方式分享」對本遊戲的影響。目前的做法是把資料放在獨立檔案，並以 CC BY-SA 提供這兩個資料檔。
- [ ] 向 Stellarium 確認中國星空文化的 CC BY-SA 版本。
- [ ] 檢查 Unity 套件的第三方聲明。

### 製作名單草稿
> Star data: HYG Database v4.1 by astronexus, CC BY-SA 4.0 (https://creativecommons.org/licenses/by-sa/4.0/), modified.
> Chinese star names: Stellarium Chinese sky culture (Karrie Berglund, Sun Shuwei and the Stellarium team), CC BY-SA, modified.
> Astronomy Engine © 2019–2023 Don Cross, MIT License.
> Fonts: Noto Sans TC © 2014–2021 Adobe; Liberation Sans. SIL Open Font License 1.1.
