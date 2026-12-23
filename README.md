# 骑马与砍杀 II：霸主 · koro 的模组

Windows Steam 单人版 · 霸主 v1.5.7.125802 · 简体中文界面

| 宗族分封 · Dynasty Branches | 王权与军令 · Royal Authority | 自建兵种 · Custom Elite Troops |
| :--- | :--- | :--- |
| [![宗族分封主菜单](Docs/Screenshots/DynastyBranches/01-Menu.jpg)](Docs/Screenshots/DynastyBranches/README.md) | [![王权与军令的军事情报面板](Docs/Screenshots/RoyalAuthority/01-Intelligence.jpg)](Docs/Screenshots/RoyalAuthority/README.md) | [![自建兵种 · 神机营](Docs/Screenshots/CustomEliteTroops/01-Shenji.jpg)](Docs/Screenshots/CustomEliteTroops/README.md) |
| 在大地图按 **左 Ctrl + F8**，把城镇或城堡授予亲属或同伴，建立新的封臣家族。 | 在大地图按 **左 Ctrl + F9**，查看军情、调度军团、签约雇佣军或资助城市叛乱。 | 在大地图按 **左 Ctrl + F10**，自定义六阶贵族兵的兵名、装备、熟练度与编队。 |
| [10 张实机截图](Docs/Screenshots/DynastyBranches/README.md) · [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534) · [源码](Modules/DynastyBranches/src) | [5 张实机截图](Docs/Screenshots/RoyalAuthority/README.md) · [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861146188) · [源码](Modules/RoyalAuthority/src) | [3 张实机截图](Docs/Screenshots/CustomEliteTroops/README.md) · [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861775213) · [源码](Modules/CustomEliteTroops/src) |

## 模组目录

**军事情报已并入《王权与军令》。** 勾选 **Royal Authority**，停用独立的 **Military Intelligence**。按 **N** 打开百科，点击右侧「军事情报」也能进入面板。宗族分封可单独使用。

<!-- mods:start -->
| 模组 | 功能 | 模组版本 | 游戏版本 | 旧档验证 | 获取方式 |
| --- | --- | --- | --- | --- | --- |
| [宗族分封](Modules/DynastyBranches/README.md) · [English](Modules/DynastyBranches/README.en.md) | 分封亲属或同伴，自定义名称和旗帜，查看家族介绍与联姻资格 | v0.3.1<br>正式版 | v1.5.7 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534)<br>[下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/DynastyBranches-v0.3.1-bl1.5.7/DynastyBranches-v0.3.1-BL1.5.7.zip) |
| [王权与军令](Modules/RoyalAuthority/README.md) · [English](Modules/RoyalAuthority/README.en.md) | 区域巡防、远程联姻、军事情报、委任攻城、远程雇佣、城市策反、招兵与授地设置 | v0.4.0<br>预览版 | v1.5.7 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861146188)<br>[下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/RoyalAuthority-v0.4.0-bl1.5.7/RoyalAuthority-v0.4.0-BL1.5.7.zip) |
| [自建兵种](Modules/CustomEliteTroops/README.md) · [English](Modules/CustomEliteTroops/README.en.md) | 六阶贵族兵付费晋升，自定义装备、编队和熟练度，全员同步 | v0.1.0<br>预览版 | v1.5.7 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861775213)<br>[下载 ZIP](https://github.com/koro9/Bannerlord-Mods/releases/download/CustomEliteTroops-v0.1.0-bl1.5.7/CustomEliteTroops-v0.1.0-BL1.5.7.zip) |
<!-- mods:end -->

**自建兵种 v0.1.0 预览版** 已在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3861775213) 上架。游戏面板仍叫「自建禁军」。工坊版包含熟练度重分、装备属性和兵名输入修复，表中的早期 ZIP 尚未包含这些改动。请先备份存档，手动版与工坊版只保留一份。[查看神机营、陷阵营和战场截图](Docs/Screenshots/CustomEliteTroops/README.md)。

**王权与军令 v0.4.0 预览版** 已在工坊发布，启动和旧档载入通过。[最新源码](Modules/RoyalAuthority/src) 新增「解散军团」，仅限国王对未交战、未围城的本国军团使用，不扣影响力或关系。该操作尚未包含在工坊和上表的 ZIP 中，详见[操作说明](Modules/RoyalAuthority/README.md)。

**分封前请先复制存档。** 宗族分封 v0.3.1 已在 Windows Steam 版实测启动、读档进入大地图和亲属分封。分封后另存重载、长期运行及安全卸载仍待验证。

## 安装

**能勾选但进游戏报错或崩溃？** 请先保留日志，参阅 [Windows 排查步骤与只读检查工具](Docs/Windows排查.md)。

- **Steam 订阅**　点击对应模组的「Steam 订阅」，在工坊页面订阅并等待下载完成。若已手动安装，请先退出游戏，将对应的 `DynastyBranches` 或 `RoyalAuthority` 文件夹备份并移出游戏的 `Modules` 目录。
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
