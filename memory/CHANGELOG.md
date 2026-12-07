# Memory Changelog

## 2026-12-02

- [修改] WhereIsThing 本地预设可全关和删除，新增最近 N 件筛选，含新版色板的开发构建已部署至 2.0.a。
- [修改] WhereIsThing 已构建新版 72 色色板，RECENT 增加全关预设、删除本地内置预设与最近 N 个物品的调研。
- [修改] WhereIsThing 日月合并显示已部署到 2.0.a，更新 STATUS、RECENT 与索引。

## 2026-11-19 2.0.a 实机复核

用户完成部署后的运行。两个目标版本均正常加载；10 个 WhySoLaggy 导出包的帧和关键事件丢失为 0，2 包共 503 条明细丢失有精确统计，最新包包含 `loss-summary.txt`。WhereIsThing PluginProfiler 的 Update 均值为 0.015 ms/frame，但本轮 `PhaseTiming=false`，因此周期尖峰未定位。捕获到 Compass `NullReferenceException` 累计 4,572 次及多人网络洪泛告警，均作为其他 MOD/联机环境因素记录。配置、源码和安装文件未修改。

[实测记录](PLAYTEST_WhereIsThing_WhySoLaggy_2026-11-19.md)。

## 2026-11-18 已部署 2.0.a，等待实机验证

按用户“先装到2.0.a的目录里”要求，21:00（Asia/Shanghai）已安装WhySoLaggy 1.0.5-dev.20261117.playtest及WhereIsThing 0.1.3-dev.20261117.playtest的DLL/PDB到2.0.a/BepInEx/plugins根目录。部署前确认PEAK未运行；递归检查每文件仅一份，4项安装哈希匹配已验证产物，2份cfg哈希保持不变。旧版及配置备份在.build/deploy-playtest-20261118-210002/，部署清单deployment.json。未启动游戏、未做新实机、未修改历史发行。此条覆盖下方“未部署”历史状态。

下一步在2.0.a启动游戏，进入实际扫描场景后开启两MOD的Diagnostics/PhaseTiming；默认45秒自动关闭。先保留现有配置做对照，再读取阶段报告定位5秒尖峰。自动测试仍为WhySoLaggy 105项、WhereIsThing 184+104项；本次仅部署，未重跑测试。

## 2026-11-18 实测修复已实施，隔离验收通过

WhySoLaggy已接入预录LossLedger及范围/未知披露、独立紧凑网络存储与2%保护/5%网络配额、SelfMetrics对象复用、默认关闭的30–60秒阶段计时、默认Both的可选持续日志格式。105/105正式测试、真实依赖Release零警告零错误；10包回放保持53,651帧、网络3,297条零字段差异、补回329条且无新增旧事件丢失。剩余253条预录明细以211–262上下界披露；最终共享预算0。

WhereIsThing已加入默认关闭、45秒默认/30–60秒范围的阶段计时，覆盖网络清理、重试、20个场景步骤、标签刷新/投影及Update，并记录峰值上下文。184+104=288项回归通过，真实依赖Release零警告零错误。未改扫描语义；5秒尖峰尚待实机归因，不宣称性能问题已消除。

已按用户“开始/继续”完成正式修改；构建标识保留20261117.playtest。当前未部署、未启动游戏，66个安装DLL/PDB/cfg及历史发行文件核验不变。旧“未实施”段落仅为历史，以本条为准。

下一步：部署后在实际扫描场景采集45秒阶段报告并做开关对照，再决定雕像缓存/网络清理分批方案；继续晚安莓、护符、共享与菜单实机矩阵。Unity Mono收益仍待验。

[实施报告、配置用法、隔离产物与哈希](IMPLEMENTATION_PlaytestFixes_2026-11-18.md)。

## 2026-11-17 实测修复方案已调研，未实施

已用生产EventRing逻辑回放，本次10份ZIP的Sequence集合逐条一致。单纯新增网络分区挤占明细方案否决；紧凑NetworkSample+保护摘要候选在相同区间将缺失582降至253（补回329），无新增原事件丢失，53,651帧保持，3,297条网络字段还原与5组压力检查通过。剩余预录明细仍须LossLedger正确披露；14项时间窗计数策略检查通过但未接入生产。SelfMetrics复用对象验证减少Tuple分配，非Unity性能承诺。

已确认67个Update峰值≥8ms；57个同录制间隔中56个在4.5–5.3秒，中位5.051885秒。场景雕像发现与网络记录清理均为5秒，不能直接认定单一根因。首选先限时阶段计量，再按证据采用sceneGeneration缓存或分帧清理；保留护符随机偏移、FakeItem隐藏/恢复、附加场景/延迟生成及晚安莓语义。

用户本轮只授权先调研。仅新增隔离实验与报告，未改正式源码/正式测试/cfg/安装DLL/发行，未部署或启动游戏；87项文件哈希核验不变。研究运行在.NET 10，不是Unity Mono实机；不能把候选回放和旧78/281正式测试相加，不能标记问题已修复。

[修复设计、被否决方案与验收边界](RESEARCH_PlaytestFixes_2026-11-17.md)。实验位于.build/playtest-fix-research-20261117/；仅同步本地memory。

## 2026-11-17 一局实测复核：运行确认，仍有待修缺口

WhySoLaggy retention构建已有本局运行证据：10份保留ZIP、53,651帧均连续，约20秒预录完整；但8份包报告关键事件省略合计328条，按Sequence对照实际少582条，预录部分省略未传入manifest。主线程SelfMainMs在保留Gameplay段均值0.249ms、P99 1.628ms、峰值85.046ms，需分阶段取证。写盘/RPC队列丢弃为0；CSV+JSONL合计约603MiB，JSONL已轮换掉本局前段。

WhereIsThing fixes构建正常加载：700份周期报告累计Update 699,949次、全计时覆盖、0异常，均值0.117934ms/调用；诊断窗口反复出现约5秒一次的8–15ms尖峰，最大14.7521ms。5秒场景校验/Statue全局查询为优先候选，尚未证实具体子方法。退出配置RestrictClientPresets=false、Persistent；保留用户现值，默认仍true。晚安莓/共享/菜单等功能矩阵不能仅凭日志判通过。

本局CSV覆盖19:38–21:34，安装DLL与部署哈希一致。Player.log中Compass相关空引用17,124条，不能误归因到这两个MOD；GetDisplayName/LOC: 0未复现。此次仅审计并保存报告/证据，未改生产源码、配置、DLL或发行，未启动游戏。当前属于部分实机验收，覆盖下方从未实机的旧阶段状态；旧记录保留。

[本局完整审计、数据口径与待修优先级](PLAYTEST_WhereIsThing_WhySoLaggy_2026-11-17.md)。证据：.build/playthrough-20261117/；只同步本地memory。

## 2026-11-17 WhereIsThing 已部署实测目录，实机待验

按用户“放到实测目录”要求，2026-11-17 00:07:42 +08:00 已将 0.1.3-dev.20261116.fixes 的 DLL/PDB 部署到 2.0.a profile 的 BepInEx/plugins 根目录，复制前确认游戏未运行。旧子目录 DLL 已备份并移除，递归核对仅各一份 DLL/PDB；配置哈希不变。

当前状态以本条为准；下方 2026-11-16 的“未部署”等描述保留为历史。184/184 helper 与 97/97 状态流程测试共 281 项逻辑检查通过，Release 构建 0 警告 0 错误，不代表实机通过。下一步启动 2.0.a profile 实测；尚未启动游戏、未实机验证、未发行或提交。

[实施与部署记录](mods/WhereIsThing/IMPLEMENTATION_Fixes_2026-11-16.md)。哈希、安装/备份路径详见该记录；仅同步本地 memory。

## 2026-11-16 WhereIsThing 审查修复已实施，未部署

用户已授权开始修改。共享会话/发布失败重试、目录自动就绪补发、无关属性过滤、扫描计时与菜单生命周期已修；有效选择缓存、标签绑定/分类复用、距离与设置局部更新及确定残留清理已完成。184/184 helper + 97/97 生产流程回归，真实依赖 Release 0 警告 0 错误。开发标识 0.1.3-dev.20261116.fixes，未部署/实机/发行/提交。

- [新增] mods/WhereIsThing/IMPLEMENTATION_Fixes_2026-11-16.md：修复与验证记录。
- [修改/索引] WhereIsThing 六件套/current、根 README/TODO/MEMORY_INDEX：同步已实施未部署状态；保留历史调研。

[实施与验收记录](mods/WhereIsThing/IMPLEMENTATION_Fixes_2026-11-16.md)。仅同步本地 memory，无可用外部 update_memory 接口。

## 2026-11-16 WhereIsThing 修复方案已调研，未实施

用户要求先调研如何修。确定共享按 Room 会话/actor/模式去重、目录就绪自动补发、无关/重复属性过滤、内容刷新与计时分离；保留协议 2、旧配置、默认客机限制和三秒房主过渡。隔离候选 47/47 检查通过，不能当作生产修复或实机通过。

- [新增] mods/WhereIsThing/RESEARCH_Fixes_2026-11-16.md：修复方法与隔离候选验证。
- [修改/索引] WhereIsThing 六件套/current 与根 README/TODO/MEMORY_INDEX：记录未实施状态与后续顺序。

[修复方案与验证边界](mods/WhereIsThing/RESEARCH_Fixes_2026-11-16.md)。只同步本地 memory，无可用外部 update_memory 接口。

## 2026-11-16 WhereIsThing 整体审查完成，问题未修复

确认四类状态流问题：相同 payload 跨房/模式漏发布；目录解析后未重新发布；无关房间属性续时并重建窗口；外部常驻→定时保留无穷截止。现有 184/184 回归仍通过，新增隔离审计使用真实方法体和测试替身，未做实机。生产源码未改，问题尚未修复。

- [新增] mods/WhereIsThing/REVIEW_2026-11-16.md：整体审查与隔离重现。
- [修改/索引] WhereIsThing 六件套/current、根 README/TODO/MEMORY_INDEX：记录未修缺口及后续顺序。

[完整审查报告](mods/WhereIsThing/REVIEW_2026-11-16.md)。仅同步本地 memory；本次没有可用的外部 update_memory 接口。

## 2026-11-16 晚安莓统一标注已实施，未部署

用户“开始”已授权实施：食物分类中的单一晚安莓条目覆盖未摘/已摘；未摘锚定果实，隐藏/采摘/更换后旧标签失效，空株不再标记。Ground控制未摘，已摘沿用地面/手持/背包规则；旧itemID或场景token预设兼容，取消勾选清除两者，共享协议不变。184/184逻辑回归、Release 0警告0错误。开发标识0.1.3-dev.20261116.napberry；仅隔离产物，未部署/改cfg/实机/发行。

[新增] 实施报告；[修改/索引] WhereIsThing六件套/current及根README/TODO/MEMORY_INDEX同步。开发CHANGELOG为英文Unreleased，发行目录未改。

[实施与验收记录](mods/WhereIsThing/IMPLEMENTATION_Napberry_2026-11-16.md)。仅维护本地memory。

## 2026-11-16 晚安莓统一标注可行（仅方案）

用户追问统一标注可行性：可用单一“晚安莓”入口/标签，未摘定位果实，采摘后撤掉植株标签并沿用物品扫描；内部仍分FakeItem/Item两条发现路径，旧物品ID/场景选择应兼容。沿用先调研要求，未改生产代码、配置、构建或部署。此前空株误标缺口仍未修复。

[方案与边界](mods/WhereIsThing/RESEARCH_Napberry_2026-11-16.md)。

## 2026-11-16 晚安莓植株扫描调研（未改代码）

只选普通晚安莓不会自动扫描植株；需另选自然危险中的“未摘下的晚安莓”。实际扫描NapBerrySpawn植株对象，未检查fakeBerry采摘/激活状态，采摘后若植株仍激活会残留标签。已用3.1源码与sharedassets4资源交叉核查，未改生产代码/配置、未构建部署或实机。该旧缺口未修复，也不在此前143项回归覆盖内。

[调研证据与修复边界](mods/WhereIsThing/RESEARCH_Napberry_2026-11-16.md)。只维护本地memory。

## 2026-11-16 客机配置与改版整合完成，额外识别仅调研

- [新增] mods/WhereIsThing/IMPLEMENTATION_PresetsAndTraits_2026-11-16.md：用户确认后的源码整合、默认客机限制、143项验证及3.1.0资源调研。
- [修改/索引] WhereIsThing六件套/current与根README/TODO/MEMORY_INDEX同步；隔离构建0/0，未部署/实机/发行，仅本地memory。

## 2026-11-16 WhereIsThing 新反编译对比

- [新增] mods/WhereIsThing/COMPARISON_Renlei_0.1.3.1_2026-11-16.md：对照新增反编译和开发0.1.3，确认六类行为变化及验证边界。
- [修改/索引] WhereIsThing六件套/current、根README/TODO/MEMORY_INDEX同步仅对比状态；源码/配置/DLL/发行未改，无构建部署实机；仅本地Markdown，无外部update_memory接口。

## 2026-11-16 录制保留修复已部署，实机待验

已完成上次实机反馈后中断的录制保留修复：帧/关键事件/明细分区，方法按秒汇总并保留有限尖峰；导出显示真实覆盖时间及分类省略。78/78回归通过，Release零警告零错误。构建1.0.5-dev.20261116.retention（插件仍1.0.5）于00:19安装2.0.a/plugins根目录，仅一份DLL/PDB，旧版可回退，用户配置哈希未变。发行未改、未上传/提交。

[WhySoLaggy修复及下一步](mods/WhySoLaggy/IMPLEMENTATION_Retention_2026-11-16.md)。实机性能与联机矩阵仍未完成。

