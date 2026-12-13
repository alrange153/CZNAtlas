# 自定义数据

以 `sample` 中的三个文件为起点，复制到 `local-data`。所有文本文件使用 UTF-8。数据结构和启动检查分别见 [Models.cs](src/Models.cs) 与 [Validation.cs](src/Validation.cs)。

| 文件 | 格式 |
| --- | --- |
| catalog.json | 角色、卡牌、形态、神闪和适用规则 |
| gear.json | 装备数组，每项含 id、name、img、desc 和 slot。0 为武器，1 为防具，2 为饰品 |
| han.txt | 两行等长的字符，第一行繁体，第二行简体，按位置对应 |
| wiki.pack | 图片容器。无图片时可使用下方脚本打包空目录 |

## 数据关联

- 至少提供 3 名角色与 1 件装备。每个角色的 `main` 是 8 个核心卡 ID，`job` 指向 `baseClass`。属性可用 BLUE、GREEN、RED、ORANGE、PURPLE。
- `entries` 中每张牌的 `who` 是角色 ID，通用牌使用空字符串。`pos` 为 0 至 7 的核心卡序号，其他卡填 -1。每张牌至少有一个形态，首个形态的 ID 与卡牌 ID 一致，所有形态的 ID 全局唯一。
- 形态的 `tags` 和 `child` 是字符串数组。后者指向关联形态。`allow` 决定是否展示附加词条。`r` 为 `rules` 的零起始下标，每条规则是 `sparks` 中的 ID 数组。无词条时使用空数组。
- 词条的 `mode` 支持常规、突袭、多人、普通。普通灵光的 `g` 为 none，其他类型指向 `godnames`。神闪的 `cost` 为费用增减量。
- 角色头像使用 `face_character_角色ID`，卡牌和装备通过 `img` 指定文件名，均省略扩展名。未提供的图片留空。

## 制作图片容器

在仓库根目录运行以下命令。先将自制或已获授权的 PNG、JPEG 文件放入 `local-data\images`。同名文件会导致打包停止，已有目标文件不会被覆盖。

```powershell
New-Item -ItemType Directory -Force .\local-data\images
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\PackImages.ps1 -ImageDirectory .\local-data\images -OutputPath .\local-data\wiki.pack
```

文件起始为小端 Int32 图片数量。随后每条记录包含 .NET BinaryWriter 格式的 UTF-8 名称、Int32 字节长度和图片原始字节。请只在本地构建中使用私有资源。

