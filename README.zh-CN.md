# radioPod — 复古 iPod 风格的 Windows 全球网络电台

<p align="center"><strong>转动滚轮，把世界调到耳边。</strong><br>一台从千禧年音乐黄金年代寄来的桌面电台。</p>

**radioPod** 是一款适用于 Windows 10/11 的轻量、免安装网络电台播放器，灵感来自经典 iPod、iPod mini 和 iPod nano。用滚轮搜索全球在线广播，在桌面上收听音乐、探索不同国家的电台，查看实时歌名、歌手和专辑封面。播放器无需登录音乐账号，也不依赖内嵌网页。

[**下载 2.0 单 EXE 预览版**](dist/radioPod-2.0-single-exe-preview.zip) · [上一稳定版](dist/radioPod-Windows.zip) · [English](README.md) · [操作指南](#滚轮与按键)

<p align="center">
  <img src="docs/mini-zh.png" width="214" alt="银色 mini 的中文主菜单">
  <img src="docs/styles-zh.png" width="214" alt="按风格找台">
  <img src="docs/nano-zh.png" width="160" alt="正在收听 Groove Salad 的 nano">
</p>

<p align="center"><strong>63,029 条直播地址 · 233 个国家和地区 · 149 种语言 · 3 种复古机身</strong><br><sub>内置 Radio Browser 2026 年 12 月 16 日目录快照；直播地址数量不等于独立电台数量，实际可收听情况以电台为准。</sub></p>

## 2.0 源码预览

本次新增 Windows 原生 MediaPlayer 播放后端（可选 mpv、旧 WMP 兼容回退）、自动重连、基于 UUID 的在线目录更新、设置记忆、最近/常听电台、歌曲历史、自定义 URL、托盘及媒体键控制，以及 **环球漫游**（东京电台、纽约爵士、欧洲古典、90 年代金曲、当地深夜等）。同时增加 56 张原创音乐分类备用封面（28 类，每类两款配色）。详细使用和验收说明见 [开发交接文档](docs/world-roaming/HANDOFF.md)。

**[下载 2.0 单 EXE 预览版](dist/radioPod-2.0-single-exe-preview.zip)。** 解压后只有 `radioPod.exe`。电台目录、国家/语言索引、双语标签、56 张备用封面及第三方许可均内嵌；三套复古机身由代码绘制。原生播放不需旁置素材目录、浏览器、DLL 或外挂解码器，仍需 Windows 10/11 x64 的 .NET Framework 4.8 及系统媒体组件。可选 mpv 不随单文件版分发。收藏、设置和下载缓存属于可变数据，继续保存在 `%LOCALAPPDATA%\radioPod`，不会写入 EXE。

本包为预览版，不替换上一稳定版；Windows 播放与界面尚待实机验收。

## 原创风格封面

[查看全部 28 类封面设计](artwork/fallback-covers/README.md)。每类两款可编辑 SVG 配色，编译时内嵌 JPEG 缩略图，无需网页组件、额外解码依赖或联网生成。

## 功能亮点

| 功能 | 体验 |
| --- | --- |
| 🌍 全球网络电台 | 按国家、地区、语言、音乐风格或台名找台，离线也能浏览内置目录。 |
| 🎛️ 复古滚轮 | 经典 iPod、mini、nano 三种机身随时切换，兼顾鼠标和键盘操作。 |
| 🎵 实时曲目信息 | 电台提供曲目信息时显示歌名、歌手和匹配的专辑封面，缺失时播放页显示本地原创风格封面；浏览列表仍使用独立电台封面。 |
| 🔀 音乐探索 | 搜索、随机漫游、收藏与本地风格编辑，不必提前挑选歌单。 |
| 📌 桌面伴侣 | 支持窗口置顶与隐藏至系统托盘，工作时也能听电台。 |
| 💾 轻量免安装 | C# WinForms 原生 Windows 界面，无内嵌浏览器；需要 .NET Framework 4.8；原稳定版下载包依赖 Windows Media Player 旧版组件。 |
| 🌐 中英双语 | 支持简体中文和英文，切换不中断播放。 |

### A 面 · 2004 年，末班车靠窗的座位

书桌上有一摞空白刻录盘。最上面那张，蓝色记号笔写了四个字，**路上听的**。

白色耳机线又在外套口袋里打了结。等你解开它，窗外的唱片行已经熄了灯。晚上十一点四十七分，电台里响起一段没听过的贝斯。你赶上半段副歌，主持人报歌名的时候，公交车正好报站。

第二天晚上，你提前十分钟打开了收音机。

**radioPod** 把这段记忆装进了今天的 Windows 桌面。转一转滚轮，听听别处刚刚开始的清晨，或是一间还亮着灯的深夜直播室。每个电台都像一张专辑，有一幅根据直播地址在本地绘制的封面。忘了台名也没关系，你也许还记得那轮橘色的太阳，和它下面一排薄荷绿的波浪。

### B 面 · 给今晚挑一个台

1. 下载 [Windows 免安装版](dist/radioPod-Windows.zip)，解压后双击 **radioPod.exe**。程序未签名，面向装有 .NET Framework 4.8 和 Windows Media Player 旧版组件的 Windows 10 / 11 x64。
2. **第一次启动默认英文。右键机身，选择「简体中文」**。托盘图标的右键菜单也能切换。选一次就会记住，直到你主动改回 English。切换语言不中断播放，台名保留电台提供的原文。
3. 点「搜索电台」，输入 **Groove Salad**，选一个 MP3 版本。也可以打开「随机漫游」，让电台替你决定下一首。把鼠标停在被截短的台名上能看到全名。
4. 喜欢就按 **F**。右键选择「隐藏到托盘」，音乐会继续放。单击 Windows 通知区域里的小播放器，就能把它叫回来。右键菜单最下方的「退出」会模拟 iPod LCD 背光渐灭，短暂停留在黑屏，再彻底关闭播放器；Alt+F4 效果相同。

<p align="center">
  <img src="docs/ipod.png" width="256" alt="大屏 iPod">
  <img src="docs/dark.png" width="190" alt="深灰色 mini">
  <img src="docs/playing-zh.png" width="190" alt="中文播放页和电台封面">
</p>

### 那首歌，叫什么名字

下次公交车报站时，低头看一眼就好。电台发来曲目信息后，播放页会跟着换歌，显示歌名、歌手和封面。鼠标停在屏幕上可以查看完整曲目信息、台名、风格和音频格式。可以先试试 **Radio Paradise Main Mix 128k MP3** 或 **SomaFM Groove Salad**。

<p align="center">
  <img src="docs/playing-zh.png" width="214" alt="Radio Paradise 播放 Pulp 的 Spike Island，显示电台提供的专辑封面">
  <img src="docs/fallback.png" width="160" alt="SomaFM 播放 Klangstein 的 Oxident，显示电台原封面">
  <img src="docs/second.png" width="160" alt="同一首 Oxident 匹配到专辑封面后">
</p>

- 对 MP3 和 AAC 直播流，程序通过临时的本机回环连接转交音频，从同一条直播流读取 ICY 曲目信息。若转交失败，会尝试由系统播放器直接播放。曲名和更新时间取决于电台，有时只有节目名，或比声音稍有延迟。
- 换歌时先读取本地缓存。程序可识别 Radio Paradise 的专辑封面链接，其他情况下会尝试将歌手和歌名发给 [MusicBrainz](https://musicbrainz.org/)，再按发行版本编号从 [Cover Art Archive](https://coverartarchive.org/) 获取图片。同一首歌的不同发行版可能有不同封面。封面版权归原权利人所有。
- 最多缓存 64 张缩略图，保存在 `%LOCALAPPDATA%\radioPod\covers`。浏览列表保留独立电台封面；匹配失败时播放页显示本地原创风格封面。程序不使用麦克风，也不把音频上传给识曲服务。

### 从哪里播来，用什么语言

在主菜单选 **国家/地区**，可以按电台登记的所在地找台。选 **语言**，可以跨地区收听同一种语言。这里的语言指电台标注的播出语言，切换软件界面语言仍在右键菜单。继续往下滚动，就能找到搜索和收藏。

<p align="center">
  <img src="docs/countries-zh.png" width="200" alt="选择国家或地区">
  <img src="docs/languages-zh.png" width="200" alt="选择播出语言">
  <img src="docs/languages-stations.png" width="200" alt="中文电台列表">
</p>

目录涵盖 **233 个国家和地区、149 种语言**。分类按直播流数量从多到少排列，封面下方显示当前分类的条数。多语电台会出现在多个列表，资料缺失或无法识别的归到末尾的「未标注」。不同节目时段的实际语言可能变化。

### 滚轮与按键

| 想做什么 | 在机身上操作 | 键盘 |
| --- | --- | --- |
| 浏览 | 沿圆环拖动、滚动鼠标滚轮或点击列表 | ↑ ↓、Page Up / Page Down |
| 进入或选台 | 按中心键或点屏幕列表 | Enter 或 → |
| 返回 | 按 MENU 或点左上角 | Esc，列表里也可用 ← |
| 换台 | 按圆环左右键 | 播放页 ← → |
| 调音量 | 在播放页转动滚轮或点音量条 | 播放页 ↑ ↓ |
| 停播或重新接通 | 按圆环下方的播放／暂停键 | 空格或播放页 Enter |
| 收藏或更改分类 | 点星标或风格名称 | 播放页 F 或 G |

重新接通时会跟上直播进度。搜索框里，左右键、空格和退格用于编辑文字，上下键选择结果，Enter 收听。

### 三种机身，同一本收藏册

右键即可换款。**iPod** 屏幕最宽，**iPod mini** 有圆弧铝壳。首次启动默认使用纤细的 **iPod nano**。后两款的外形参考[苹果的第二代 mini 和初代 nano](https://support.apple.com/zh-cn/103823)，都保留了 radioPod 的彩色屏幕和电台封面。

拖动外壳就能移动窗口，也可以按住 Shift 左拖或用鼠标中键拖动。右键可选「始终置顶」和「深灰机身」。源码预览版会保存机身、位置、音量和上次电台，启动时恢复选中但不自动播放。

### 唱片内页

- **目录**　内置 2026 年 12 月 16 日的 [Radio Browser](https://www.radio-browser.info/) 快照，共 **63,029 条不同的直播地址**。同一个台的不同码率可能分列。32,708 条按标签、台名和地址推断了分类，30,321 条待标注。分类有误时可以按 G 修改。
- **联网**　浏览目录和绘制电台封面都能离线完成。选台后会连接电台运营方，部分地址使用明文 HTTP。电台可能停播、限制地区或需要其他解码器，连接失败时可以改选其他码率或 MP3 版本。节目内容归相应运营方所有。
- **本地文件**　语言写入 `%LOCALAPPDATA%\radioPod\language.txt`，收藏和分类写入同目录的 `library.tsv`。新目录还没有收藏文件时，程序会读取旧版 DialPod 的收藏，首次编辑后在新目录保存副本。
- **制作**　使用 C# WinForms、GDI+ 和 Windows 系统媒体组件，无内嵌浏览器，也不持续刷新动画。滚轮算法移植自 Tanner Villarete 的 [iPod.js](https://github.com/tvillarete/ipod-classic-js/tree/master/app/components/ClickWheel)，保留[原 MIT 许可](LICENSE.ipod-js)。本项目独立开发，与 Apple 无隶属关系。

### 构建与更新目录

在 Windows 上执行 `build.cmd` 得到单一 x64 EXE。执行 `python checks/verify_single_exe.py radioPod.exe --package dist/radioPod-2.0-single-exe-preview.zip` 核对内嵌资源并生成仅含该 EXE 的压缩包。

在 Windows x64 上运行仓库根目录的 `build.cmd`，脚本会调用 .NET Framework 编译器，把 `stations.gz` 和 `browse.gz` 嵌入程序。在可写的测试目录里运行 `radioPod.exe --smoke` 可静音检查界面和播放，约一分钟后自动退出。截图、独立测试配置和 `report.txt` 会保存在该目录。

源码预览中可从右键菜单在线更新目录，下次启动生效。若需重新制作内置目录，将 [Radio Browser API](https://docs.radio-browser.info/) 的 `/json/stations/search?hidebroken=true&order=clickcount&reverse=true&limit=90000` 返回值保存为 `stations.json`，用 Python 3 运行 `python catalog.py stations.json`，再重新构建。导入时保留非 HLS 的 MP3、AAC、AAC+ 和 WMA 流，并按解析后的网址去重。

目录脚本会调用 `browse.py` 生成国家和语言索引，两个压缩文件需要配套使用。若只想从同一份原始数据重建索引，运行 `python browse.py stations.json` 即可。`locales.tsv` 的双语名称来自 Intl.DisplayNames 和手工补译。

运行 `checks\check.cmd` 可离线检查曲名解析、切歌和音频数据完整性。加上 `online` 参数可额外测试在线专辑封面匹配。