- [新增] mods/WhySoLaggy/IMPLEMENTATION_Retention_2026-11-16.md：恢复中断修复、最新旧运行审计、78项测试、安装和回退。
- [修改/索引] WhySoLaggy六件套/current与根README/TODO/MEMORY_INDEX同步本次交付，历史记录保留。

## 2026-11-15 开发构建已实施部署，实机验收待完成

落实用户批准的准确性、RPC/日志、自动深入、诊断包/HUD和最后国际化；1.0.5-dev.20261115，版本仍1.0.5，70/70自动回归，Release零警告零错误。游戏关闭后安装2.0.a/plugins根目录单份DLL/PDB，旧版可回退，配置SHA256未改变；发行未改、未上传/提交。

[实施、容量边界及验收记录](mods/WhySoLaggy/IMPLEMENTATION_Development_2026-11-14.md)。五模式实机A/B、30分钟四人、完整三语言界面验收未执行，不能记为通过。


## 2026-11-14

- [新增] mods/WhySoLaggy/RESEARCH_Roadmap_2026-11-14.md：功能/优化代码与日志调研，未实施。
- [修改/索引] WhySoLaggy 六件套/current、根 README/TODO/MEMORY_INDEX：用户确认原 LOC: 0 消失；完整语言/主客机/性能矩阵仍待验。
- [证据] .build/whysolaggy-roadmap-20261114/ 保存最新日志及显示目标分组。生产文件未改；当前无 update_memory 实体接口，不声称外部记忆同步。

## 2026-11-13 修复已实施并部署，实机待验

- [新增] mods/WhySoLaggy/IMPLEMENTATION_ModConfig_2026-11-13.md：实际代码修复、37/37 自动回归、0/0 构建、单份 plugins 根目录部署、备份/hash 与实机捕获超时边界。
- [修改/索引] WhySoLaggy 六件套/current、根 README/TODO/MEMORY_INDEX 更新为已实施，覆盖同日调研状态。正式版本仍 1.0.5，旧发行包/用户配置未改。

## 2026-11-13 下一步方案已调研，未实施

- [新增] mods/WhySoLaggy/NEXT_STEPS_ModConfig_2026-11-13.md：首选规范化/去重与动态回调备选，12/12 独立方案组合，安全开关、并发统计和验收矩阵。
- [修改/索引] WhySoLaggy 六件套/current 及根入口同步未实施状态；仅新增诊断程序和 memory，源码/配置/DLL/版本未改。

## 2026-11-13 补充：旧版本同样具备触发条件

- [新增] mods/WhySoLaggy/HISTORY_ModConfig_LOC0_2026-11-13.md：六版游戏、六版 ModConfig、三版 WhySoLaggy DLL 与 Harmony 哈希对照，12 组隔离补丁调用。
- [修改/索引] 六件套/current、原报告及根入口：区分旧条件已存在与旧实机是否发生，补充 ShootZombies 相关继承目标证据。未修复或部署。

## 2026-11-13 ModConfig LOC: 0 已定位，未实施修复

- [新增] mods/WhySoLaggy/RESEARCH_ModConfig_3.1.0_2026-11-13.md：用户实机复现 LOC: 0，8 次泛型句柄异常；核对安装 DLL、Harmony 实现及补丁快照。
- [修改/索引] WhySoLaggy 六件套/current、根 README/TODO/MEMORY_INDEX、common/07：同步未修复状态和 3.1.0 基线。仅本地 memory 与诊断快照，无源码/配置/DLL/发行变更；无 update_memory 实体接口。

## 2026-10-31 已下载地图转发包已准备

- [新增/修改/索引] 按用户下载转发用途生成“自群山来”在线 r13 ZIP：保留原 _net 目录 13 文件及在线版本信息、声音、cache，附中文安装说明/文件清单；全部 SHA256 比对通过，源文件未变。同步离线调研报告与根入口。未上传或发送给他人、未改插件/配置/安装地图、未实机。

## 2026-10-31 PeakWorkshop 0.5.0 离线地图包调研

- [新增/索引] RESEARCH_PeakWorkshop_0.5.0_OFFLINE_MAPS_2026-10-31.md、根 README/MEMORY_INDEX：确认 0.5.0 原生 .peakmap ZIP 自动解包及本地 CID 优先，区分普通地图与远征依赖，核对 2.0.a 现有地图样本。仅更新本地 Markdown；源码、配置、地图及 DLL 未改，无压缩包、构建、部署或实机测试，作废项目不恢复。

## 2026-10-29 23:32 WhereIsThing 0.1.3 发行文件已备齐

- [新增/修改/索引] MOD开发/WhereIsThing/发行/0.1.3 五文件及 WhereIsThing 六件套/PLAN/current、根 README/TODO/MEMORY_INDEX：按 0.1.2 格式更新英文发行文案，复用已验证 DLL/图标，版本/hash/历史文件校验通过；用户确认 1.0.3 为笔误。未生成 ZIP、未上传、未实机；只同步本地 Markdown memory。

## 2026-10-29 23:03 部署路径纠正

用户明确要求 DLL 放在 2.0.a/BepInEx/plugins 根目录。此前采用子目录不符合要求；本次检查时 profile 下已没有 WhereIsThing.dll/PDB，不推断移除原因。现已将验证过的 0.1.3.0 DLL 和 PDB 复制到 C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/plugins/，csproj 默认 OutputPath 同步恢复根目录。DLL 为 180224 bytes，SHA256 4D99F46134B996BB8788BFEA6F86C4C613F6B5DE8F5CD5AE7D81CFCB16C8B522，与隔离产物一致；递归复查仅一份 DLL。未改功能或配置、未重新构建/启动游戏。本条覆盖下方当前安装在子目录的历史描述。既有 71 项逻辑回归与实机待验状态不变；仅同步本地 memory。

## 2026-10-29 22:07 WhereIsThing 0.1.3 已实施

- [新增/修改/索引] WhereIsThing 0.1.3 实施记录及六件套/PLAN/current/根入口：植物身份和迁移、箱子聚合去重、关卡范围、最后统一国际化；71 项回归通过，Release 0/0，部署 WUYACHIYU-WhereIsThing 单份 DLL，备份旧 DLL/cfg；未实机/未改发行。只保存本地 Markdown。

## 2026-10-29 21:36 3.0.1 反编译核对

- [基线/调研/状态/索引] 用户补齐 3.0.1 反编译，旧 3.0.0 已归档；核对 WhereIsThing 需求相关 12 类，忽略空白/整行注释后均一致，调研结论保留。同步 common/07、专项报告、STATUS、FILES、current 和索引；游戏 DLL hash E526A523…CD168 不变。仍只调研，插件版本保持 0.1.2，未改源码/工程/配置/DLL/发行，未构建部署；本地 Markdown 同步，不宣称外部 memory 服务已更新。

## 2026-10-29 WhereIsThing 0.1.3 更新前调研

- [校验] 开发区 Git 无差异、安装 DLL hash 不变；外部 cfg 于 21:24:38 更新，本轮未写该文件且未恢复覆盖。Game/无限距离/屏幕外箭头三项复读一致，其他变化不作未变保证。

- [调研/状态/待办/索引] 新增 `mods/WhereIsThing/RESEARCH_0.1.3_2026-10-29.md`：确认 Game 后缀/变体数语言错误、官方中文表、隐藏曼德拉草真实拾取引用、箱子混合分类/双标签路径、缺少段过滤；记录当前安装位置与新游戏 DLL（资源版本标记 3.0.1）。同步六件套、PLAN/current、根入口/索引/待办。用户明确先调研；源码/配置/版本/安装 DLL/发行文件均未改，无构建部署或实机结果。只保存本地 Markdown，不宣称外部 update_memory 已同步。

## 2026-10-23 PlayersInfo 复核纠正

- [审核/状态/待办/索引] 新增 PlayersInfo 专项报告，补查实际 2.4.b 基线并收窄“无需更新”表述：0.2.5 未查到强制断点；原始昵称优先是既有一致性问题，建议维护；terrain 0.1.1 需更新安装，实机待验。同步六件套/current 和根入口，总审核补充适用范围；源码、版本、配置和 DLL 不变。

## 2026-10-23 PEAK 3.0.0 兼容性审核

- [审核/基线/状态/待办/索引] 新增 COMPATIBILITY_3.0.0_2026-10-23.md：12 工程隔离构建（8 通过），确认 ItemInfoCN、灯笼整合及 TerrainCustomiserCN 兼容欠账；WhySoLaggy 22过/1旧目录失败，63 RPC另核验全部在；StateKeeper 78过/1缺样本跳过，蟑螂14+49过。更新通用3.0.0基线及项目入口，源码/版本/profile DLL未改、未部署/实机。原始证据在 .build/compat-3.0.0-20261023/；240文件哈希保留。本地Markdown已同步，无外部update_memory工具。

## 2026-10-15

- [UprightCockroach/实机问题修正] 2026-10-15 00:02 根据用户第二张实机截图修正 URP 背面剔除和第一人称触须遮挡：第一人称默认隐藏触须网格、保留腹部与手臂；PEAK 退出后部署修正版 DLL（12,261,376 bytes，SHA256 `431C3D4EFE9E7CBE2A8DB4A5923DE6E21A4E19C603928D1CBA61D90A1F258BEB`），待重启 PEAK 验收。
## 2026-10-14

- [UprightCockroach/模型/构建] 2026-10-14 23:38 用户确认使用本地 FBX、保留四臂、去麦克风和草丛；原 FBX 哈希不变。新增离线转换资源 uprightcockroach.roach（24网格、91,600三角形、59,440顶点、8张贴图），以 Scout bind pose 建立身体/双腿/四臂/触须骨链，候选 DLL 内嵌资源并按 PEAK URP shader 解码；47项模型/配置检查与离线姿态压力检查通过。Release 0警告/0错误，DLL 12,261,376 bytes、SHA256 163D9AF10E58B0FB9C33498B0C173916F5603661CFD4D18B21E12A844F412566，确认 PEAK 未运行后部署到 2.0.a，旧 DLL/配置备份。尚未进行游戏内画面、多人和生命周期验收。

- [模型检查/实现/测试/部署/索引] 21:20 UprightCockroach 检查用户本地 FBX：29网格、95,802三角形、18内嵌2K图，无骨架/蒙皮；生成预览与报告，源文件不改。实际四臂卡通造型不同于先选 Cockroach alien，已提问等待造型/四臂选择。实现48项触须 config 与每秒重载、失败回退和可逆原模型隐藏；Release 0/0、13配置检查通过，游戏退出后备份部署21,504 bytes DLL（SHA 2E2A49F6…03B1D7D）。FBX未接入，实机/材质白色/局部轴仍待验。六件套/current、总索引和本地MD同步；无外部 update_memory 工具。

- [调研/纠错/待办/索引] UprightCockroach 完成正式模型首轮筛选：优先免费 CC BY 4.0 的 Friendly Cockroach Character（10,000 三角面、官方预览直立双足、GLB 归档存在），保存模型报告及元数据 JSON。源文件未下载、骨架未核验、未导入。记录用户触须 config/正式模型需求，并将旧“无实机证据/按 CharacterCustomization 子树隐藏”纠正为截图已有视觉缺陷/按 AllRenderers 隐藏；本轮未改插件代码、构建或部署。本地 MD 六件套/current 与总索引已同步。

- [实现/修正/构建] UprightCockroach MVP 改为复用 `CustomizationRefs.AllRenderers` 精确隐藏人形外观，保留背包/手中物品；补充 Scout 四肢骨段、Bot/Zombie/Scoutmaster 跳过、Shader 回退和 2.6.b 骨骼快照说明，Release 仍 0 警告 0 错误。
- [新增/验收] 新增 `MOD开发/UprightCockroach/TEST_PLAN.md`，明确单人/多人、第一/第三人称、死亡/昏迷/搬运/复活、装备可见性和 Photon 不变的首轮测试；当前无 PEAK 实机运行证据。
- [修改/视觉] 第一人称改为显示蟑螂手臂/手、触须、翅膀和下腹部，隐藏贴脸头部，等待实机调整位置。

## 2026-10-13

- [实现/构建/状态/索引] 新增 `MOD开发/UprightCockroach/` net472 BepInEx MVP：在 `Character.Start` 后挂接程序化直立蟑螂外壳，沿用原角色动画/物理/Photon，仅替换本地 Renderer；Release 构建 0 警告 0 错误并输出到 2.0.a profile，更新 UprightCockroach 六件套、根入口与索引。

- [新增/调研/索引] 新增 `mods/UprightCockroach/` 六件套及临时恢复摘要，记录直立蟑螂客户端视觉替换方案、PEAK 2.6.b 证据、模型骨骼要求和后续待办；同步 `mods/README.md` 与 `MEMORY_INDEX.md`。

## 2026-10-12

- [归档/状态/索引] 按用户要求，将 PeakWorkshopCN 及 PeakWorkshopCNScanner 整体移到 `MOD开发/作废/`，收集 8 个专属构建目录、散落审核 JSON、原 memory、两份 profile 配置；源码、两轮原扫描报告、审核和发行文件均保留，1,518 个搬移或快照文件逐项大小/SHA256 校验一致，原路径及目标路径写入归档清单。
- [规则/待办] 两项目停止维护，旧修复、扫描、验收、发行和自动同步 profile 约定失效；重建作废六件套/current、同步根入口/总索引/待办，撤下通用文档中的旧部署流水。修改前公共文档快照完整保留；下方原履历仅作历史，不再代表活动任务。
- [运行状态] 指定 2.0.a profile 原本已无两插件 DLL/PDB/运行报告目录，仅配置残留已归档；原 PeakWorkshop `.dll.old` 未改。本轮未构建、部署或启用插件，未关闭游戏。本地 Markdown 已落盘，无外部 update_memory 工具。

## 2026-10-07 0.1.0发行文件

