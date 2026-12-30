# LinguaLayer · 英语陪伴

**把 Windows 换成英文后，还能顺手把事情办完。**

Keep English visible. See Chinese hints beside Windows controls and web text while you work. Experimental Windows desktop app for Chinese-speaking English learners.

第一次打开英文显示设置时，你可能只想尽快选好主屏幕。LinguaLayer 在原文旁放一个中文提示。下次再看到同一个按钮，你可以先试着读英文。

| 屏幕上的英文 | 旁边的提示 |
| --- | --- |
| Make this my main display | 设为主显示器 |
| Ease cursor movement between displays | 让指针更容易在屏幕间移动 |
| Choose a topic that interests you. | 选择一个你感兴趣的话题。 |

## 快速试用

1. 在 Windows 11 x64 下载源码 ZIP，完整解压到可写目录。需要系统自带的 .NET Framework 4.x 编译器。双击 **Start.cmd**，首次运行会在本机编译。无需管理员权限。
2. 右击托盘里的信息图标，选择「打开英文示例」。英文系统用户可以打开 Settings → System → Display。程序不修改系统语言。
3. 按 **Ctrl + Alt + Shift + L** 隐藏中文，试试能否自己找到上一项设置。再按一次恢复。退出请用托盘菜单。

浅绿色提示来自词典。在兼容的 Windows 版本上，如果同时装有英文和简体中文资源，程序会在内存里匹配设置项。匹配失败时仍可使用 words.txt。可在该文件末尾按 英文=中文 逐行添加，保存为 UTF-8 后重启程序。

## 可选的离线英译中

准备 Windows x64 的 Python 3.14，在解压目录运行以下命令。安装时需联网从 PyPI 下载依赖，从 Argos 下载英译中模型并校验 SHA-256。安装后从托盘退出并重新打开应用。

~~~powershell
py -3.14 setup_offline.py
~~~

用 Chrome 打开 reading.html，稍等片刻。浅蓝色提示是机器翻译，可能译错。空间不够时，把鼠标停在原文上试试。托盘菜单可关闭机翻。需要重新编译或自检时，可在 PowerShell 运行以下命令。退出码 0 表示基础检查通过，若检测到本地模型，还会翻译一个测试句。

~~~powershell
.\build.ps1
(Start-Process .\LinguaLayer.exe -ArgumentList '--test' -Wait -PassThru).ExitCode
~~~

## 覆盖范围与隐私

- 程序通过 Windows UI Automation 读取前台应用公开的控件名称和位置，显示可穿透的透明浮层。无需浏览器扩展。不会截屏或记录学习历史。翻译时不会把文字发送到在线服务。
- 浏览器路径支持 Chrome、Edge、Firefox 和 Brave。其中 Chrome 已用本地英文测试页验证。其他软件以菜单、按钮等控件为主。微信桌面版仅对部分界面控件查词，尚未验证实际覆盖率。
- 网页可能包含邮件和私人聊天。即使关闭机翻，词典仍需读取控件名称。敏感操作前请暂停或退出。暂停会清空翻译缓存，已经开始的本地处理可能仍会短暂运行。
- 目前不支持图片 OCR、所有自绘界面、自动判断掌握程度或跨设备同步。密集布局、缩放和快速滚动可能引起遮挡、错位或漏标。

## 参与测试

欢迎提交具体的漏标、错位或误译案例。请写明 Windows 版本、软件名称、缩放比例、原文和预期译文。不要上传含账号、姓名或聊天记录的截图。

我们特别想知道，一周后关闭标注，你还能否认出常用操作？这个学习效果还需要真实使用数据验证。

## License and credits

LinguaLayer source is provided under the [MIT License](LICENSE). Windows language resources are read locally and are not redistributed. The optional translator uses [CTranslate2](https://github.com/OpenNMT/CTranslate2), [SentencePiece](https://github.com/google/sentencepiece) and the [Argos English–Chinese 1.9 package](https://argos-net.com/v1/translate-en_zh-1_9.argosmodel). The original OPUS-MT model by Jörg Tiedemann and Santhosh Thottingal (2020), *OPUS-MT — Building open translation services for the World*, is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Third-party components retain their own licenses and are downloaded separately.
