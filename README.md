# 骑马与砍杀 II：霸主 模组项目

## 宗族分封 v0.3.1 已正式上线 Steam 创意工坊

**[在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534)** · [中文说明](Modules/DynastyBranches/README.md) · [English guide](Modules/DynastyBranches/README.en.md) · [GitHub 正式版](https://github.com/koro9/Bannerlord-Mods/releases/tag/DynastyBranches-v0.3.1-bl1.5.7)

作为君主，把城镇或城堡授予成年亲属或同伴，让他们建立自己的封臣家族。你可以为新家族命名、设计旗帜，并在分封后管理各个分支。

作者 **koro** · Windows 单人 · 霸主 v1.5.7.125802 · 野外大地图按 **左 Ctrl + F8**

Dynasty Branches is now available on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534). The in-game menus are in Simplified Chinese.

## 模组目录

**王权与军令 v0.3.0 预览版已整合军事情报。** 在大地图按 **左 Ctrl + F9**，或按 **N** 打开百科，点击右侧「军事情报」。使用合并版时只勾选 Royal Authority，取消勾选独立的 Military Intelligence。宗族分封可按需保留。

<!-- mods:start -->
| 模组 | 功能 | 模组版本 | 游戏版本 | 旧档验证 | 获取方式 |
| --- | --- | --- | --- | --- | --- |
| [宗族分封](Modules/DynastyBranches/README.md) · [English](Modules/DynastyBranches/README.en.md) | 分封亲属或同伴，自定义名称和旗帜，查看家族介绍与联姻资格 | v0.3.1<br>正式版 | v1.5.7 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534)<br>[下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/DynastyBranches-v0.3.1-bl1.5.7/DynastyBranches-v0.3.1-BL1.5.7.zip) |
| [军事情报](Modules/MilitaryIntel/README.md) · [English](Modules/MilitaryIntel/README.en.md) | 独立旧版，王权与军令 v0.3.0 已内置全部情报功能 | v0.1.0<br>测试版 | v1.5.7 | 待实测 | [下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/MilitaryIntel-v0.1.0-bl1.5.7/MilitaryIntel-v0.1.0-BL1.5.7.zip) |
| [王权与军令](Modules/RoyalAuthority/README.md) · [English](Modules/RoyalAuthority/README.en.md) | 军事情报、委任攻城、远程雇佣、城市策反、招兵与授地设置 | v0.3.0<br>预览版 | v1.5.7 | 待实测 | 待发布 |
<!-- mods:end -->

**分封前请先复制存档。** 宗族分封 v0.3.1 已在 Windows Steam 版实测启动、读档进入大地图和亲属分封。分封后另存重载、长期运行及安全卸载仍待验证。

## 安装

**能勾选但进游戏报错或崩溃？** 请先保留日志，参阅 [Windows 排查步骤与只读检查工具](Docs/Windows排查.md)。

- **Steam 订阅**　打开宗族分封的创意工坊页面，点击「订阅」并等待下载完成。若已手动安装，请先退出游戏，将原有 `Modules/DynastyBranches` 备份并移出游戏目录。
- **手动安装**　退出游戏，下载表格中的 ZIP，将解压后的模组子目录复制到游戏的 `Modules` 下。GitHub 自动生成的 Source code 压缩包不含 DLL。

同一模组只保留一种安装方式。在单人启动器中勾选模组，保留存档依赖的其他模组和原有排序。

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