- [发行/状态/索引] 2026-10-07：按用户“简单的发行一版”准备 `MOD开发/PeakWorkshopCN/发行/0.1.0/`，包含PeakWorkshopCN.dll、icon.png（256×256）、英文README/CHANGELOG和manifest五件套；无ZIP、未上传。版本保持0.1.0，DLL为已验证产物3C80504A…4F4F（2,077,696字节），源/发行哈希一致；依赖BepInExPack_PEAK 5.4.75301和PeakCode-PeakWorkshop 0.2.0。README明确最新修复的完整实机/联机/性能验收待完成。

18:43左右只读检查发现此前18:19部署的profile根目录PeakWorkshopCN.dll现已不存在，原因未确认；只剩同名PDB及扫描器DLL。本轮为发行文件准备，保留外部变动，未自动恢复profile。后续构建验证后直接同步profiles的用户偏好仍有效，不能把18:19历史部署当当前文件存在的证明。

当前发行与安装状态以本节为准；下方未发行/未准备与已部署描述为各自历史阶段。本地Markdown记忆已同步，无外部update_memory工具。

## 2026-10-07 18:19部署与后续约定

- [用户偏好/部署/状态/索引] 2026-10-07 18:19用户明确要求后续DLL直接放进profiles，已取代此前不自动复制的偏好。本次已在确认PEAK退出后，备份并部署复扫修复版到 `C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/plugins/PeakWorkshopCN.dll`。版本0.1.0.0，2,077,696字节，SHA-256 `3C80504A8F0B080FA1D31F2BDDFAA5D67966DBD1722FE56E65E4CA743E914F4F`，源/目标一致；启动标记 `[rescan-fix-20261007]`。已部署，等待重启实机验收。后续本MOD构建验证完成后直接同步该profile，无需再次询问复制权限；游戏运行或DLL被占用时等待退出，插件其他启停状态仍按用户安排。 已同步当前入口、六件套、通用偏好/构建规范和开发记录；本地MD已落盘，无外部update_memory工具。

下方“未部署/不自动复制”等为此前阶段记录，不再代表当前部署状态或授权。

## 2026-10-07复扫后修复候选

2026-10-07 17:27复扫后的修复候选已完成，版本仍0.1.0。主/测试Release均0警告0错误，359项离线检查通过（与359条扫描记录是不同计数）。候选 `.build/peakworkshopcn-rescan-fixes/candidate/PeakWorkshopCN.dll`，2,077,696字节，SHA-256 `3C80504A8F0B080FA1D31F2BDDFAA5D67966DBD1722FE56E65E4CA743E914F4F`；**未部署、未实机**。profile仍为用户此前试用的 `52B45C6E…5F16`。完整结果：`MOD开发/PeakWorkshopCN/RESCAN_FIXES_2026-10-07.md`。 [实现/验证/状态/索引] 同步CN六件套/current、scanner状态引用及开发文档；旧CN七文件归档。本地MD已落盘，无外部update_memory工具。

## 2026-10-07 17:27最新运行复核

- [复核/证据/状态/索引] 2026-10-07 17:27实机复扫已复核：用户已运行新CN候选，profile/报告SHA-256均为 `52B45C6E925B10CFF1EBEE20C0909CD23B4C96607338E231037304FA9F6A5F16`（0.1.0，2,070,016字节）。日志确认28个新增UI目标、0失败；运行游戏为2.6.b，本地反编译目录仍2.6.a。359条逐项审核：100确认显示缺陷、254保留、5待语境，记录不等于独立bug。报告：`MOD开发/PeakWorkshopCNScanner/SCAN_REVIEW_2026-10-07_1727.md`。本轮只读审核、保存证据与memory，未改插件源码/配置/地图、未构建或覆盖DLL。 同步CN/scanner六件套及current、根入口/索引；359条全覆盖且绑定报告哈希，记录ModConfig警告及停顿边界。无外部update_memory工具，本地MD已落盘。

## 2026-10-07 扫描后修复候选

- [实现/验证/状态/索引] 2026-10-07 扫描后修复候选已完成，版本仍0.1.0，208项离线检查通过、构建0警告0错误。候选 `.build/peakworkshopcn-scan-fixes/candidate/PeakWorkshopCN.dll`，2,070,016字节，SHA-256 `52B45C6E925B10CFF1EBEE20C0909CD23B4C96607338E231037304FA9F6A5F16`。**未部署**，profile仍为扫描时旧CN `2FC50B1F…AA523`；用户曾明确不要自动重复制/启用，勿擅自覆盖。完整结果：`MOD开发/PeakWorkshopCN/SCAN_FIXES_2026-10-07.md`。 610构件/43材质/216物品映射，637条状态回填；同步CN六件套/current及开发文档，旧矛盾条目归档。Unity、173扩展名称与6语境仍待验。本地Markdown记忆已落盘，无外部update_memory工具。

## 2026-10-07

- [实机复核/归档/索引] 16:19接收用户扫描会话075322-7312，637条分类为129确认显示缺陷/474资源逐键待核对/28保留/6待语境确认；CN全enabled，scanner无Failure/上限。新增SCAN_REVIEW_2026-10-07及原报告/分类清单/限定日志，定位postfix覆盖、子串误伤、材质键混用和旧测试错误预期。用户已自行恢复三个插件，本轮不改代码/不覆盖DLL。重整scanner六件套/current，并同步CN及根入口/索引；本地Markdown已落盘，无外部update_memory工具。

- [用户确认/状态] 用户说明profile中的scanner/CN DLL是自己临时移走，准备游玩其他内容，明确不要重新复制；保持现有状态，候选与源码保留。此前待确认事项已解决，后续不得自动部署或启用PeakWorkshop。

- [复核/状态] 14:56发现刚部署scanner与原CN DLL都已从profile消失，原因未知；候选完整，保留外部改动并询问用户是否重复制。同步scanner/CN全部当前入口、根入口/索引、部署记录和使用说明，明确当前不算安装成功。

- [新增/实现/验证/索引] PeakWorkshopCNScanner 0.1.0：按用户要求新增独立漏译扫描MOD，限定原MOD最终IMGUI绘制，排除输入框、分级标注、有限采样/抓栈/缓存及本地HTML/JSON报告；50项离线检查通过、构建0/0，14:50:46确认游戏退出后仅部署181,248字节新DLL（1847E5EA…EE76）。原MOD当前仅.old，未启用；既有CN DLL未改，Unity实机/性能未验收。新增本MOD六件套/temp、开发说明与验证，同步根入口/索引及CN当前定位方向。无外部update_memory工具，记忆已落盘为本地Markdown。

## 2026-10-05

- [新增/修改/索引] PeakWorkshopCN术语/性能调研：新增TERMINOLOGY_PERFORMANCE_RESEARCH.md、tools/Research与8份研究明细；提取游戏866键官方表，用户确认SHORE海岸，查明方山/森蕈/天底等键；区分22个同词差异候选与真实冲突。确认字体重复遍历EditorUi314/59、WorkshopPanel296/4及字段/MarkerRef热点，记录事件/启动反射边界和优化验收计划。同步开发入口/六件套/temp/根入口/索引；12源码哈希、原/CN DLL未变，未实施优化或测实机FPS。无外部update_memory工具，本地MD已落盘。

- [新增/修改/索引] PeakWorkshopCN全MOD二次复核：新增AUDIT_RECHECK.md、tools/Recheck、audit/2026-10-05-recheck；确认初始化完成但仍2,197固定缺映射，资源显示/搜索、字段错配、回调来源、跳转边界、缓存、参数保护等R01–R15未修。纠正生成规则为907固定+93动态，补30处tr委托；同步本MOD六件套/temp及根入口/索引、开发文档。本轮只审核，插件源码/词表/DLL/config/地图未改，仍26D877...836CC；无外部update_memory工具，本地MD已落盘。

- [修改] PeakWorkshopCN IMPLEMENTATION、README/STATUS/TODO/RECENT/FILES/temp、根入口与索引：用户确认退出后，于 16:58:48 +08:00 部署既有容错修复版，版本 0.1.0.0、304,128 字节，源/目标 SHA256 26D877A2...836CC 一致、原 DLL 未变。等待重启核对初始化完成日志及多人页；同时区分历史审核基线与当前命中数，生成规则不等同于动态模板。无外部 update_memory 工具，本地 Markdown 已同步。

- [复核/修复] PeakWorkshopCN：新截图和旧运行日志显示 124 条入口跳过警告且无初始化完成记录；没有完整致命栈，具体中断位置未确认。已将方法体读取和补丁安装改为逐入口容错并完成独立构建，随后部署见上条。

- [实现/验证/同步] PeakWorkshopCN 0.1.0 第一轮补齐（已被后续容错修复版替换）：修正 Boss→DrawBosses，扩展 742 条词表和 1,000 条生成规则，接入变量字段、部分裸写显示及 MarkerRef 缓存；主项目 0/0、41 项测试通过，旧 DLL 为 303,616 字节。

- [审核/纠正/索引] PeakWorkshopCN：按用户截图及“先重新审核”要求，遍历474文件，以Roslyn/Cecil核对源码与原DLL均4,968Tr调用；固定位置3,122缺映射、非固定749无现有来源规则，确认Boss规则误挂OnGUI/实际DrawBosses，以及变量表/直接显示/泛型/缓存遗漏和词表上下文风险。新增AUDIT.md与16个CSV/JSON明细，同步六件套/temp、开发入口/首版说明和根入口/索引；本轮源码、词表、DLL、配置未改，未构建部署。

- [实现/验证/索引] PeakWorkshopCN 0.1.0：用户后续授权试用实施，已建立独立 net472 补丁并部署指定 profile，主/测试 Release 0/0、39 项测试通过，原 DLL hash 未变。补长动态模板、67条非空配置说明及字体恢复/加载字形同步；固定覆盖仍为1,081/4,204位置，实机和完整覆盖待完成。新增开发区IMPLEMENTATION，同步本MOD六件套/temp、根入口/索引；未发行打包上传，无外部update_memory工具。

## 2026-10-04

- [新增/调研/计划] PeakWorkshopCN 0.1.0：按用户要求以独立补丁中文化，确认完整界面文字及配置说明范围；核验PeakWorkshop 0.2.0英文/德文、PeakMapForge类型和2.6.a本地化链，记录Tr规模、动态/直接文本、两套字体及缓存/数字/Bridge边界。建立开发区README/RESEARCH/PLAN、独立memory六件套与temp/current，同步入口/索引。本轮仅文档，无源码、工程、构建、部署、实机验收或发行包；无专用update_memory工具，不宣称写入外部记忆服务。

## 2026-09-21

- [修改] WhereIsThing 0.1.2 发行 README/CHANGELOG 与开发 CHANGELOG：补英文玩家名娱乐用途、晚加入缺历史记录、仅显示物品名/距离的声明；核对投掷匹配与昵称解析代码，同步该 MOD README/RECENT/DECISIONS/temp 及索引。

- [规则/修订] 按用户纠正，四 MOD 发行文案恢复英文和上一版排版；README 明确加入各自版本 What's new，CHANGELOG 同步英文条目、保留历史。修正 common/00、05 的旧中文偏好，同步各 MOD RECENT/DECISIONS/temp、索引和结果记录。DLL/图标/旧目录及 ZIP 未改。

- [修改/索引] 按用户新指示准备四 MOD 新版发行目录（0.2.5/1.0.5/0.1.2/1.0.4），同步中文 README、完整历史 CHANGELOG、manifest、图标和最终 DLL；覆盖定位 MOD 的非 ModConfig 改动，不生成 ZIP、不上传。同步六件套、临时摘要、入口/索引/待办与结果记录，旧版目录原样保留，完整实机仍待验收。

- [实现/验证] 四 MOD ModConfig 更新完成：PlayersInfo 0.2.5、WhySoLaggy 1.0.5、两个定位 MOD 保持 0.1.2/1.0.4。Release 均 0/0，23 项测试通过且无跳过，最终 DLL 已部署原 profile；新增 INTEGRATION_RESULT 并同步各 MOD 六件套/临时摘要/索引。完整 UI 实机待验收，历史发行和 ZIP 未修改。

- [新增] `mods/ModConfigDiagnostics/INTEGRATION_PLAN_2026-09-21.md`：四 MOD 的 ModConfig 1.8.2 / UI 1.7.2 调研与计划，明确重注册、菜单迁移、语言委托字段、UI 归属、枚举显示与验证边界。
- [计划/索引] 同步四 MOD 的 TODO/temp、全局待办、通用规范最新入口和索引；PlayersInfo 计划升 0.2.5、WhySoLaggy 计划升 1.0.5，两个定位 MOD 保持 0.1.2/1.0.4。源码、实际版本、DLL 和发行包未修改。
- [规则] 当前没有专用 update_memory 工具；上述工作区 Markdown 为本轮已落盘记录，不宣称写入外部记忆服务。

## 2026-09-20

- [修改] WhereIsThing按用户要求Canvas排序32700→20000，保留窗口交互Raycaster；开发changelog/状态/决策/近期/临时摘要/索引已同步，0.1.2 Release构建0警告0错误并部署测试profile，未打包。

- [修订] WhereIsMyAmulet远处文字变大反馈：清除屏幕投影Z、关闭TMP自动字号，1.0.4普通Release构建0警告0错误并部署；同步状态/待办/决策/摘要/索引，实际效果待用户复测。

- [验证/修订] WhereIsMyAmulet用户最终对照确认30000失败、20000成功；固定20000并重新编译部署1.0.4（0警告0错误），同步状态/决策/临时摘要/索引，覆盖下方先前“仅Manual mode”的结论。

- [更新] WhereIsMyAmulet用户确认Manual mode为下拉禁用原因；按要求恢复Canvas排序30000，移除临时探针，普通1.0.4 Release构建0警告0错误并部署。同步六件套/临时摘要/索引，30000效果待复测。

