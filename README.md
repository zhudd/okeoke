# OkeOke.Net 3.0

[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-red.svg)](LICENSE)

[English](#english) | [中文](#中文)

---

<a name="english"></a>
## English

**OkeOke.Net** is a Windows home Karaoke (KTV) song-ordering and media playback application featuring seamless multi-track/channel vocal–accompaniment switching, MP3+G (CDG) playback, multi-language UI, handwriting and virtual keyboard search, browser/mobile remote control, audio recording & mixing, and multi-display support.

### System Requirements

#### Software
- **Operating System**: Windows 7 / 8 / 10 / 11 (for MPlayer to open media paths containing non-ASCII characters, match the Windows system locale for non-Unicode programs to your library's filename language)
- **.NET Runtime**: Microsoft .NET Framework 4.8 (no .NET 3.5 dependency)
- **Building from Source**: Visual Studio 2022 / MSBuild (`x86` target platform) — open [OkeOke.sln](OkeOke.sln) and build

#### Hardware
- Any standard Windows PC with a sound card and DirectX 9.0+ capable graphics card
- For a full home karaoke setup, a hardware mixer is recommended; to use the recording feature, route the mixer/amplifier output back into the PC's audio input
- For solo practice, a PC with headphones and a microphone also works (vocals can be mixed with the accompaniment track afterward)

### Getting Started

On first launch, if no configuration file or song database exists, OkeOke.Net automatically creates default settings (`Data\settings.xml`) and an empty database (`Data\MyOkeDB.sdf`).

In **Settings**, you can switch between **11 UI languages** (`en`, `zh-Hans`, `zh-HANT`, `ja-JP`, `ko-KR`, `es-MX`, `id-ID`, `ru-RU`, `sv-SE`, `th-TH`, `vi-VN`) and **7 color themes** (`BlueDefault`, `ExpressionDark`, `RainierOrange`, `RainierPurple`, `RainierRadialBlue`, `BubbleCreme`, `TwilightBlue`).

### Features & Usage Guide

#### 1. Importing Songs & Media Files
1. Open **Add KTV** from the menu or Database Manager.
2. Select one or more folders containing KTV files (optionally including subfolders), or switch to the **Selected Files** tab to import individual files.
3. Configure import options as needed (ignore existing files, add files not in MasterDB, delay media detail probing, default vocal/accompaniment track or channel & language, and importer plugins).
4. Click **Start** to scan and import. For large libraries, you can stop early and try out the songs already imported.
5. Home videos and movies can be imported similarly via **Add Media Files**.

#### 2. Searching & Ordering Songs
- Type song/singer keywords or pinyin/initials into the search box for real-time filtering.
- Double-click a result to add it to the playlist, or hold `Ctrl` / `Shift` to multi-select and batch-add.
- Enter `*` to match all songs in the database (displays the first 30 results by default; click **Show All** to load all matches).
- Supports three match modes — **Match Whole String**, **Match From Start (default)**, and **Match Any Substring** — plus wildcards `?`, `*`, and quotes `"`.
- Filter by language, word count, song type, singer category, or custom tags; also supports built-in **Handwriting Recognition** and an on-screen **Virtual Keyboard** (`QWER`, `ABCD`, Zhuyin/Taiwan `QWER`, and Vietnamese `QWER` layouts).
- Right-click any search result to apply user tags or open **Details** to edit song/singer metadata.

#### 3. Playback & Audio Track Switching
- **Seamless Original / Accompaniment Switching**: Supports dual audio tracks (MKV/VOB), Left/Right stereo channels (VCD/MPG), and vocal-removal mode, with an optional guide-vocal volume slider during karaoke playback.
- **MP3+G / CDG Support**: Plays `.mp3 + .cdg` pairs and `.zip`-packaged MP3+G karaoke files directly.
- **Audio Effects & Pitch**: Built-in 10-band EQ, pitch shifting, and 5.1 audio options.
- **Playlist Management**: Move to top, move up/down, delete, lock/unlock, save, and load playlists; automatically saves progress on exit and resumes on next launch.
- **Standalone Player**: `OkeOke.ZMPlayer.exe` can also be run standalone as a media player.

#### 4. Remote Control

- **IR Remote & Shortcuts**: Customize remote and keyboard mappings under **Application Settings → Remote & Shortcut → Configure Shortcut**.
- **Web Remote (Browser / Mobile)**: Built-in HTTP server lets any phone, tablet, or computer on the same LAN search songs, manage the playlist, and adjust volume:
  1. Ensure both devices are on the same local network (e.g., home Wi-Fi).
  2. Open `http://<PC-name-or-IP>:8080` in a browser (default port `8080`, configurable in Settings).
  3. If unreachable, verify connectivity with `ping` and allow the configured TCP port through Windows Firewall.
- **Air Remote & Stream Play**:
  - **Air Remote**: Control one `OkeOke.Net.exe` instance (server) from another PC running `OkeOke.Net.exe` (client) with full UI control.
  - **Stream Play**: Stream media from one computer's library to another computer connected to a TV or projector.

#### 5. Recording & Mixing
1. Set a **Recording Folder** in Application Settings.
2. Click the **Record** button on the control bar to enable auto-recording; recording starts automatically when the next song plays.
3. When the song finishes, the recorded MP3 is saved and added under **My Performance**.
4. For microphone-only recordings, right-click the track in **My Performance** and choose **Mix with accompaniment audio** to apply effects and save a mixed track (the original recording is preserved as `*_0.mp3`).

#### 6. Database Management & Tags
- Open **Manage Database** to browse, search, and edit `Data\MyOkeDB.sdf` (unencrypted SQL Server Compact 3.5 database).
- Includes tools to **Find & Delete Duplicate Songs** and **Clean Up Missing Files** (disk deletion is permanent — review before confirming).
- Supports multiple users with per-user tags, plus an optional **Administrator Password** to lock settings and database edits.

#### 7. Handwriting Recognition
- On Windows 7 / 8 / 10 / 11, ensure the Windows **Handwriting** language feature is installed for your desired language(s) to use handwriting input directly in the search box.

### Acknowledgements

See [OkeOke.Net/Resources/Acknowledgement.htm](OkeOke.Net/Resources/Acknowledgement.htm) for the full list of open-source projects, tools, and contributors.

### License

Licensed under the **MIT + No Capture License (MITNC-1.1)** (`SPDX-License-Identifier: LicenseRef-MITNC-1.1`). See [LICENSE](LICENSE) for full terms. Third-party libraries (such as `WPF.Themes` and MPlayer) retain their respective licenses.

---

<a name="中文"></a>
## 中文

OkeOke.Net 是一款适用于 Windows 平台的家庭卡拉 OK（KTV）点歌与媒体播放软件，支持多音轨/声道无缝原伴唱切换、MP3+G（CDG）、多语言界面、手写与虚拟键盘点歌、浏览器/手机远程点歌、录音混音以及多屏输出等功能。

### 系统配置要求

#### 软件环境
- **操作系统**：Windows 7 / 8 / 10 / 11（建议系统非 Unicode 区域设置与曲库文件名语言一致，以支持 MPlayer 正确打开中文路径媒体文件）
- **.NET 运行环境**：Microsoft .NET Framework 4.8（不再依赖 .NET 3.5）
- **开发编译**：Visual Studio 2022 / MSBuild（`x86` 目标平台），打开 [OkeOke.sln](OkeOke.sln) 编译即可

#### 硬件环境
- 普通配备声卡与 DirectX 9.0 及以上显卡的 PC 即可流畅运行
- 若接入家庭音响系统，建议配合调音台（Mixer）使用；如需使用录音功能，请将调音台或功放的输出接回电脑的音频输入端
- 个人试唱也可直接使用电脑 + 耳机 + 麦克风进行录音和后期混音

### 快速开始

首次启动程序时，如果尚未存在配置文件或歌曲数据库，程序会自动生成默认配置文件 `Data\settings.xml` 与空数据库 `Data\MyOkeDB.sdf`。

可在设置中切换 **11 种界面语言**（简体中文、繁体中文、English、日本語、한국어、Español、Bahasa Indonesia、Русский、Svenska、ไทย、Tiếng Việt）以及 **7 种界面主题**（`BlueDefault`、`ExpressionDark`、`RainierOrange`、`RainierPurple`、`RainierRadialBlue`、`BubbleCreme`、`TwilightBlue`）。

### 主要功能使用指南

#### 1. 添加歌曲与影音文件
1. 点击工具栏中的 **添加 KTV**（或数据库管理中的导入功能）。
2. 选择包含 KTV 歌曲的文件夹（可勾选包含子目录）或切换到 **选择文件** 标签页添加单个文件。
3. 按需配置导入选项（忽略已存在文件、导入主库中未收录文件、延迟读取媒体详情、默认原伴唱音轨/声道与语言、以及第三方曲库导入插件）。
4. 点击 **开始** 扫描导入；歌曲较多时可随时点击停止并先试用已导入的曲目。
5. 添加家庭视频或电影等普通媒体文件时，可在菜单中选择 **添加媒体文件**。

#### 2. 点歌与搜索
- 在搜索框中输入歌名/歌手关键词或拼音首字母，列表会实时显示匹配结果。
- 双击曲目即可加入播放列表；也可按住 `Ctrl` / `Shift` 多选后批量添加。
- 输入 `*` 可匹配数据库中的全部曲目（默认显示前 30 条，点击“显示全部”可加载全部结果）。
- 搜索支持三种匹配模式：**全词匹配**、**前缀匹配（默认）**、**任意位置匹配**，并支持通配符 `?`、`*` 与引号 `"`。
- 可通过搜索栏上方的筛选条件按语种、字数、曲目类型、歌手分类或自定义标签筛选，也可使用内置 **手写识别** 或 **虚拟触摸键盘**（支持 `QWER`、`ABCD`、注音、越南语 4 种布局）点歌。
- 右键点击任意搜索结果可添加用户标签，或选择 **详细** 编辑歌曲/歌手信息。

#### 3. 播放与原伴唱切换
- **无缝原伴唱切换**：支持双音轨（如 MKV/VOB）、左右声道（VCD/MPG）及人声消除模式的原唱/伴奏切换，并支持设置伴唱时保留一定比例的原唱引导音量。
- **MP3+G / CDG 支持**：直接播放 `.mp3 + .cdg` 及 `.zip` 打包的 MP3+G 卡拉 OK 文件。
- **音效与升降调**：内置均衡器（EQ）、升降调（Pitch）及 5.1 声道选项。
- **播放列表管理**：支持置顶、上移、下移、删除、锁定/解锁、保存与读取播放列表；退出时自动保存进度，下次启动可续播。
- **独立播放器**：`OkeOke.ZMPlayer.exe` 也可作为独立媒体播放器单独使用。

#### 4. 遥控器与远程点歌
- **红外遥控器与快捷键**：支持常见多媒体遥控器，可在 **系统设置 → 遥控及快捷键 → 设置快捷键** 中自定义按键映射。
- **浏览器 / 手机远程控制（Web Remote）**：程序内置 HTTP 网页服务器，无需额外软件即可在同一局域网内通过手机/平板/电脑浏览器访问 `http://<电脑名或IP>:8080`（默认端口 `8080`，可在系统设置中修改）进行点歌和播放控制；如无法访问，请检查局域网 `ping` 连通性及 Windows 防火墙端口放行。
- **Air Remote 与 Stream Play**：支持用另一台运行 `OkeOke.Net.exe` 的电脑远程控制服务端，或通过网络将曲库串流至连接电视/投影仪的另一台电脑播放。

#### 5. 录音与混音
1. 在 **系统设置** 中指定录音文件保存目录。
2. 点击控制栏上的 **录音** 按钮开启自动录音，下一首歌曲开始播放时将自动录制。
3. 演唱结束后，程序会自动保存 MP3 录音文件并在 **我的表演** 中生成记录。
4. 若使用电脑麦克风仅录制了人声，可在 **我的表演** 中右键选择 **与伴奏混音**，调整音效和音量比例后保存混音成品（原始录音保留为 `*_0.mp3`）。

#### 6. 数据库管理与标签
- 点击 **管理数据库** 可查看、检索和编辑 `Data\MyOkeDB.sdf`（SQL Server Compact 3.5 格式，未加密）中的歌曲、歌手和媒体文件。
- 内置 **查找并删除重复歌曲** 与 **清理缺失文件曲目** 工具（删除磁盘文件不可恢复，操作前请确认）。
- 支持多用户体系（各用户标签独立），可启用 **管理员密码** 保护系统设置和数据库。

#### 7. 手写识别支持
- 在 Windows 7 / 8 / 10 / 11 上，确保系统已安装对应语言的“手写（Handwriting）”语言组件，即可在搜索框中直接启用手写输入。

### 致谢

本项目得益于众多开源项目、工具和用户的支持与贡献，完整致谢列表见 [OkeOke.Net/Resources/Acknowledgement.htm](OkeOke.Net/Resources/Acknowledgement.htm)。

### 许可证

本项目采用 **MIT + No Capture License (MITNC-1.1)**（`SPDX-License-Identifier: LicenseRef-MITNC-1.1`），详情请参阅根目录的 [LICENSE](LICENSE) 文件。第三方库（如 `WPF.Themes`、MPlayer 等）保留其原有许可证。
