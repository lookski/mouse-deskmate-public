<p align="center">
  <img src="skins/runtime/soft-soot.png" width="144" alt="墨墨, 黑色小鼠">
  <img src="skins/runtime/soft-snow.png" width="144" alt="雪团, 白色小鼠">
  <img src="skins/runtime/soft-gold.png" width="144" alt="麦芽, 金白花小鼠">
</p>

# 小鼠同桌 / Mouse Deskmate

一只住在 Windows 桌角的小家鼠. 墨墨, 雪团和麦芽会陪你专注 25 分钟, 提醒你休息, 也能让你读一张关于小家鼠的图鉴卡. 不需要喂食或签到.

**v0.3.0** · Windows 10/11 · .NET Framework 4.8 · 单文件运行 · 离线使用

## 第一次使用

1. 从本项目 Releases 的 v0.3.0 页面下载 `MouseDeskmate-0.3.0.exe`. 不需要安装. 如果正在使用旧版, 请先从任务栏托盘退出旧版.
2. 双击程序. 小鼠出现在桌面右下角, 默认不会弹出主窗口. 单击小鼠可打开面板, 拖动可移动位置.
3. 选择 **外观**, 在浅色和深色桌面上预览, 确认后点 **应用外观**. 画风和毛色可以分别切换.
4. 开启鼠标穿透后, 用任务栏右下角的 `^` 找到小鼠托盘图标. 右键可以恢复点击, 移回右下角或退出.

这是未签名的预览版. 如果 Windows 提示发布者未知, 请确认来源并核对下方文件指纹, 或从源码自行编译. 不需要关闭任何系统安全功能.

```powershell
Get-FileHash .\MouseDeskmate-0.3.0.exe -Algorithm SHA256
```

发行程序 SHA-256: `1bac60f185a17c862bb4f9e5428b99a2b35b541739ed70c4ce4dfb106acd7cfb`

## 六种画风, 三种毛色

| 画风 | 墨墨 | 雪团 | 麦芽 |
| --- | :---: | :---: | :---: |
| 软线卡通 | <img src="skins/runtime/soft-soot.png" width="136" alt="软线黑鼠"> | <img src="skins/runtime/soft-snow.png" width="136" alt="软线白鼠"> | <img src="skins/runtime/soft-gold.png" width="136" alt="软线花鼠"> |
| 复古像素 | <img src="skins/runtime/pixel-soot.png" width="136" alt="像素黑鼠"> | <img src="skins/runtime/pixel-snow.png" width="136" alt="像素白鼠"> | <img src="skins/runtime/pixel-gold.png" width="136" alt="像素花鼠"> |
| 极简扁平 | <img src="skins/runtime/flat-soot.png" width="136" alt="扁平黑鼠"> | <img src="skins/runtime/flat-snow.png" width="136" alt="扁平白鼠"> | <img src="skins/runtime/flat-gold.png" width="136" alt="扁平花鼠"> |
| 纸雕拼贴 | <img src="skins/runtime/paper-soot.png" width="136" alt="纸雕黑鼠"> | <img src="skins/runtime/paper-snow.png" width="136" alt="纸雕白鼠"> | <img src="skins/runtime/paper-gold.png" width="136" alt="纸雕花鼠"> |
| 毛毡玩偶 | <img src="skins/runtime/felt-soot.png" width="136" alt="毛毡黑鼠"> | <img src="skins/runtime/felt-snow.png" width="136" alt="毛毡白鼠"> | <img src="skins/runtime/felt-gold.png" width="136" alt="毛毡花鼠"> |
| 双色印刷 | <img src="skins/runtime/print-soot.png" width="136" alt="印刷黑鼠"> | <img src="skins/runtime/print-snow.png" width="136" alt="印刷白鼠"> | <img src="skins/runtime/print-gold.png" width="136" alt="印刷花鼠"> |

## 专注与提醒

- **专注时钟**: 25 分钟专注, 5 分钟休息, 支持暂停和重置. 待机轻跳可以关闭.
- **待办与提醒**: 提醒栏填 `30` 表示 30 分钟后, `21:30` 表示下次当地时间 21:30, 留空则只保存待办. 可以选择完成或晚 10 分钟.
- **到期提示**: 小鼠下方显示到期数量. 系统通知是否显示取决于 Windows 设置. 程序退出期间不发提醒, 下次启动会核对到期事项.

## 本机数据

程序不联网, 不需要账号, 不记录键盘输入, 不自动设置开机启动. 设置和待办保存在 `%LOCALAPPDATA%\MouseDeskmate` 下的 `settings.xml` 和 `reminders.xml`. 如需迁移, 请先退出程序再备份该目录.

## 从源码构建

在配有 .NET Framework 4.8 和 x64 C# 编译器的 Windows 上, 解压完整源码包并在根目录打开 PowerShell:

```powershell
.\build.cmd
```

输出为 `dist\MouseDeskmate-0.3.0.exe`. 18 张 PNG 在编译时嵌入, 运行时只需 EXE. 如果目标已经存在, 可以改用 `.\build.cmd dist\MouseDeskmate-local.exe`. 不需要下载 NuGet 包. 发行指纹只对应提供的原版程序, 重新编译的文件指纹可能不同.

## 图鉴参考

- [Merck Veterinary Manual: Description and Physical Characteristics of Mice](https://www.merckvetmanual.com/all-other-pets/mice/description-and-physical-characteristics-of-mice)
- [RSPCA: Understanding Mouse Behaviour](https://www.rspca.org.uk/adviceandwelfare/pets/rodents/mice/behaviour)
- [NC3Rs: Mouse Handling](https://nc3rs.org.uk/3rs-resource-library/mouse-handling)