- [修改] WhereIsMyAmulet六件套、temp/current和索引：记录1.0.4 TMP优化与TFA UI故障仍未解决，撤回排序已修复/Manual mode误判；限量只读诊断版已部署，等待复现报告。发行1.0.3及ZIP未变。

## 2026-09-12

- [验证] StateKeeper归因优化最终79项通过、无跳过；12局Runs的1306块只读回放（其中一局缺6块）。备份后同步profile双路径DLL，未重打包历史ZIP；`STATUS`/`temp/current`/研究文档已记录hash和部署边界。

- [StateKeeper] analysisVersion7使用归因修订：组级分类、原单位资源汇总、使用/流转视图，补测试SDK；新增`research/USE_RULES_2026-09-12.md`，同步四件套/状态/TODO/临时摘要/索引。更正此前整份计划已完成、15局均完整以及入口耗时可排除卡顿的说法。

- [结构] 为各 MOD 增加 `STATUS.md` / `TODO.md`，统一临时摘要为 `temp/current.md`，旧记录移入 `temp/archive/`。
- [归档] DreamyAscent 研究资料移入 `archive/`，StateKeeper 长篇调研移入 `research/`，旧根待办保存至 `archive/TODO-2026-09-09.md`。
- [修复] 更新 StateKeeper 当前状态、根 README、MEMORY_INDEX 和通用协作规则，消除已实现功能仍被标记为未实现的冲突。

## 2026-09-09

- [新增] `mods/ModConfigDiagnostics/` 四件套、`PLAN.md` 和 `temp/2026-09-09.md`：记录 0.1.0 只读诊断能力、真实 profile 报告、`LOC: 0` 的原版 `SettingsCell`/`LocalizedText row=0` 证据、公共依赖根修复建议和活动 UI 复测边界。
- [修改] `common/08_ModConfig本地化与安全集成规范.md`、`TODO.md`：加入 PEAK 2.4.b / ModConfig 1.8.0 / PEAKLib.UI 1.7.0 的 `LOC: 0` 修复顺序，锁定 PlayersInfo/Lantern 全局 `RefreshCache()` 清理、五个 MOD新版菜单类型迁移和 Harmony 方法去重。
- [索引] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`：加入 ModConfigDiagnostics 项目、报告入口、修改建议和当前未实施代码修复状态。
- [规则] 当前会话没有专用 `update_memory` 工具；工作区 memory Markdown、索引、TODO、临时摘要和本变更日志是本次可用的权威记忆记录。
- [StateKeeper] 将项目与发行包中的 `README.md`、`CHANGELOG.md` 全部改为英文，并通过构建脚本同步发行目录与 `StateKeeper-0.1.0.zip`；仅更新文档，DLL逻辑和版本未变。
- [StateKeeper] 修复英文行操作截断和重命名不显示：通过UnityPy读取实际模板确认GUIManager.Resume持久监听及PauseMenu排序204，移除克隆监听和弹窗独立低排序；真实字形宽度校验通过。更新四件套、09-09temp、索引与TODO，64测试通过，0.1.0包/profile已更新；实机待重启确认。

## 2026-09-08

- [StateKeeper发布] 按用户后续要求完成0.1.0发布前自审和本地ZIP；新增RELEASE_AUDIT文档并同步四件套/索引/TODO。移除废弃收藏/图表分支和参数，修复Enabled=false补丁仍写事件与默认性能日志；64项测试通过、profile已部署。保留用户英文创作缘由；未上传Thunderstore、未冒充Unity实机验收。
- [StateKeeper] 新增 `mods/StateKeeper/REPORT_REBUILD_2026-09-08.md` 与当日temp，更新四件套、归因历史提示、入口/索引/TODO。当前schema3/collectionRevision3/analysisVersion5，62项测试与七局只读回归通过，Release已部署。
- [更正] 最新局有6进度点/127时间回退；14条死亡观察对应8确认和6重复，11130m来自死亡暂存点漂移。撤回“无山段目录/算法无需更新/已排除StateKeeper卡顿”结论，原文保留并标失效。
- [边界] 六页复盘、搜索/命名/比较已接入；Unity分辨率、输入法/控制器、短时采集恢复和真实主线程开销未验收，不要求重录两小时，不修改原始录局。

## 2026-09-07

- [修改] `mods/PlayersInfo/README.md`、`FILES.md`、`RECENT.md`、`TODO.md`、`MEMORY_INDEX.md`、`README.md`：记录 PlayersInfo `0.2.4` 试发行目录/ZIP 已生成，`0.2.3` 发行目录保留为历史版本，并补充骸骨之书骸骨队友应不受 `dead` 过滤影响的待实机验证结论。
- [新增] `mods/PlayersInfo/temp/2026-09-07.md`：记录 0.2.4 试发行产物、DLL/ZIP hash、changelog 保留历史条目，以及骸骨之书影响判断。
- [规则] 当前会话没有专用 `update_memory` 工具；工作区 memory Markdown、索引、TODO、临时摘要和本变更日志是本次可用的权威记忆记录。

## 2026-09-06

- [修改] `mods/StateKeeper/PLAN.md`、`DECISIONS.md`、`RECENT.md`、`README.md`、`TODO.md`：重新复核五局 StateKeeper 数据，将第一版分析范围确定为物品栏差分、位置/距离和体力变化区段；加入物品流转置信度、双时间轴、无效坐标过滤和稳健距离统计规则，复杂评分继续暂缓。

- [补全] `mods/StateKeeper/PLAN.md`：归档此前的一局结束基准、采集字段、现有样本异常、对其他客机影响、未来分析形式，以及暂不实现综合评分/最佳队友/复杂战术评级的边界。
- [修改] `StateKeeper` / `PEAK-MAP` 匿名提交方案：从严格全量清洗调整为适度脱敏；界面使用每次提交重新生成的“玩家 A/B/C”，技术层删除账号/连接标识和 GUID，并粗化时间、距离、位置，默认不上传原始详细数据。
- [补档] `mods/StateKeeper/PLAN.md`、`RECENT.md`、`README.md`：归档此前完整功能边界、数据模型、性能优化、验收矩阵、5 局样本统计、时间轴异常和“基础分析先行、评分/战术评级暂缓”的结论。
- [新增] `mods/PEAK-MAP/PLAN.md`：把此前网站改造分析整理为独立实施计划，覆盖 API、Supabase 表、私有 R2、适度脱敏 schema、限流/压缩炸弹防护、删除令牌、关闭机制和回归验收。
- [新增] `mods/StateKeeper/PLAN.md`：记录 `STATE KEEPER` / “状态分析”后续计划，包括整体 JSON 合并、独立合并/分析进度、双语 ESC 面板、面板收藏和性能边界。
- [新增] `mods/PEAK-MAP/` 四件套：记录网站承接 StateKeeper 自愿匿名提交的独立 API、Supabase 元数据、私有 Cloudflare R2、双重脱敏和可关闭开关方案。
- [修改] `mods/StateKeeper/README.md`、`DECISIONS.md`、`FILES.md`、`RECENT.md`、`TODO.md`、`MEMORY_INDEX.md`、`README.md`：将展示名称、碎块合并、F8 移除、双语面板和匿名上传计划同步到 memory；明确本轮未修改源码和发行包。

- [修改] PlayersInfo 版本从 `0.2.3` 升至 `0.2.4`：同步插件常量、项目版本和程序集版本；profile DLL 重新构建为 `0.2.4.0`。
- [修改] `mods/PlayersInfo/`、`README.md`、`mods/README.md`、`MEMORY_INDEX.md`、`TODO.md`：记录 0.2.4 死亡玩家队友条排除修复、profile 测试状态和 0.2.3 发行目录未覆盖边界。

- [修改] `mods/PlayersInfo/` 四件套：同步 PlayersInfo `0.2.3` / PEAK `2.4.b` 的三档异常图标显示、死亡/晕倒距离过滤、零体力饥饿倒计时居中、统一 `0.25s` 低频刷新和 debug 日志门控决策。
- [新增] `mods/PlayersInfo/temp/2026-09-06.md`：记录 0.2.3 的实现范围、构建产物、日志审计结果和仍待实机验证的边界。
- [修改] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`、`TODO.md`：将 PlayersInfo 当前状态从 0.2.1 更新为 0.2.3 / PEAK 2.4.b，并把旧 2.1.a 条目标为历史验证记录。
- [验证] PlayersInfo Release 构建为 `0 warnings / 0 errors`；profile 与 `发行/0.2.3` DLL 版本均为 `0.2.3.0`、大小 `98304` 字节，SHA-256 为 `4DED67C58AC5F3AF6D56B172340E9F9006D298DC481F255141A8BD76EBC9C60F`。当前发行目录包含 DLL、README、CHANGELOG、manifest、icon 和 ZIP。
- [审计] 查看当前 BepInEx 日志未发现 PlayersInfo warning/error；约 `5992` 条旧 `[PI-DIAG]` 来自 debug 门控前版本，`WhySoLaggy` RPC 噪声和缺失 `quicksave.peak` 错误与 PlayersInfo 无关。当前仍需 PEAK 2.4.b 干净会话功能验证。
- [规则] 当前会话没有专用 `update_memory` 工具；工作区 memory Markdown、索引、TODO、临时摘要和本变更日志是本次可用的权威记忆记录。

- [新增] `mods/StateKeeper/` 四件套和 `temp/2026-09-06.md`：记录 StateKeeper 0.1.0 的采集范围、RunId/存储决策、性能优化、旧数据迁移和实机数据调研结果。
- [修改] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`：加入 StateKeeper 项目入口、四件套索引、当前重点和临时恢复入口。
- [修改] `TODO.md`：加入 StateKeeper 的长时间多人性能、时间倒退、角色生命周期和精确分块封存待办。
- [规则] `StateKeeper` 正式发布不会再改名；本机旧数据已一次迁移，运行时代码不保留旧目录兼容层，发行草稿暂不更新。
- [修改] `mods/WhereIsThing/`：记录 ItemSpawnerEnhanced 分类审计、PEAK 2.4.b 资源核对、51 项精确 prefab 覆盖和正式测试 profile 构建结果。
- [新增] `mods/WhereIsThing/temp/2026-09-06.md`：记录 WhereIsThing `0.1.2` / `0.1.2.0`、测试 DLL 大小与 SHA-256，以及未更新发行目录、未创建 ZIP 的边界。
- [索引] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`、`TODO.md`：同步 WhereIsThing 当前测试状态和后续实机验收重点。

## 2026-09-04

