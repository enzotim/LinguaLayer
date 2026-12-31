# LinguaLayer 0.4.1 · Learn English while using Windows

**[Download the Windows 11 x64 installer](https://github.com/enzotim/LinguaLayer/releases/download/v0.4.1/LinguaLayer-0.4.1-Setup-x64.exe)** · [Release notes and SHA-256](https://github.com/enzotim/LinguaLayer/releases/tag/v0.4.1)

**[直接下载 Windows 安装包](https://github.com/enzotim/LinguaLayer/releases/download/v0.4.1/LinguaLayer-0.4.1-Setup-x64.exe)** · 无需编译，也无需另装 Python。安装包未签名，Windows 可能显示未知发布者。

Run the installer and choose your hint language. The installer is unsigned. Compare the SHA-256 with the release notes before use. Exit any running copy via its tray menu before installing or upgrading. Dictionary mode works offline immediately. Click **Install model** for sentence translation. The first model installation needs internet access for translation libraries from PyPI and the selected model from Argos. No system Python is required. Uninstall through Windows Settings → Apps. User preferences, additional language downloads and dictionaries may remain on disk.

Leave the English interface in place. See a hint in your language beside a button or a line of web text. Press **Ctrl + Alt + Shift + L** to hide hints and try the task unaided.

| English | 日本語 | 한국어 | Español | العربية |
| --- | --- | --- | --- | --- |
| Settings | 設定 | 설정 | Configuración | الإعدادات |
| Display | ディスプレイ | 디스플레이 | Pantalla | العرض |
| Search | 検索 | 검색 | Buscar | بحث |

## Build from source (optional)

1. [Download the source ZIP](https://github.com/enzotim/LinguaLayer/archive/refs/heads/main.zip) and extract all files to a writable folder. For upgrades, exit the old tray app and use a **fresh folder**. Start.cmd compiles only when the executable is missing.
2. Double-click **Start.cmd**. The first run builds with the Windows .NET Framework 4.x C# compiler. Dictionary mode needs no Python or administrator rights.
3. Search by native language name, English name or region code. Choose **Apply**. To change it later, right-click the information icon in the system tray → **Language**. The selection is saved in %LOCALAPPDATA%/LinguaLayer/target.txt. The app does not change Windows display language.
4. Open **Example** from the tray, or try Settings → System → Display on English Windows. Double-click the tray icon to pause. Right-click → Exit to quit.

## What works for my language?

The picker lists non-English Windows cultures, additional locale tags and local dictionaries. Several regions may share one language. **A listed region does not guarantee translations.** The selection shows what is available before you apply it.

| Source | Coverage |
| --- | --- |
| Green · Dictionary | 380 unique Simplified Chinese entries and small 15-label starter lists for 49 other targets. Starter translations invite native-speaker review. |
| Green · Windows | Matches English and target-language resources for Windows Settings when both are installed in a compatible format. Counts vary by OS build. Related regions may share a resource pack. Partial packs and Store-only resources may be unavailable. |
| Blue · Optional local model | Translates eligible English controls and browser text. [49 model codes](models.txt) from the [Argos package index](https://github.com/argosopentech/argospm-index) include regional and script variants. Seven tested targets are zh, ja, ko, de, fr, es and ar. Other packages are experimental and may have incompatible tokenizers, formats or unavailable downloads. |

If Apply is disabled, add a dictionary, use **Windows languages** to check for [compatible Windows resources](https://learn.microsoft.com/windows-hardware/manufacture/desktop/available-language-packs-for-windows?view=windows-11), or install a model if offered. Restart after changing Windows resources. Missing translations leave the original English visible. The tray uses English, Simplified Chinese, Japanese or Korean independently of the hint language.

## Optional sentence translation

Only source builds require Python 3.14 x64 with the Windows py launcher. Installer users can skip this requirement. Choose **Install model** and confirm the download. When complete, choose Apply. You can also install from PowerShell in the app folder and restart the app. Example for three languages:

~~~powershell
py -3.14 setup_offline.py ja ko es
~~~

This creates a local runtime and downloads Python packages from PyPI and selected model data from Argos. The installer checks pinned SHA-256 hashes for the seven tested packages. Other packages have a printed digest only. It checks model loading before moving each new model into place. Use trusted packages only. Models can take hundreds of MB each. No model is bundled.

Try reading.html in Chrome. Hover over a translated item for a moment when there is no space for a label. Dense layouts, custom-drawn controls, images, very long passages and quick scrolling can cause missing or misplaced hints. Automatic translations may be wrong.

## Add your language

Create a UTF-8 file such as **words.fr-FR.txt** in the application folder. Use one English=translation pair per line, then restart. Any non-English language or region with a matching tag can contribute a dictionary, including languages without a model. Examples:

~~~text
Settings=Paramètres
Choose a topic that interests you.=Choisissez un sujet qui vous intéresse.
~~~

The region dictionary overrides the base language file (for example words.fr.txt) and starter entries. Simplified Chinese also reads words.txt. To review all local options, run the first two commands below. The last command tests one target. Exit code 0 means the basics passed, 2 indicates a model failure, 3 an unknown locale and 4 no available source.

~~~powershell
.\build.ps1
Start-Process .\LinguaLayer.exe -ArgumentList '--languages' -Wait
(Start-Process .\LinguaLayer.exe -ArgumentList '--test ja-JP' -Wait -PassThru).ExitCode
~~~

The language-report.tsv file is local. Please contribute corrected translations and reproducible layout issues without private screenshots.

## Privacy and scope

Windows UI Automation reads accessible control names and screen positions in the foreground application. No screenshots, browser extension or online translation endpoint. Translation cache stays in memory. Web pages can include private mail or messages. Pause or exit before sensitive tasks. Pausing clears cached translations, though work already in progress may briefly continue.

Chrome was tested on a local English page. Edge, Firefox and Brave share the browser path. Other apps mainly expose menu items and buttons. WeChat desktop is limited to dictionary lookup on selected controls and has not been verified. This prototype does not yet track vocabulary mastery or measure learning outcomes.

## 中文使用说明

英文原文始终保留。安装包用户直接安装。源码用户完整解压后双击 **Start.cmd**，首次启动选择提示语言，以后右击托盘图标 → **Language / 提示语言** 即可切换。浅绿来自词典或 Windows 设置资源，浅蓝来自离线模型。想翻译新句子，在选择器里点「安装离线模型」。安装需要联网，日常翻译在本机进行。按 **Ctrl + Alt + Shift + L** 可暂停或恢复提示。

地区列表不等于完整的翻译覆盖。未安装对应资源时可自行添加词典。欢迎母语使用者补充词条，并反馈关闭标注后能否独立完成相同操作。

## Packaging and credits

Source code is under the [MIT License](LICENSE). Windows language resources are read locally. Optional [CTranslate2](https://github.com/OpenNMT/CTranslate2), [SentencePiece](https://github.com/google/sentencepiece) and [Argos packages](https://github.com/argosopentech/argospm-index) retain their own licenses. See each downloaded model’s README and metadata for attribution. The original English–Chinese OPUS-MT model by Jörg Tiedemann and Santhosh Thottingal (2020), *OPUS-MT — Building open translation services for the World*, is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

The Windows installer bundles the official CPython 3.14.6 x64 embeddable distribution with its license (runtime/Scripts/LICENSE.txt) and a configured module search path. The installer uses Inno Setup by Jordan Russell and Martijn Laan. To build it from source use package.ps1 with Inno Setup 6 installed. Downloaded library and model files retain their respective licenses.
