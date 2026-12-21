# 骑马与砍杀 II：霸主 模组项目

这里收录可独立安装的《骑马与砍杀 II：霸主》单人模组。每个模组单独标明版本、游戏构建号和存档验证情况。点击模组名查看简体中文说明，点击 English 查看英文说明。两份说明都随安装包提供。

Each mod includes Simplified Chinese and English guides. Select **English** for features, installation and save precautions.

## 模组目录

**宗族分封 v0.3.0 · Windows Steam 实机测试通过（启动与读档）**

在霸主 v1.5.7.125802 中启用宗族分封后，游戏正常进入主菜单，两次载入已有存档均成功进入大地图。分封后存档重载、长期运行和卸载仍待验证。

<!-- mods:start -->
| 模组 | 功能 | 模组版本 | 游戏目标 | 旧档验证 | 安装包 |
| --- | --- | --- | --- | --- | --- |
| [宗族分封](Modules/DynastyBranches/README.md) · [English](Modules/DynastyBranches/README.en.md) | 分封亲属或同伴，自定义名称和旗帜，查看家族介绍与联姻资格 | v0.3.0 测试版 | 1.5.7.125802 | 旧档载入通过 | [下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/DynastyBranches-v0.3.0-bl1.5.7/DynastyBranches-v0.3.0-BL1.5.7.zip) |
| [军事情报](Modules/MilitaryIntel/README.md) · [English](Modules/MilitaryIntel/README.en.md) | 在百科中查阅各国兵力、军团、城镇城堡数据及人物位置 | v0.1.0 测试版 | 1.5.7.125802 | 待实测 | [下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/MilitaryIntel-v0.1.0-bl1.5.7/MilitaryIntel-v0.1.0-BL1.5.7.zip) |
<!-- mods:end -->

**首次使用请先复制存档。** 表中的下载链接指向已发布的安装包。宗族分封的启动器名称和依赖版本修复目前仅在源码中提供，尚未打入原版 v0.3.0 下载包。

## 安装

**能勾选但进游戏报错或崩溃？** 请先保留日志，参阅 [Windows 排查步骤与只读检查工具](Docs/Windows排查.md)。

1. 对照启动器中的游戏版本，下载表格里的 ZIP。GitHub 自动生成的 Source code 压缩包不含 DLL。
2. 退出游戏，将压缩包里的模组子目录复制到游戏的 `Modules` 下。保留其他模组和存档依赖。
3. 在单人启动器中启用模组。先用普通存档副本测试，另存新档并重新载入检查结果。

[所有发布记录](https://github.com/koro9/Bannerlord-Mods/releases) · [项目更新](CHANGELOG.md) · [存档分级与开发说明](Docs/开发与发布.md)

## 仓库结构

| 位置 | 用途 |
| --- | --- |
| [Modules](Modules) | 每个模组的源码、测试、清单、安装指南及更新记录 |
| [mods.json](mods.json) | 模组 ID、名称、版本、分类及依赖 |
| [compatibility.json](compatibility.json) | 各模组的游戏版本、存档验证情况、历史发布和校验值 |
| [Shared](Shared) | 共用编译配置，无需额外安装前置 DLL |
| [Build](Build) | 校验目录、编译、模拟测试和独立打包 |
| [GitHub Actions](https://github.com/koro9/Bannerlord-Mods/actions) | 自动构建与测试结果 |

在仓库根目录运行 `python3 Build/build.py` 构建全部模组，或运行 `python3 Build/build.py DynastyBranches` 只构建宗族分封。需要 Python 3.9+ 和 .NET 8 SDK。