- [修改] `MOD开发/WhereIsThing/`：将测试版本从 `1.0.3` 调整为 `0.1.2`，同步 BepInEx 插件常量、项目版本、程序集版本和开发 changelog，并重新编译测试 DLL（`0.1.2.0`，0 warnings / 0 errors）。
- [修改] `mods/WhereIsThing/RECENT.md`、`DECISIONS.md`、`PLAN.md`、`README.md`、`FILES.md`：同步 WhereIsThing `1.0.3` / PEAK `2.4.b` 测试状态，记录放置 prefab 来源索引、绳索与蘑菇 owner 规则、系统目标排除、有限重试、构建结果和发行边界。
- [新增] `mods/WhereIsThing/temp/2026-09-04.md`：保存 2.4.b 当前停点、profile 测试 DLL hash、未发行状态和房主/客户端验收入口。
- [修改] `TODO.md`：将旧 2.1.a 通用待办替换为 2.4.b 放置目标正例、系统目标负例、owner、生命周期和可选性能验收矩阵。
- [索引] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`：将 WhereIsThing 当前状态更新为 `1.0.3` / PEAK `2.4.b` 测试中，并保留 0.1.x/2.1.a 内容作为历史。
- [规则] 当前会话没有专用 `update_memory` 工具；工作区 `memory` Markdown 知识库及其索引、TODO、临时摘要和本变更日志是本次可用的权威记忆记录。

## 2026-08-31

- [新增] `mods/OldPC/` 四件套：记录 0.0.1 本地旧电脑视觉模式、望远镜清晰模式、网络边界和未完成验收。
- [修改] `mods/WhereIsMyAmulet/` 四件套：更新为 1.0.3，记录 Scout Statue 槽位/类型映射修复、距离文字间距、实际 profile 路径、发行 DLL hash 和惊喜模式未实现状态。
- [修改] `mods/WhySoLaggy/` 四件套：更正 1.0.4 已建立发行包，补充发行 DLL/ZIP hash、18 项测试源码现状和未提交本地化测试改动风险。
- [新增] `mods/WhereIsMyAmulet/temp/2026-08-31.md`、`mods/WhySoLaggy/temp/2026-08-31.md`：保存当前版本、发行产物和剩余验收入口，并修正旧临时记录中的过时 hash/测试数量表述。
- [修改] `README.md`、`mods/README.md`、`MEMORY_INDEX.md`、`TODO.md`：加入 OldPC，更新 WhereIsMyAmulet/WhySoLaggy 状态，并保留 WhereIsThing 原样不动。

## 2026-08-29

- [修改] `mods/WhySoLaggy/FILES.md` / `RECENT.md` / `temp/2026-08-28.md`：构建输出改为 r2modman `2.0.a` profile，并记录 1.0.4 DLL 版本、大小和哈希。
- [修改] `mods/WhySoLaggy/README.md` / `RECENT.md` / `DECISIONS.md` / `FILES.md`：同步 1.0.4 的 PEAK 2.3.a 全量修复、版本链、网络归因、日志/Profiler/生命周期决策、测试结果和建议开关。
- [新增] `mods/WhySoLaggy/temp/2026-08-28.md`：记录 1.0.4 当前停点、禁止回退项和双客户端实机验收入口。
- [修改] `TODO.md`：移除已完成的默认开关调查，新增 1.0.4 双客户端归因、队列、单记录和卸载重载验收待办，并锁定验收前不发布。
- [索引] `README.md` / `MEMORY_INDEX.md` / `mods/README.md`：WhySoLaggy 更新为 1.0.4 开发维护、PEAK 2.3.a 基线和待双客户端验收状态。
- [规则] 当前会话未提供专用 `update_memory` 工具；已完成所有可用的本地 MD、索引、TODO、临时记录和变更日志同步。

## 2026-08-20

- [WhereIsThing] 完成 `发行/0.1.1` 非 ZIP 发行目录，包含 DLL、README、CHANGELOG、manifest 和 icon；发行 DLL 与 `2.0.a` profile 产物版本/hash 一致。
- [WhereIsThing] 0.1.1 发行说明补充护符雕像碎片范围和 ModConfig 安全本地化修复。

## 2026-08-19

- [新增] `common/08_ModConfig本地化与安全集成规范.md`：统一说明 section/key 本地化、禁止全局缓存重建、生命周期、迁移步骤和验证标准。
- [修改] `mods/WhereIsThing/DECISIONS.md`：更正 ModConfig 决策，明确只刷新自身描述和当前 UI，不得刷新全局注册缓存。
- [修改] `MEMORY_INDEX.md` / `TODO.md`：加入 ModConfig 安全规范入口和其他 MOD 迁移待办。

## 2026-08-18

- [修改] `mods/WhereIsThing/`：清理已完成的发布前素材准备记忆，同步 0.1.0 已发布状态、发行包路径和后续反馈收口重点。
- [修改] `README.md` / `MEMORY_INDEX.md` / `mods/README.md` / `TODO.md`：WhereIsThing 从“待发布”改为“0.1.0 已发布”，移除发行包制作待办。
- [删除] `mods/WhereIsThing/temp/2026-08-18.md`：删除仅用于发布前素材准备的临时记录，避免后续误当待办。
- [规则] 当前会话未提供专用 `update_memory` 工具；已按本地 MD、索引、TODO 和变更日志完成可用同步。

## 2026-08-17

- [PlayersInfo] 完成 `发行/0.2.1` 非 ZIP 发行目录：包含 DLL、manifest、简洁完整的 README/CHANGELOG 和 icon；发行 DLL 与 profile 产物版本/hash 一致。
- [PlayersInfo] 根据清晰截图定位最后的重叠来自队友 `BarAffliction.isPetrify` 克隆，而非 `extraBar*` 本体；队友不再克隆石化上限图形，普通异常条保留，石化后的额外体力上限继续通过右侧 `current/cap` 分母显示，并重新构建部署 `0.2.1`。
- [PlayersInfo] 用户确认红框内是本机主体力条与队友图形额外体力条重叠，不是右侧 `current/cap`；现在仅从队友克隆树内按字段和明确 `Extra*` 名称移除额外条、外框、图标和光晕，保留 `current/cap`、主体力条、异常条、物品栏和喷气背包燃料条，并重新构建部署 `0.2.1`。
- [PlayersInfo] 修复部分克隆把本地原版 `BarAffliction` 当作队友组件销毁，导致额外体力物品在 `GUIManager.bar.ChangeBar()` 中断、进度完成却不生效的问题；新增克隆根所有权检查和队友异常条显式复制，并完成 `0.2.1` 重新构建部署。
- [PlayersInfo] 本地额外条已恢复原版布局后，将整体 HUD 的 `Display.OffsetY` 默认值恢复为 `0`，并删除底部锚点 `0 -> 138` 的自动迁移；已有用户自定义偏移不覆盖。
- [PlayersInfo] 额外条实机确认完成后，移除临时 `[LocalExtraRuntime]` 采样和未调用的手动尺寸接管方法，恢复安静日志。
- [修改] `mods/PlayersInfo/README.md` / `RECENT.md` / `DECISIONS.md` / `FILES.md`：记录本地额外体力条恢复 PEAK 原版层级和运行时缩放控制，当前值只在绿色填充内部显示；明确观战目标、队友额外图形条抑制和紧凑喷气背包燃料条均保留。
- [新增] `mods/PlayersInfo/temp/2026-08-17.md`：保存本轮源码证据、方案取舍、构建部署状态和实机验证入口。
- [修改] `TODO.md`：新增本地额外条缩放/黑边/闪电图标/石化 containment/current-only 数值、观战目标、队友额外条隐藏及燃料条回归验证，并记录验证后清理临时日志。
- [索引] `README.md` / `MEMORY_INDEX.md` / `mods/README.md`：同步 PlayersInfo 2026-08-17 当前状态和最新临时记忆入口。
- [规则] 当前会话未提供专用 `update_memory` 工具；已完成所有可用的本地 MD、索引、TODO 和变更日志同步，后续若工具恢复需补同内容的内存实体更新。

## 2026-08-16

- [PlayersInfo] 最终确定额外体力显示规则：本地额外条固定在主体力条下方并修正外框/填充重叠，去掉独立的 `40/100` 外层文字，内部正常与石化数值保留；队友主体力条、主体力数值和异常条保留，额外图形条不显示，仅在安全侧显示无 `+` 的 `当前/上限`（含 `0/上限`）。底部 HUD 默认 `OffsetY=138`，仅迁移旧的精确零值。
- [PlayersInfo] 同步 0.2.1 最新实现到 memory：稳定 ID 固定绑定队友体力条、统一 `observedCharacter -> localCharacter` 显示目标、独立 `TeammateBarAffliction`、本地饥饿倒计时、队友耐久进度条、熟食图标颜色和 TMP 实际宽度布局。
- [PlayersInfo] 同步队友背包类型显示：根据实际容量显示无背包/两格滑稽背包/四格普通背包，新增可选喷气背包燃料显示；沿用 `Display.EnableInventoryRow` 配置键，将旧布尔值迁移为 `Disabled` / `ContentsOnly` / `ContentsAndJetpackFuel`，不影响其他配置。
- [PlayersInfo] 更正并落实 DLL 输出规则：`PlayersInfo.csproj <OutputPath>` 已改为 `C:\Users\Administrator\AppData\Roaming\r2modmanPlus-local\PEAK\profiles\2.0.a\BepInEx\plugins\`，后续 PlayersInfo 编译直接写入 profile，不再输出到测试环境或依赖手动复制。
- [规则] 更新 `common/02_工程与构建规范.md`：以后实际使用某个 MOD 时再将其 DLL 输出切换到 2.0.a profile；本轮不批量修改其他 MOD 的项目文件。

## 2026-08-14

- [新增] `WhereIsThing`：建立 PEAK 2.1.a 多物品位置显示 MOD 的 memory 四件套和临时恢复入口，记录动态 ItemDatabase、游戏内 Localization、类别初稿、快捷键、窗口边界和实机待办。
- [新增] `MOD开发/WhereIsThing`：完成 0.1.0 基础工程、物品选择窗口、实时标签、常驻/计时显示和配置持久化；Release 构建通过，0 warnings / 0 errors，尚未制作发布包。
- [修改] `WhereIsThing` 构建输出：从工作区测试环境切换到 `r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/plugins`，并同步使用该 profile 的 BepInEx 引用。
- [修改] `WhereIsThing`：合并同名 itemID 组，接入 `Luggage.ALL_LUGGAGE`，新增地面/手持/背包/行李箱范围复选框，细化分类，改为自适应多列窗口，并在窗口存续期间接管鼠标指针；Release 构建继续为 0 warnings / 0 errors。
- [修改] `WhereIsThing`：目录首次加载时将旧配置命中的单个同名变体扩展为完整选择组，避免旧配置出现显示组与实际扫描不一致。

- [PlayersInfo] 修复 0.2.0 发布前两个 HUD 问题：本地额外体力条不再被队友条布局组排到面板底部，改为跟随本地主条安全侧；死亡状态清空并隐藏本地/队友体力、额外体力和异常百分比文字，避免旧数值重叠。Release 构建 0 警告 0 错误；loose DLL 已更新，现有 zip 仍是修复前版本且按要求未重打。
- [PlayersInfo] 准备 0.2.0 发布：默认 HUD 锚点改为左下角；旧版保存的左上角配置启动时迁移到左下角，其余锚点保留；版本链、发行说明和 loose release 文件已同步，未生成 zip；Release 构建 0 警告 0 错误。
- [新增] `common/07_PEAK版本与反编译基线.md`：记录 PEAK 2.1.a 相对 2.0.a 的 16 个业务级变化、现有 MOD 兼容结论和 AntiSphere/邀请/存档待验证风险；同步入口、索引和根 TODO。
- [PlayersInfo] Changed local and teammate extra-stamina text to show current/cap (`+current/cap`), using the game's petrify-aware cap formula. Release build passed 0/0; release package awaits in-game verification.
- [PlayersInfo] Reviewed PEAK 2.1.a source and the installed game assembly. HUD, stamina, petrify, character sync, and inventory APIs used by PlayersInfo remain compatible; baseline Release build passed 0/0, with no source change required.
- [PlayersInfo] Reviewed PEAK 2.0.a decompiled changes and updated compatibility: petrify bars read `CharacterData.petrifyAmount`, extra stamina keeps the game's petrify-clamped value, teammate inventory uses the new `BackpackSlot.IsEmpty()` API, and a default stable teammate-bar ordering mode was added. Release build passed 0/0; release package awaits in-game verification.

## 2026-07-30

- [PeakMapBrowser] 发布 `0.1.1`：同步 `.csproj`、BepInEx 插件版本、发行 manifest、README、CHANGELOG 和 API 文档；构建 `0` warnings / `0` errors，生成 `wuyachiyu-PeakMapBrowser-0.1.1.zip`。
- [PeakMapBrowser] 记录 DPAPI 加密 refresh token、内存 access token、自动刷新和服务端退出接口；线上 `https://peakmap.top/api/auth/sign-out` 已验证存在，空请求返回 `401` 和 `Cache-Control: no-store`。

## 2026-07-23

- [新增] `mods/PeakMapBrowser/`：补齐 README / RECENT / DECISIONS / FILES 和 `temp/2026-07-23.md`，同步账号、个人地图、上传归属、点赞规则、当前 UI 状态和构建输出。
- [规则] `PeakMapBrowser`：记录用户明确暂缓 UI 框架重构，当前继续使用 IMGUI；后续 UI 方案只作为待评估的 uGUI + TextMeshPro，不得自动实施。
- [修改] `memory/README.md` / `mods/README.md` / `MEMORY_INDEX.md`：加入 PeakMapBrowser 入口、读取顺序和最新临时记忆路径。
- [修改] `TODO.md`：新增 PeakMapBrowser 的实机验证、线上迁移确认和后续发布待办。

## 2026-06-04

- [PlayersInfo] 更新记忆状态快照：新增 `mods/PlayersInfo/temp/2026-06-04.md`，记录 0.1.1 当前 DLL 已含 2026-05-24 临时体力数字裁切修复、2026-05-30 发布文档已同步。
- [PlayersInfo] 同步更新 `mods/PlayersInfo/README.md` / `RECENT.md` / `FILES.md` / `TODO.md` 和根 `TODO.md`：确认 `发行/0.1.1/wuyachiyu-PlayersInfo-0.1.1.zip` 已存在，大小 `158802`，zip 内 README/CHANGELOG 含临时体力裁切修复说明，发布 DLL 与测试环境 DLL 哈希一致。
- [索引] 同步更新根 `README.md`、`MEMORY_INDEX.md` 和 `mods/README.md`：PlayersInfo 当前状态从旧 0.1.0/5-21 摘要更新到 0.1.1 最新记忆入口和已打包发布状态。

## 2026-05-30

- [TerrainCustomiserCN] 更新四件套到 `0.1.2` 发布状态：记录对应原版 `TerrainCustomiser 0.3.2`、主 DLL 版本纠正、Collector `0.1.1`、发布包路径和构建 0/0。
- [TerrainCustomiserCN] 记录原版 0.3.2 同步项：地图保存目录改为 `%USERPROFILE%\AppData\LocalLow\LandCrab\PEAK\TerrainCustomiser\Map Saves`，并同步 Caldera/Volcano 自定义变体修复。
- [TerrainCustomiserCN] 记录 `.json.old` 策略：只在机场开始游玩列表中只读显示和读取，编辑器与 `MapSerializer.SaveFiles` 仍只处理正常 `*.json`，不自动复制、改名、删除或迁移。
- [TerrainCustomiserCN] 记录最新漏翻处理：`Spires -> 尖塔`，Collector 继续只输出 `TerrainCustomiserCN_missing_translations.tsv`。
- [新增] `mods/TerrainCustomiserCN/temp/2026-05-30.md`：作为本轮 0.3.2 差异复核、0.1.2 同步、保存路径和发布文档状态的压缩恢复入口。
- [索引] 同步更新根 `README.md`、`MEMORY_INDEX.md`、`mods/README.md` 和 `TODO.md`：TerrainCustomiserCN 当前状态从 0.1.0 更新为 0.1.2，对应原版 0.3.2。

## 2026-05-24

- [DreamyAscent] 按用户要求将 DreamyAscent 标记为永久暂停/归档：新增 `mods/DreamyAscent/temp/2026-05-24.md`，并更新 DA `README.md` / `RECENT.md` / `DECISIONS.md`，说明除非用户明确恢复，否则不再继续功能、日志、构建、诊断或 TODO。
- [索引] 同步更新根 `README.md`、`MEMORY_INDEX.md`、`mods/README.md` 和 `TODO.md`：DreamyAscent 从当前重点改为暂停/归档，旧待办冻结为历史资料。

## 2026-05-23

