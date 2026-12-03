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
