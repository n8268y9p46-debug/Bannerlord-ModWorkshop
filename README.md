# Bannerlord Mod Workshop

面向《骑马与砍杀 2：霸主》（`v1.3.13`）的小模组整合构建工程，将多个轻量功能整合为更少的独立模块包，减少启动器模块槽位占用。

## 整合包说明

- **`ClanManagement`**：家族与同伴管理相关功能整合。
- **`SettlementServices`**：定居点补给与俘虏征召相关功能整合（源码位于 `src/SettlementServices/`）。

## 构建说明

1. 需要《骑马与砍杀 2：霸主》`v1.3.13` 游戏程序集、Harmony 与 MCM 前置依赖。
2. 运行 `pwsh -File .\Build.ps1`（可通过 `-GameRoot` 参数指定游戏安装目录）。
3. 构建完成后将生成的模块目录复制到游戏的 `Modules/` 下即可在启动器中启用。

## 许可协议

本项目采用 [非商业许可 1.0](./LICENSE)（允许非商业目的使用与修改，禁止商业分发）。

## 2026-12-13 其他模组离线排错

原源码重编译的 3 个 DLL 与安装前及发布目录文件逐个 SHA256 相同。已同步源码、融合版发布目录及 D 盘游戏 Modules。

- SettlementServices 按实际生成的 Agent 和来源俘虏名册处理死亡，受伤、普通士兵和重复回调不扣人。捐粮按含修饰符的具体堆栈选取和扣除，确认前重查地点、归属和数量。
- ClanManagement 避开失效领队及部队，遍历时使用快照。
- DuelIntegration 保护无效对话、部队、竞技场和家族领袖引用，防止刷新结算菜单重复登记友好决斗。
- build/audit-20261213/before 存放原 DLL 和 src 备份。回滚时关闭游戏，将 ClanManagement.dll、SettlementServices.dll 和 MissionDuel.dll 分别覆盖 ClanManagement、SettlementServices 和 DuelIntegration 的 bin/Win64_Shipping_Client 同名文件。同步回退发布副本及源码时保留后续修改。
- validation/ModRegression.cs 使用游戏程序集，参数为游戏根目录、三个 DLL 所在目录和 after。11 项通过，含 7 项构造的缺失状态及 4 项模拟伤亡回调。IntegrationChecks 对安装目录的 22 项通过。结果在同一审计目录 after.txt 和 integration.txt。未实机跑战役，捐粮堆栈和菜单交互需游戏内验证。

## 2026-12-20 自源性缺陷修复

- ClanManagement 在战役启动时通过泛型 AddModel 注册家族征召模型，沿用前一个模型处理其余计算。接入外部征召保护和独立、雇佣状态的建军开关，补充失效领队、战斗、围城和解散状态检查。回归发现的空领队访问玩家家族问题已修正。
- SettlementServices 黑市改为结账前验证及确认时复核，禁止英雄和成员交易、升级，余额不足时保留操作界面，不再按数量重建伤兵。保留原价和折扣取整规则。
- 安装目录 D:\qikan2\wenjian\Modules 及本项目的源码融合版 ClanManagement、改版模组 SettlementServices 已同步。未改 HullCityModPack 或其他跨模组兼容补丁。
- 事件修复使用 validation/RepairEventLinks.py，参数为含 before 快照的 build/self-20261220 和游戏 Modules 目录，脚本只生成候选文件与 changes.csv。已部署 UTR 7、BoukenshasBinder 16、CEDefaults 2 个 XML。分离旗帜战败、地牢赎身及错名分支，合并 30 个逻辑重复定义。重建 UTR_OSO1_1 菜单属于推断，保留现存三个入口和退出。无原文后续的选项采用结束、提示离开或排除无效随机候选，部分随机结果概率会改变。未恢复缺失剧情。保留 8 组 CE 跨包同名定义。
- 快照、逐项变动、部署映射和测试结果在 build/self-20261220。回退时先关闭游戏，按 files.csv 将 Before 复制回 Dest，先检查是否有后续更新。before/src 为改动前本项目源码。共核对 29 个目标 SHA256。SelfChecks 14、ModRegression 11、IntegrationChecks 22 项通过，使用真实程序集和离线模拟对象。92 个 XML 通过 CE XSD，4004 个定义，3996 个名称，直接、随机及战斗胜负跳转无缺失。未进游戏验证军团、黑市与事件流程，未修改存档。

## 2026-12-20 黑市与兼容复验

- SettlementServices 的交易快照按名册大小预分配，用 TryGetValue 合并计数。保留确认前的余额和名单复核。已同步改版模组及游戏安装目录。SelfChecks 14 项、ModRegression 11 项、IntegrationChecks 22 项通过。未进行实机交易。
- 联合部署备份在相邻项目 Bannerlord-ModAuditFix/backups/2026-12-20_compat/before，按 deployment.csv 映射回退。该次新增的 CE 城镇事件编号拆分发生在历史自源修复之后，旧的 RepairEventLinks.py 仅适用于当时备份，不应用旧输出覆盖现版。


### 2026-12-26 — 编码修正、空引用与军团/捐粮边界修复
- 将 `改版模组/ClanManagement/ModuleData/Languages/CNs/language_data.xml` 从 UTF-16 LE 统一转为 UTF-8（与 XML `encoding="utf-8"` 声明一致）。
- `src/BanditIntegration/BBH_Core.cs`：补齐 `Settings.Instance`、`Campaign.Current`、`MainParty`、`campaignBehavior`、`party.Ai`、`item.Party` 全部空引用守卫，并在 `OnMapEventStarted` 中改为使用参数 `mapevent` 调用 `RecalculateRenownAndInfluenceValues`。
- `src/ClanManagement/ClanArmy/ClanArmy/ClanArmyBehavior.cs`：在日检组建军团与全图征召时补齐战斗（`MapEvent`）、围城（`SiegeEvent`/`BesiegerCamp`）、海上（`IsCurrentlyAtSea`）、解散及被围定居点状态守卫，`FindNearestSettlement` 排除 `!s.IsUnderSiege`。
- `src/SettlementServices/DonateFoodToSettlement/DonateFoodToSettlement/DonateFoodToSettlementBehavior.cs`：捐赠食物按 `settlement.Town.FoodStocksUpperLimit()` 截断，避免溢出浪费。
- 已使用 `csc.exe` 对 `ClanManagement`、`SettlementServices`、`BanditIntegration` 编译验证通过。
- 复核补充（2026-12-26）：同步将 `源码融合版/ClanManagement/ModuleData/Languages/CNs/language_data.xml` 从 UTF-16 LE 转换为 UTF-8，并重新编译覆盖 `改版模组/SettlementServices/bin/Win64_Shipping_Client/SettlementServices.dll` 与 `源码融合版/ClanManagement/bin/Win64_Shipping_Client/ClanManagement.dll`。