- [新增] `mods/TerrainCustomiserCN/`：补齐 README / RECENT / DECISIONS / FILES 四件套和 `temp/2026-05-23.md`，记录 TerrainCustomiserCN 0.1.0 中文 UI 版、对应原版 TerrainCustomiser 0.3.0、联机/存档兼容策略、Collector 漏翻收集和发布包状态。
- [索引] `README.md` / `MEMORY_INDEX.md` / `mods/README.md`：加入 TerrainCustomiserCN 入口、临时记忆路径、当前发布状态和后续接手顺序。
- [修改] `TODO.md`：新增 TerrainCustomiserCN 后续漏翻、原版版本对应、第四关原版 BUG、发布包检查和原版更新复核待办。
- [澄清] `TerrainCustomiserCN`：明确当前项目是 2026-05-23 新建中文 UI 版，不要和 2026-05-12 的旧 `TerrainCustomiserCN -> DreamyAscent` 改名历史混淆。

## 2026-05-21

- [PlayersInfo] 修复配置审查发现的问题：`EnableStaminaBar` 现在真实控制队友条，`Anchor` / `OffsetX` / `OffsetY` 现在应用到 HUD 布局，RetainOnLoss 不再突破 `MaxNearbyCount`，coordinator 销毁时解绑 tracker 事件。配置分区合并为 `Display` / `Advanced`，启动时迁移旧分区值；新增可选 `ModConfigLocalization`，检测到 PEAKLib.ModConfig 且语言为中文时本地化配置分区/选项/描述，无 ModConfig 时静默跳过。Release 构建 0/0，DLL 输出到测试环境，更新 PlayersInfo memory 与 0.1.1 发行 README/CHANGELOG，未重打 zip。
- [DreamyAscent] 今日任务收尾并新增压缩恢复入口：创建 `mods/DreamyAscent/temp/2026-05-21.md`，记录官方 `Generate Segment` 零输出保底恢复、构建部署状态、下一次 Jungle/Roots/Snow 复测日志字段，以及 Beach 地形材质仍未解决且不得恢复失败旧方案。同步更新根 `README.md`、`MEMORY_INDEX.md`、`TODO.md`、DreamyAscent `README.md` / `RECENT.md` / `DECISIONS.md` / `FILES.md` 日期和索引。

## 2026-05-20

- [DreamyAscent] 官方 `Generate Segment` 增加零输出保底恢复：selected PropSpawner/Line/Sphere 执行前先把直接子物体移入隐藏备份根，执行后仅对“原本有子物体、生成后为 0”的 step 恢复旧物体，防止 Jungle/Roots/Snow 被清空；同时新增 `zero-output PropSpawner diagnostics`，记录 ray/constraint/material 采样。Release 构建 0 警告 0 错误，DLL 已覆盖 terrain profile，大小 `421376`。
- [DreamyAscent] 根据最新日志继续收窄官方 root pipeline：完整异常关键词没有出现，说明 Props 为空不是 catch 吞异常，而是 `PropSpawner.Execute()` 正常执行后生成 0。`RunOfficialSegmentRootLevelGeneration()` 现只执行 `groupersToGenerate` 导出的 selected steps，不再从 segment root 扫 `activeSteps`；按 owning `PropGrouper.timing` 分 Early/Late，并在清理后、Early/Late 之间 `Physics.SyncTransforms()`。临时输出目录构建 0/0；正式覆盖 r2modman profile 失败仅因 PEAK 仍运行并锁定 `DreamyAscent.dll`，需关游戏后重跑 Release build。
- [DreamyAscent] 按最新日志继续加固诊断：root-scoped pipeline 已加载，但 Snow/Roots 仍存在 prop groups 归零且没有可用 caught exception stack。`DaRuntimeEditService` 生成链相关 catch 已从 `ex.Message` 改为完整 `Exception.ToString()`，反射 `TargetInvocationException` 会展开内部异常堆栈；LevelGen clear/execute/go 和 grouper validate 的 OnceWarn key/message 加入 hierarchy path，避免同类型 `PropSpawner` 只记录第一处。Release 构建 0/0，DLL 大小 `410112`。
- [DreamyAscent] 修复官方 `Generate Segment` 的 piecemeal child-grouper 生成问题：复查确认运行时加载的是新版 Snapshot V2，JSON 不缺 Jungle/Roots/Snow 的生成步骤；真正风险是逐个 child `PropGrouper.RunAll(true)` 会让父子 grouper 互相清理。`RunOfficialSegment()` 现优先使用 segment root 范围内的 selected-grouper pipeline，只执行当前 baseline/skip policy 允许的 groupers：selected Early steps -> `AfterCurrentGroupTiming` deferred -> selected Late steps -> deferred，保留整段 runtime item/rope preclean/postrefresh 和 PhotonView ID 分配。Release 构建 0/0，DLL 更新时间 `2026/5/20 21:39:17`。
- [DreamyAscent] 继续修复官方 `Generate Segment` Late supplement：日志证明 inactive-safe 父链收集已生效，但 `Go()` 补跑仍让 Roots/Snow 多个 PropSpawner/DecorSpawner 归零。`RunLateStepsAfterOfficialRunIfNeeded()` 已改为贴近原版 `PropGrouper.RunAll` Late 阶段：调用 `LevelGenStep.Execute()`、按 `DeferredTiming` 收集 `IDeferredStep`，最后统一执行 `DeferredStepTiming.AfterCurrentGroupTiming`；日志新增 `deferredAfterGroup=<n>`。Release 构建 0/0，DLL 更新时间 `2026/5/20 20:57:50`。
- [DreamyAscent] 修复 Jungle 官方 `Generate Segment` 仍空的问题：最新日志确认新 DLL 已加载但 `Pops_Plat` / `Props_Wall` 仍 `lateSupplementSteps=0`，根因从外部 postfix guard 进一步收窄为 Late step 收集依赖 `GetComponentInParent<PropGrouper>()`，在 inactive 父层级下拿不到最近 grouper。`DaRuntimeEditService` 已改为手动沿 `Transform.parent` 查找最近 `PropGrouper`，官方生成仍保持整段 preclean、Early-before-Late、`RunAll(true)` 后 Late `Go()` supplement、整段 postrefresh。Release 构建 0/0，DLL 更新时间 `2026/5/20 0:09:54`；下次需实机复测 Jungle 日志 `lateSupplementSteps>0` 和 `itemSpawners>0`。
- [DreamyAscent] 收口今日状态并同步 memory：Beach 椰子/物品正常；Beach 地形材质仍未解决，失败的 post-generation material modifier replay 和 custom placement child-scale sync 已按用户要求退回。更新 `README.md`、`MEMORY_INDEX.md`、`TODO.md`、`mods/DreamyAscent/README.md`、`RECENT.md`、`DECISIONS.md`、`FILES.md` 和 `temp/2026-05-20.md`。

## 2026-05-19

- [规则] 新增每个 MOD 的临时思考记忆规则：`mods/<ModName>/temp/YYYY-MM-DD.md` 记录阶段性判断；每形成 3 次明确判断追加摘要；上下文压缩、会话中断或换 AI 后先读最新临时 MD，再读正式四件套。
- [新增] 为 `DreamyAscent`、`ItemInfoCN`、`Lantern_ShootZombies_Night`、`PlayersInfo`、`WhySoLaggy` 初始化 `temp/2026-05-19.md`，作为压缩恢复入口。
- [索引] 同步更新 `README.md`、`MEMORY_INDEX.md`、`common/01_协作与记忆规则.md`，把临时思考记忆区加入读取顺序、目录职责和归类规则。

## 2026-05-18

- [DreamyAscent] 修复官方模板生成本段清空 Props 组：日志确认 Beach `PlateauProps/WallProps` 在 baseline 命中且 runtime refs 完整时从非 0 变 0，根因是 1.62.a `PropGrouper.RunAll()` 可见路径只执行 Early steps，Late steps 被收集但未执行。`DaRuntimeEditService` 现对 `PropGrouper.timing == Late` 使用替代 Late pipeline（`ClearAll` -> Late `LevelGenStep.Execute` -> `AfterCurrentGroupTiming` deferred -> 可选 validate），Early grouper 仍走原版 `RunAll(true)`；同时生成按钮前释放预览隔离。Release 构建 0 警告 0 错误，DLL 已同步到 terrain profile。复测需新开/新图，旧 DLL 已清成 0 的场景不能作为干净基准。
- [DreamyAscent] 为官方生成链添加临时 trace：`RunSegment` 入口记录调用堆栈，`RunGrouper`/白名单 step 记录生成前后直接子物与后代数量差异，重点输出 `zeroedSteps`。Release 构建 0 警告 0 错误，DLL 已同步到 terrain profile。memory 同步记录经验：遇到“生成后只剩地形/子物归零”时先比较前后 `GeneratedChildrenSnapshot` 或 `Generation trace` delta，再判断 baseline、变体、运行时引用和原版 `RunAll(true)` 行为。

## 2026-05-17

- [PlayersInfo] 体力条网络波动加固（现象 D2：单条偶发闪一下消失再出现）。三处加固：(1) `GetStableCharacterId` 加 `viewID → actorNumber` 反查缓存（`s_viewIdToActor`），让 `photonView.Owner` 短暂为 null 时同一玩家仍能命中原 ActorNumber，避免 fallback 到 ViewID 让 stableId 漂移。(2) 删除 `RefreshNearby` 中 `if (c.photonView.Owner == null) continue;` 的硬剔除，sidForRange 改用 `GetStableCharacterId(c)` 走缓存。(3) 新增成员丢失保留窗口 `RetainOnLossDelay = 1.5f`：本帧未出现但仍在 `_displayOrder` 里的玩家，1.5s 内用上次 `Character` 引用补回 `s_visibleScratch`/`s_visibleById`，让 `ResolveDisplayOrder` 看到的成员集合不变 → `HasSameMembers` 仍 true → 不触发 `ApplyDisplayOrder`。`ClearAll` 同步清两份缓存防脏数据残留。Release 构建 0/0；同步更新 `发行/0.1.1/CHANGELOG.md` 加第三条英文 Bugfix、`README.md` What's new 顶部加一行；dll 从 50176 → 50688 字节，重打 `wuyachiyu-PlayersInfo-0.1.1.zip` 152552 字节。仍在 0.1.1 包内累计三条 Bugfix。

- [PlayersInfo] 合补重打 0.1.1 发行包：将今日两条 BUG 修复（SettingChanged 全订阅 + NearbyRange 边缘拖动）并入 0.1.1 包。`MOD开发/PlayersInfo/发行/0.1.1/CHANGELOG.md` 加 `### Bugfixes` 小节（二条英文描述）；`README.md` 的 "What's new in 0.1.1" 顶部加两行 Bugfix；manifest.json 未变（版本号仍 `0.1.1`，描述仍原文）。Release 重构 0/0，dll 从测试环境 plugins 复制到 `发行/0.1.1/PlayersInfo.dll`（同一次Release构建产出，50176 字节）；删旧 zip 重打 `wuyachiyu-PlayersInfo-0.1.1.zip`（151816 字节，5 件套）。本次为"同版本号覆盖"（上传 Thunderstore 需人工覆盖处理），理论上更规范的做法是走 0.1.2，但用户明确要求更新 0.1.1。
- [PlayersInfo] 修复体力条边缘拖动闪烁 BUG（现象 B）：在 `TeammateBarsCoordinator.RefreshNearby` 加入距离滞回（hysteresis）。已在 `_displayOrder` 里的玩家，阈值从 `range` 放宽为 `range + HysteresisMargin (5f)`；不在里的玩家仍使用原 `range` 才能进入。这样玩家距离恶在 `NearbyRange`（默认 30m）边缘抖动不会反复进/出可见集，避免 `BindTarget`/`SetActive(false)` 闪烁。玩家真的拉开 5m 以上才会被剔除，过闸不拖泲。实现只加4 个补丁：新增 `HysteresisMargin` 常量 + `s_displayOrderSet` 静态 HashSet（避免 GC），在距离过滤处查询，O(1)。Debug 构建 0 警告 0 错误。仍为 0.1.1 内部修复，未升版、未重打发行包。
- [PlayersInfo] 修复部分玩家体力条整体重刷/抖动 BUG：根因是 `PlayersInfoPlugin.BindConfig` 把 `Config.SettingChanged` 全配置事件绑到了 `OnAnyConfigChanged → coord.OnConfigChanged → ClearAll → 全部 _pool Destroy 重建`，因此拖动 OffsetX/NearbyRange 滑块、ConfigurationManager 实时事件、BepInEx 启动回写都会让所有体力条一起跳。改为只对真正影响"克隆体结构"的 3 个开关单独订阅：`CfgModEnabled`、`CfgShowStaminaValue`、`CfgEnableInventoryRow`；其余运行时数值类（NearbyRange/MaxNearbyCount/RoundStamina/DebugLogging/Anchor/Offset）由 Update/RefreshNearby 直接读 `Cfg.Value` 生效，无需事件。Debug 构建 0 警告 0 错误，dll 已落入测试环境；本次修复为 0.1.1 内的源码修复，未升版本号、未重打发行包。
- [DreamyAscent] 进入 Snapshot V2 采集重置：新增 `GeneratedChildrenSnapshot.json` 诊断和 TerrainRandomiser 来源标记，删除旧 `data/map-data/1.62.a/` 与 `TerrainRandomiser/` 样本目录，改用 `1.62.a-snapshot-v2/` 与 `TerrainRandomiser-snapshot-v2/`，离线脚本强制诊断五件套并拒绝脏样本/来源混用；新样本通过前不覆盖当前 DLL 仍依赖的 `generated/template-snapshots.json` 与 `object-registry-input.json`。
- [PlayersInfo] 采纳外部 AI 三条性能建议，过滤掉夸大与已做项后落地：(1) `IconSpriteCache.Clear` 增加 `Object.Destroy(sp)` 遍历销毁，`Sprite.Create` 后设 `HideFlags.DontSave`，避免场景切换/MOD 关闭时 Sprite 资源累积；(2) `TeammateBarDriver.UpdateValueTexts` 加脏检查，缓存上次显示的整数（round 模式）和 value*10（F1 模式），相同值不再写 `text`，省 ToString 与 TMP mesh 重建；`extraValueText` 同处理；(3) `GetIsInvincible` 反射结果缓存，0.25s 探一次替代每帧 `FieldInfo.GetValue` 装箱。`BindTarget` 切目标时同步重置三类缓存。Release 构建 0 警告 0 错误，dll 已落入测试环境。AI 报告的“对象池泄漏”实为 maxN 上限兜底+`OnConfigChanged→ClearAll` 已覆盖，未采纳。
- [PlayersInfo] 发布 0.1.1：三处版本号同步升到 `0.1.1` / `0.1.1.0`（`PlayersInfoPlugin.PluginVersion`、`AssemblyInfo.cs`、`PlayersInfo.csproj <Version>`）。`MOD开发/PlayersInfo/发行/0.1.1/` 新增 README/CHANGELOG/manifest 三件套，icon.png 从 0.1.0 复用；dll 从测试环境 plugins 复制（同一次构建）；`wuyachiyu-PlayersInfo-0.1.1.zip` 以 README/CHANGELOG/manifest/PlayersInfo.dll/icon.png 五件打包，总包 ~148KB。本版为“安静维护版”：无新增功能与行为变更，仅含上述三条性能/资源优化。

