# 骑马与砍杀 II：霸主 · koro 的模组

Windows Steam 单人版 · 霸主 v1.5.8.128017 · 简体中文界面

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
| [宗族分封](Modules/DynastyBranches/README.md) · [English](Modules/DynastyBranches/README.en.md) | 分封亲属或同伴，自定义名称和旗帜，查看家族介绍与联姻资格 | v0.3.2<br>正式版 | v1.5.8 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534) |
| [王权与军令](Modules/RoyalAuthority/README.md) · [English](Modules/RoyalAuthority/README.en.md) | 各国外交、军事情报、区域巡防、远程联姻、军团指挥、远程雇佣、城市策反、招兵与授地设置 | v0.4.2<br>预览版 | v1.5.8 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861146188) |
| [自建兵种](Modules/CustomEliteTroops/README.md) · [English](Modules/CustomEliteTroops/README.en.md) | 六阶贵族兵付费晋升，自定义装备、编队和熟练度，全员同步 | v0.1.1<br>预览版 | v1.5.8 | 旧档载入通过 | [Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861775213) |
<!-- mods:end -->

**霸主 v1.5.8.128017 工坊更新**　宗族分封 v0.3.2、王权与军令 v0.4.2 和自建兵种 v0.1.1 已更新到原工坊条目。Windows Steam 同时启用三款模组，两次读档进入大地图，期间完成一次保存。长期运行和安全卸载仍待验证。

**版本与存档**　工坊简介首行标明模组版本和游戏构建号，兼容标签对应游戏补丁号。继续玩 v1.5.7 的玩家请保留原版模组和存档备份，避免混用版本。GitHub 旧版 ZIP 仍对应 v1.5.7。

## 安装

**能勾选但进游戏报错或崩溃？** 请先保留日志，参阅 [Windows 排查步骤与只读检查工具](Docs/Windows排查.md)。

- **Steam 订阅**　点击对应模组的「Steam 订阅」，在工坊页面订阅并等待下载完成。若已手动安装，请先退出游戏，将对应的 `DynastyBranches`、`RoyalAuthority` 或 `CustomEliteTroops` 文件夹备份并移出游戏的 `Modules` 目录。
- **手动安装**　退出游戏，确认安装包与游戏版本一致，下载对应的 ZIP，将解压后的模组子目录复制到游戏的 `Modules` 下。GitHub 自动生成的 Source code 压缩包不含 DLL。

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

v1.5.8 的 NuGet 引用包尚未发布。自动构建暂用 v1.5.7.125802 的公开接口编译，启动器和战役中的版本检查均要求 v1.5.8。发布前请用目标游戏文件复核。新引用包可用后，可将环境变量 `BannerlordReferenceBuild` 设为 `1.5.8.128017`。
