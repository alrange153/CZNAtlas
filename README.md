# CZNAtlas

《卡厄思梦境》非官方桌面图鉴与卡组编辑器。使用 C# 和 WPF 编写，面向 Windows 10 / 11 x64，离线运行。

**仓库自带 4 名虚构角色、32 张示例牌和 3 件示例装备。** 不包含游戏客户端、原画、游戏数据表、个人存档或带有游戏资源的可执行文件。默认构建可以直接体验编辑流程。

## 编译和运行

需要 Windows PowerShell 5.1 与 .NET Framework 4.8。在项目根目录运行以下命令，无需下载第三方包。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\bin\CZNAtlas-Demo.exe
```

## 使用

1. 在图鉴左侧选角色，点击中间的缩略图切换卡牌。示例角色的第 5 张卡有五条灵光分支。
2. 在卡牌下方切换原卡与灵光，在右侧试选神闪。点击「对比效果」可同时查看各形态的说明。
3. 点击「创建卡组」，选择三名角色，分别选择装备和卡牌。「我的卡组」可编辑数量、替换单张卡、撤销或导入导出备份。
4. 使用 `Ctrl+F` 搜索卡牌，方向键切换卡牌，`Ctrl+Z` 撤销卡组修改。

示例版存档在 `%LOCALAPPDATA%\CZNAtlas-Demo`，自定义数据版在 `%LOCALAPPDATA%\CZNAtlas-Community`。切换自定义数据集前先导出备份。只导入与当前版本卡牌和装备 ID 匹配的 JSON。

## 使用自己的数据

参考 [数据说明](DATA.md) 和 [示例目录](sample/)。将有权使用的文件放入本地的 `local-data` 目录。执行下列命令会将数据嵌入本机生成的程序。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -DataDir .\local-data
.\bin\CZNAtlas.exe
```

## 测试与贡献

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

测试程序在 `bin` 中创建独立的临时存档，检查数据关联、三人组队、形态与词条、合并数量、装备存取、撤销和窗口加载。可传入 `-DataDir` 测试本地数据。

源码按功能放在 `src` 下，`Atlas.cs` 和 `Gallery.cs` 负责图鉴，`Team.cs` 和 `Decks.cs` 负责组队和存档，`Effects.cs` 负责词条。提交前请运行测试，并检查暂存区是否包含个人数据或第三方素材。

本工具仅展示静态规则和装备说明，尚未模拟战斗结算或校验记忆点数。与游戏开发商、发行商无隶属关系。游戏名称和第三方资源的权利归各自权利人所有。

## 许可证

本项目的原创代码、文档和虚构示例数据采用 [MIT 许可证](LICENSE)。该许可不涵盖游戏商标、原画或用户自行导入的第三方资源。