## 2026-05-16

- [DreamyAscent] 记录客机端日志问题并后置：客机端 `Player.log` 曾出现 DreamyAscent IMGUI 布局异常以及多人 DropItemRpc/PhotonView/RPC 噪声；左下摘要面板已加固定控件数防护，但当前不继续追客机端兼容，优先完成官方模板、空白模板、混合模板、自定义放置、模板基线和诊断闭环。

## 2026-05-14

- [DreamyAscent] 根据用户截图建议继续重构 DA 结构面板：旧树形缩进改为“关卡横排 -> 区域横排 -> 当前区域生成物列表”的三层联动，生成物行显示 step 类型和 catalog item/material 数量；右侧参数和场景高亮随生成物选择同步。Release 构建 0 警告 0 错误。
- [DreamyAscent] 今日任务收尾：本轮停在 `SubArea` / `PlacementRule` 配置保存层和导入/UI 修复，不进入实际自定义生成；最新 Release 构建 0 警告 0 错误，样本回归 `pass`。下次优先用 `Beach-Segment__Jungle-Segment__Desert-Segment__Caldera-Segment__Volcano-Segment_20260513_235007.json` 复测导入回显，预期 `placementConfigs=1` 且 Beach 页显示 2 个子区、1 条规则。

## 2026-05-13

- [DreamyAscent] 修复 `SubArea` / `PlacementRule` 导入回显问题并调整 UI：诊断确认最新导出 JSON 已包含 `Beach_Segment subAreas=2 placementRules=1`，但导入日志 `placementConfigs=0`；根因是 Json.NET 反序列化填充已有 List 未触发字段存在标记。现对 `subAreas` / `placementRules` 使用 replace 反序列化并用非空配置兜底识别，导入时还会把误填的子区显示名解析回内部 ID；Catalog 页改为折叠区块，目标子区改为左右按钮选择，运行时 item/material 列表默认折叠。Release 构建 0 警告 0 错误，样本回归 `pass`。
- [DreamyAscent] 完成 `SubArea` / `PlacementRule` 配置数据层第一版：`DaSegmentData` 现在可保存 `subAreas` 与 `placementRules`，规则包含目标子区 ID、registry ID、数量、缩放、放置模式、旋转模式和 ownership；Catalog 页可从 `recommendedFirstPassCandidate` 添加规则，但不执行生成；导入时按 `SegmentName` 复制配置，旧 JSON 无字段不会清空，新 JSON 空数组可显式清空；Release 构建 0 警告 0 错误。
- [DreamyAscent] 接入 `DaObjectRegistry` 只读源码骨架：新增 `DaObjectRegistryData.cs`、`DaObjectRegistryService.cs`，构建时复制 `data/map-data/generated/object-registry-input.json` 到插件目录 `DreamyAscent Data/object-registry-input.json`；UI 区段模板库页显示全局注册表摘要和当前 Segment 首批推荐候选，不提供生成按钮；Release 构建 0 警告 0 错误。
- [DreamyAscent] 建立样本产物工具链：新增 `MOD开发/DreamyAscent/data/tools/build_map_data_artifacts.py` 和 `data/map-data/generated/`，可从现有诊断样本重复生成 `template-snapshots.json`、`object-registry-input.json`、`sample-regression-report.json`；当前回归 `pass`，0 issue / 0 warning。
- [DreamyAscent] 生成第一版离线开发输入：130 个 Segment snapshot、520 个 grouper、4001 个 step、193 个模板候选、25 个材质候选；对象注册表候选区分技术低风险与第一批推荐测试候选，首批推荐候选 20 个，已排除桥、岩浆、行李等结构/机制对象。
- [DreamyAscent] 完成 `data/map-data` 样本审计收口并补根级 memory：官方自然样本 22 个 JSON / 19 个完整诊断目录，TerrainRandomiser 验证样本 29 个 JSON / 7 个完整诊断目录；批量复核确认诊断四件套完整、`0 grouper` segment 为 0、未知 variant 为 0，`Beach / Jungle / Roots / Snow / Desert` 全部已知变体均覆盖。
- [DreamyAscent] 新增 `MOD开发/DreamyAscent/data/map-data/sample-index.json` 机器可读索引，并同步 `README.md`、`MEMORY_INDEX.md`、`TODO.md`、`mods/DreamyAscent/README.md`、`RECENT.md`、`FILES.md`、`MAP_GENERATION.md`：下一步从继续刷样本切换为模板快照、`DaObjectRegistry` 输入和变体纯净性回归检查。
- [all mods] 检查 PEAK 1.62.a 反编译更新：`Assembly-CSharp`、`Assembly-CSharp-firstpass`、`pworld`、`Zorro.Core.Runtime`、`PhotonUnityNetworking`、`PhotonRealtime`、`Photon3Unity3D`、`Unity.TextMeshPro` 与 1.61.b 反编译源码哈希一致；ItemInfoCN、Lantern_ShootZombies_Night、PlayersInfo、WhySoLaggy、DreamyAscent Release 构建均 0 警告 0 错误，暂不需要代码更新。
- [memory] 完整收口今日记忆：同步根 README、MEMORY_INDEX、TODO、mods/common 索引和 DreamyAscent README/FILES 的日期与改名边界；明确源码内 `TerrainCustomiserCN Files/Exports/Imports/PreviewPoses.json` 旧名字符串只用于迁移兼容，不是待删除脏代码。
- [DreamyAscent] 收口改名后的 Git 脏状态：确认脏项主要是旧 `TerrainCustomiserCN` 路径删除、新 `DreamyAscent` 路径未跟踪造成的索引未识别改名；已取消错误 staged 删除，并仅对 DreamyAscent 代码路径与 memory 执行 `git add -A`，让 Git 识别 rename/add，避免后续冲突。
- [DreamyAscent] 更新 `RECENT.md` 和 `DECISIONS.md`：明确后续开发入口只使用 `MOD开发\DreamyAscent` 与 `memory\mods\DreamyAscent`，旧 `TerrainCustomiserCN` 只作为历史来源和旧数据迁移来源；若再出现旧删新未跟踪，优先整理索引，不恢复旧目录。

## 2026-05-12

- [DreamyAscent] 再次补强地图生成研究记忆：新增 `IMPLEMENTATION_MATRIX.md`，把官方模板、空白自定义、当前区段自选、跨区段、父子依赖、外部 Unity 物品、材质/颜色、UI 拆窗、内置模板快照和多人同步逐项落到实现路径、证据、例子和资料缺口；同步补强 `CROSS_SEGMENT_PLACEMENT.md` 的正误实现、`PlacementRule` JSON 和兼容矩阵，并更新索引、README、TODO 与 RECENT。
- [DreamyAscent] 补强地图生成研究记忆：新增 `CROSS_SEGMENT_PLACEMENT.md`，专门记录跨区段物品放置的“来源模板 + 目标子区”模型、Jungle 棕榈放 Desert 等例子、风险等级、UI 流程和资料缺口；同步更新 `MAP_GENERATION.md`、`MAP_GENERATION_RESEARCH_NOTES.md`、`DECISIONS.md`、`RECENT.md`、`TODO.md`、`README.md` 和 `MEMORY_INDEX.md`。
- [DreamyAscent] 按用户要求完成地图生成资源初版多轮通读并落盘：新增 `MAP_GENERATION.md` 和补全 `MAP_GENERATION_RESEARCH_NOTES.md`，覆盖 DreamyAscent 源码、memory、诊断 JSON、PEAK 1.61.b 反编译、TerrainCustomiser、TerrainRandomiser、HazardSpam/NetGameState；明确官方模板、空白自定义、模板库/外部资源/材质/多人同步的分层实现路线、已知故障反推、资料缺口和下一步路线。
- [DreamyAscent] 更新地图生成长期决策和 TODO：后续不再依赖被清理/重跑污染的 live scene 作为唯一模板来源；新增干净模板快照、稳定 path 诊断、SubArea 数据模型、DaObjectRegistry、低风险自定义放置规则等待办；强调 `CustomBlank -> OfficialTemplate` 不能承诺自动恢复。
- [DreamyAscent] 修正 Jungle 官方整段生成重复堆岩石：日志确认 `Jungle_Segment` 正常扫描 4 组，问题是 `Rocks_Plat` / `Rocks_Wall` 在已有地图上被再次执行；现官方整段生成跳过这两个岩石组，保留 `Pops_Plat` / `Props_Wall`；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正 Roots 生成入口运行时引用丢失：最新日志显示非跳过 grouper 全部 `runtime grouper reference is missing`，导致“生成本段”实际 `groupers=0`；已新增生成前按当前场景重绑 segment/grouper/step/constraint 引用，并覆盖生成本段、生成本组和参数修改后的自动生成；Release 构建 0 警告 0 错误。
- [DreamyAscent] 澄清“雨林不显示”本轮日志边界：当前日志地图组合不含 `Jungle_Segment`，因此需要下一轮进入含 Jungle 地图后再验证列表、预览和 RuntimeExport。
- [DreamyAscent] 修正用户反馈的高亮可见性和空白模式删多问题：选中生成器高亮改为半透明实心矩形面；`CustomBlank` 先保留 Desert 的 `Platteau` / `Rocks` 与 Caldera 的 `LavaRivers` / `Rocks`，避免地形空心；Release 构建 0 警告 0 错误。
- [DreamyAscent] 根据用户确认调整 Caldera 空白语义：Caldera `CustomBlank` 改为清理官方生成组、只保留岩浆机制；同时让 `CustomBlank` 返回实际清理数量，避免“生成本段”状态显示 0 像没反应；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正 Desert 官方模板生成空心化风险：日志确认 `Platteau` / `Rocks` 在 `DesertRockSpawner.Clear` 报 NRE，原因是生成前预清理破坏原版 Clear 依赖；已移除官方模板生成前预清理，仅 `CustomBlank` 使用自定义清理；Release 构建 0 警告 0 错误。
- [DreamyAscent] 收窄 Desert `CustomBlank` 保留规则：官方模板已正常，空白自定义不再保留 `Rocks` 组，只暂保留 `Platteau`，减少官方岩石/峡谷残留；Release 构建 0 警告 0 错误。
- [DreamyAscent] 继续收窄 Desert `CustomBlank`：诊断显示剩余主要来自 `Platteau/Canyon` 的 `Small` / `Big` / `Pillar`，已在保留 `Platteau` 后额外清理内嵌 `Canyon` grouper；Release 构建 0 警告 0 错误。
- [DreamyAscent] 最后收窄 Desert `CustomBlank` 剩余：诊断显示剩余 151 个候选中除 `GroundMesh` 外都来自 `Platteau/Start` 的 `RockFinal_Desert*` 和 LOD，已清理 `Start` 子物，仅预期保留底板本体；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正 Roots/Jungle 变体叠加风险：fallback 到 whole segment 时不再导出 inactive 变体下的 PropGrouper，只保留 `activeInHierarchy` 的生成组，并记录 active/total grouper 数；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正上一条 Roots/Jungle 过滤过严问题：全局 `activeInHierarchy` 过滤导致 Roots/Jungle 扫不到，现改为只排除 inactive 的 `- xxx Variant` 分支；Release 构建 0 警告 0 错误。
- [DreamyAscent] 继续修正 Roots 乱石：最新日志显示变体组已排除，剩余乱石来自默认 `PlateauRocks` / `WallRocks`；Roots 官方整段生成现跳过这两个 grouper；Release 构建 0 警告 0 错误。
- [DreamyAscent] 撤销 Roots 官方生成跳过岩石组的规则：用户测试发现 `CustomBlank -> OfficialTemplate` 后只剩蘑菇，日志显示 Redwood NRE 且官方结构恢复不完整；切回官方模板时现自动 Rescan；Release 构建 0 警告 0 错误。
- [DreamyAscent] 根据用户确认再次调整 Roots 策略：恢复官方整段生成跳过 `PlateauRocks` / `WallRocks`，避免乱石；`CustomBlank -> OfficialTemplate` 不再承诺完整恢复，UI 提示建议重开或新图复测；Release 构建 0 警告 0 错误。
- [DreamyAscent] 项目由 `TerrainCustomiserCN` 改名为 `DreamyAscent`：源码目录、命名空间、程序集名、BepInEx 插件 ID、运行时文件夹、memory 四件套入口和构建命令均已切换；旧 `TerrainCustomiserCN` 和误名 `DreamAscent` 测试 DLL 已从 terrain profile 删除，只保留旧数据迁移兼容字符串。
- [DreamyAscent] 明确用户此前发送的截图属于改名前功能基线测试，用于后续改名回归对照；不再误判为改名后功能测试。
- [DreamyAscent] 复核改名前 Caldera/Volcano `CustomBlank` 测试诊断：Caldera 最新剩余仅 `River` / `Coll`，`ash` / `Bubbles` 已清掉；Volcano 最新剩余仅 `RisingLava/Lava` 下的 `Coll` / `Plane`。
- [DreamyAscent] 继续完成改名收尾：源码类名、文件名和 `.csproj` 编译项中的旧 `Tc*` 前缀统一改为 `Da*`；启动日志中不再直接提旧 DLL 名，避免和新插件名混淆。
- [DreamyAscent] 完成 `CustomBlank` 第一版复测：补充 Caldera 粒子残留清理，确认空白模式只保留岩浆/上升熔岩等基础机制对象；同步更新 `RECENT.md` / `DECISIONS.md` / 根 `TODO.md`。
- [DreamyAscent] 清理根 TODO：预览雾状/白雾遮挡和 F1 输入稳定性从 P0 移出；修正预览代码清理待办，明确 `_screenPreviewActive` 和 `mainCamera.rect` 保存/恢复仍是当前有效路径。
- [DreamyAscent] 继续清理根 TODO：删除已写入 `RECENT.md` 的 6 条已完成对象库/区段模板库 `[x]` 项，并修正 DreamyAscent 最近反馈中的旧“仍有雾状遮挡”描述。
- [memory] 继续清理根 TODO：移除“新增 MOD 必须建四件套”这类规则项；该规则已在 `README.md` / `MEMORY_INDEX.md` / `common/01_协作与记忆规则.md` 中承载，不再占永久待办。

## 2026-05-10

- [memory] 今天任务收口：同步根 `README.md`、`MEMORY_INDEX.md` 和 DreamyAscent 四件套，记录对象库诊断、区段模板库、高亮、翻译和后续验证边界。
- [DreamyAscent] 根据新截图继续清理区段模板库英文：补 Jungle/Ice/Rock/M_ 材质条目和编号规则；高亮四角括号长度按实际范围收缩，避免小范围又拼成完整方框；Release 构建 0 警告 0 错误。
- [DreamyAscent] 根据实机截图再次修正生成器范围高亮：矩形范围改为水平四角括号 + 小中心标记，去掉完整大框和对角线；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正区段模板库残留英文：为编号 prefab 名称增加规则翻译（`Rock_Round.*`、`Rock_Lil.*`、`Desert_Rock *`、`LavaBridge *`），补 `Shader`/`PhotonView` 中文标签；Release 构建 0 警告 0 错误。
- [DreamyAscent] 修正生成器范围高亮：立体大框改为地面平面脚印 + 中心标记，选中项青色、已修改项橙色；Release 构建 0 警告 0 错误。
- [DreamyAscent] 根据用户反馈澄清“区段模板库”与未来 XYZ 放置子区的边界；UI 文案从“区域物品库”改为“区段模板库”，`area` 显示为“范围”，并补一批 catalog prefab/material 翻译。
- [DreamyAscent] 根据截图修正 F1 布局：左栏加宽，地图名改短中文组合，详情区增加“参数 / 区段模板库”标签页；Release 构建 0 警告 0 错误。
- [DreamyAscent] 接入第一版只读区段模板库 UI：当前 Segment 下展示 item/material、来源 step、默认数量/范围/概率和父子/Photon 标记；新增 catalog 缓存服务，Release 构建 0 警告 0 错误。
- [DreamyAscent] 确认 Roots 组合 `ObjectCatalog.json` 成功覆盖：Roots Segment 55 个 item、11 个 material，Redwood/Forest Cave/Mushroom tree 等父子模板进入 catalog；修复 catalog 缺翻译日志噪声。
- [DreamyAscent] 确认用户实机成功生成 `ObjectCatalog.json`：Beach/Jungle/Desert/Caldera/Volcano 组合得到 5 个区域、147 个 item、10 个 material；TODO 转入 Roots 组合覆盖和 UI 接入。
- [DreamyAscent] 新增第一版对象库诊断：`DaObjectCatalogData.cs` 和 `DaObjectCatalogDiagnosticService.cs`，写诊断时生成 `ObjectCatalog.json`；Release 构建 0 警告 0 错误。
- [DreamyAscent] 确认用户实机成功生成最新 `ObjectReferenceMap.json`；抽样验证 `step-prop-prefab`、`single-item-prefab`、材质规则和父子模板候选均可用，TODO 转入对象库设计。
- [DreamyAscent] 增强 `ObjectReferenceMap.json`：为 prefab/material 引用增加 role 分类、对象库候选原因和父子/单物品生成器计数；Release 构建 0 警告 0 错误。
- [DreamyAscent] 记录后期区域物品编辑需求：区域化 UI、可添加物品、父子绑定、外部 Unity 物品导入和材质/颜色替换；同步 TODO、DECISIONS、FILES、RECENT。
- [DreamyAscent] 复核本地参考代码：确认原生 `PSM_ChildSpawners` 可参考父子依附生成，`PSM_SetMaterial*` 需避免照搬 sharedMaterial 写法，TerrainRandomiser 可参考多人同步/PhotonView ID 分发。
- [DreamyAscent] 新增 `DaObjectReferenceDiagnosticService`：写诊断时输出 `ObjectReferenceMap.json`，记录 prefab/material 等 Unity 对象引用；Release 构建 0 警告 0 错误。
- [PlayersInfo] 发布 0.1.0：按首次公开发布口径更新 `发行\0.1.0` 三件套和 memory，公开文档只保留当前 HUD 功能；同步 AssemblyInfo 为 `0.1.0.0`。
- [Lantern_ShootZombies_Night] 记录客机备用池/灯燃料双扣修复：本地玩家灯笼以本地 tracked fuel 为权威，远端 fuel 下降不覆盖本地；重复灯只允许主灯笼消耗备用池/燃料。
- [Lantern_ShootZombies_Night] 同步 `DECISIONS.md`、`FILES.md`、根 `TODO.md`：补本地燃料权威、主灯笼规则、远端熄灯后续风险和实机验证项。
- [DreamyAscent] 将 `Jungle_Segment`、`Snow_Segment`、`Volcano_Segment` 预览位姿整合为源码默认值；Release 构建 0 警告 0 错误。

## 2026-05-09
- [DreamyAscent] 将用户采集的 `Beach_Segment`、`Roots Segment`、`Desert_Segment`、`Caldera_Segment` 预览位姿整合为源码默认值；Release 构建 0 警告 0 错误。
- [DreamyAscent] 新增 `DaPreviewPoseService` 和预览校准：WASD/Shift/Space/Ctrl 微调预览位姿，`F6` 保存当前区段到 `DreamyAscent PreviewPoses.json`；明确不加额外快捷键。
- [DreamyAscent] `DaMapPreview` 两处直接中文预览提示改走 `DaLocalization`；检查 DreamyAscent 源码未发现典型乱码标记，Release 构建 0 警告 0 错误。
- [修复] `.editorconfig` 补 UTF-8 BOM，使文件本身与 `charset = utf-8-bom` 规则一致，避免 PowerShell 默认读取时误判为中文乱码。
- [修复] 全工作区 84 个 .cs 源文件补上 UTF-8 BOM（`EF BB BF`），消除 PowerShell/cmd 读取时中文注释乱码问题。四个 MOD 编译全部通过。
- [修复] 源码 + memory MD 共 11 处“兑底/兆回”错别字统一改为“兜底”。

## 2026-05-08

- [新增] `common/06_UI与字体规范.md`：落盘 CJK 字体四级兜底、FontHelper 标准实现、三条铁律（禁默认 font/禁 defaultFontAsset/禁返 null）、描边与字号规范，作为跨 MOD 根治规范。
- [新增] `MOD开发/ItemInfoCN/.../Helpers/FontHelper.cs`：与 PlayersInfo 同源同结构的四级兜底实现；Plugin.AddDisplayObject 的 `tm.font` 改走 `FontHelper.GetChineseCapable()`，`gm.heroDayText.font` 仅作 null 回退。
- [修改] `MEMORY_INDEX.md`：补 `common/06_UI与字体规范.md` 条目，调整 common 主题数为 7，ItemInfoCN/PlayersInfo FILES 条目注明含 FontHelper。
- [修改] `mods/ItemInfoCN/FILES.md`、`DECISIONS.md`、`RECENT.md`：加 FontHelper 文件、禁止回退条款、今日根治履历。
- [规则] 内存记忆 `54b5aa17`（CJK字体乱码）升级为“根治版”：扩充三条铁律 + 跨 MOD 落地状态（PlayersInfo + ItemInfoCN 均接入）。

## 2026-05-08

- [新增] `MOD开发/PlayersInfo/.../Helpers/FontHelper.cs`：抽取 CJK 字体四级兜底共享 Helper（AscentUI→heroDayText→全场TMP→defaultFontAsset），LocalStaminaBarPatch + TeammateBarsCoordinator 将 5 处调用统一走 `FontHelper.GetChineseCapable()`，删除两份重复实现。
- [修改] `mods/PlayersInfo/FILES.md`：加 `Helpers\FontHelper.cs` 条目。
- [修改] `mods/PlayersInfo/DECISIONS.md`：显示规则加入必走 `FontHelper.GetChineseCapable()`；禁止回退加一条“不得复写同类逻辑”。
- [修改] `mods/PlayersInfo/RECENT.md`：顶部记录 FontHelper 抽取和编译结果。
- [规则] 内存记忆 `54b5aa17`（HUD字体修复）升级为通用专家经验，含四级兜底策略和“禁返 null”铁律。
- DreamyAscent：存档当前暂停状态，记录预览雾问题以第一遍已验证修复为准。
- Lantern_ShootZombies_Night：检查新版 Thanks.ShootZombies 1.3.4，调整 LSN 兼容策略，版本保持 `0.2.1`。

## 2026-05-08

- [新增] `common/00_用户偏好.md`：落地用户真实身份（乌鸦吃鱼）、说人话风格、接手基线。
- [修改] `common/01_协作与记忆规则.md`：四同步铁律（update_memory + MD + MEMORY_INDEX + CHANGELOG）+ 接手前检查 + Get-Date 日期规则全落地。
- [修改] `common/02_工程与构建规范.md`：OutputPath 指测试环境、HintPath 保 Steam 路径、L&SZ&N 作重构参照。
- [修改] `common/03_日志与诊断规范.md`：日志分级表、FieldProbe DSL 语法、JSON 禁注释（用 `_doc`/`note`）。
- [修改] `common/04_联机与同步规范.md`：主客机权限表、RPC 校验四原则、中途加入快照同步。
- [修改] `common/05_发布与版本规范.md`：README/CHANGELOG/manifest 三文件协同、135 字符上限、四维结构、三阶段文档。
- [新增] `mods/Lantern_ShootZombies_Night/` 四件套：README（含 mermaid）+ RECENT（四功能线稳定）+ DECISIONS（含禁止回退）+ FILES（源码/构建/Helper）。
- [新增] `mods/WhySoLaggy/` 三件：README（能力矩阵 mermaid）+ RECENT（1.0.3 治理）+ DECISIONS（只做诊断 + FieldProbe 默认关闭）。
- [新增] `mods/PlayersInfo/` 三件：README（mermaid）+ RECENT（HUD 聚合改造）+ DECISIONS（只读展示 + 与 L&SZ&N 边界）。
- [新增] `mods/ItemInfoCN/` 三件：README（1.0.0 发布架构）+ RECENT（配置项表/翻译覆盖）+ DECISIONS（架构/翻译/补丁边界/EasyBackpack 兼容）。
- [修改] `README.md`：新读取顺序以 CHANGELOG 打头；加入接手前检查章节、四同步铁律、日期铁律。
- [修改] `MEMORY_INDEX.md`：补 `common/00_用户偏好.md`；全部 MOD 四件套条目化列出；记忆维护规则拆写入/读取/日期/禁止四小节。

## 2026-05-07

- [删除] 删除所有 `memory` 下的历史目录，包括根目录历史目录和 DreamyAscent 旧单文件目录。
- [重写] 清理 `README.md`、`MEMORY_INDEX.md`、`TODO.md`、`common/` 和 `mods/` 中对历史目录的依赖说明。
- [规则] 后续不再把已删除的历史文件作为兜底；缺失信息必须从源码、日志或用户反馈重新确认后写入当前结构。
- [修正] 不再只围绕 DreamyAscent 建 memory；`MOD开发/` 下 ItemInfoCN、Lantern_ShootZombies_Night、PlayersInfo、DreamyAscent、WhySoLaggy 都有 `mods/<ModName>/` 入口。

## 2026-08-20

- [新增] `mods/WhereIsMyAmulet/`：记录 WhereIsMyAmulet 1.0.2 的常驻/定时显示配置、定时秒数、雕像碎片识别边界、构建输出和发行包路径。
- [修改] `MEMORY_INDEX.md`：加入 WhereIsMyAmulet 四件套入口并更新索引日期。
- [修改] PeakWorkshopCN 六件套、README、MEMORY_INDEX：记录统一修复候选、45项测试、候选哈希及待部署/实机验收边界。
# 2026-10-07

- PeakWorkshopCN：根据实机截图继续修复编辑器资源显示，新增构件 `Basalt Cluster`、`CliffPillar`、`LavaPillar` 等及材质 `BlueRock`、`DesertRock`、`Rock Volcano` 等显示映射；接入 `RockLook.Label`，保留资源键并支持中文/原名搜索。
- PeakWorkshopCN：主项目 0 警告/0 错误，51 项测试通过；部署 DLL SHA-256 `2FC50B1FDBB6AC7F82A9D3EAAA7E70DADCF7EBA8B797031FAEEA1A77033AA523`。发现并恢复被改名为 `.old` 的原 PeakWorkshop.dll，原哈希未变；等待重启实机确认两个插件同时加载。
