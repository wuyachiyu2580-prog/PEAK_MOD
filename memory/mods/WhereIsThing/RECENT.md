# WhereIsThing Recent

## 2026-12-07　扫描诊断、按键与 GC（待游戏采样）

2.0.a 已安装 `0.2.1-dev.20261207.scandetails`。228 项逻辑检查、332 项生产状态流检查通过。当天 19:17 结束的会话使用前版 DLL。

- `NearestSegment` 按实际生效的 N 和计数模式顺序分段。每个完整轮次都核对入选数和实际保留的标签数，超限记录首次对应的类型和帧号。中断、跨窗口结束和空遍历单列。最慢轮的跨度含等待，选择、移除、显示的工作帧可重叠。`NearestType` 给出各类型的独立最大值和最慢轮同轮的候选、入选、保留数。最多保留 16 段，每段 48 种明细，另计略去数，超限检查覆盖所有完整轮次。
- 以 5 ms 为慢批次门槛。投影、行李箱各保留最慢 8 条，Photon 保留最慢 32 条，并计略去数。投影记录该帧名称、箭头、隐藏数、TMP 文本赋值次数和阶段耗时。行李箱记录访问、类型或开箱跳过、陷阱组件查询、创建、复用和排名候选。Photon 保存同批最慢对象的类型、ID、过滤结果和各步耗时。
- `PresetWindowKey` 区分首次创建、再次打开、关闭列表或编辑器，记录操作结果及实际执行的目录、字体、构造、列表、设置和激活阶段。`ScanRequest` 分开记录按 C 的准备、切换 Update 计时、保存前窗、创建新窗及选择快照。`PhaseReportIO` 分别计量组装报告、写文件和写 BepInEx 日志。
- `MemoryCounters` 给出运行时支持的代和主线程分配探测结果，-1 表示不可用。`StageMemory` 汇总有 GC0 的样本数、阶段分配总量、同 GC0 样本的分配及分配峰值帧，另给最后一次 GC0 的帧号和同阶段前一条样本。最近 N 的选择和显示嵌套在投影中。窗口记录起止托管堆估值与全窗主线程分配。GC 次数按进程统计，主线程字节包含该区间调用链，定位触发者和独立暂停时长仍需其他证据。
- 单人可做首轮。Alt+C 打开、关闭、再打开，启用含多件同类物品和行李箱的预设。按 C 后在同窗内切换每种 2 件和合计 2 件，走动转身，在 45 秒内再按 C，随后让新窗自然到期。可用 Unity 帧号对照 WhySoLaggy。

## 2026-12-07　Alt+C 修复与最近 N 游戏实测

19:17 结束的 2.0.a 会话加载 `0.2.1-dev.20261206.picker-fix`。72 次成功按 C 生成 72 份报告（7 份到期，65 份提前保存），另有 6 次因未启用预设而跳过。对应 WhySoLaggy 会话为 `c0f06ef8d2fa4fbdaaea4eb64469ef00`。

- 记录到 10 次 Alt+C 切换和 11 次本地预设切换，Player.log 未出现上一版的窗口空引用。首次窗口处理 51.49 ms，同一游戏帧 352.84 ms、GC0 为 0；其余窗口操作 5.67–12.31 ms。11 次切换本地预设耗时 1.22–2.28 ms，中位 1.57 ms。
- 51 份报告全程为每种物品最近 2 件，3107 轮筛选共计入选 40300 个实例（同一实例跨轮可重复），平均每轮 12.97 个。还有一个窗口从不限切到每种 1 件，一个窗口先用合计 2 件再切为每种 2 件。后者帧 43563 至 44492 为合计模式，但入选数按整窗汇总，无法独立核定合计模式的显示数量。现有报告也没有每个物品 ID 的实际显示数。最近筛选 9846 个计时段，平均 0.343 ms，峰值 1.368 ms；显示和替换批次峰值 0.766 ms，完成一整轮最多跨 31 帧。
- 晚安莓选中时完成 77 轮检查，1 次初查 14.37 ms，0 次回退，0 个候选。窗口内有效 Gameplay 整帧样本 60432 个，P95 17.90 ms、P99 25.99 ms。投影帧 34166 耗时 98.12 ms，网络物品筛选帧 92447 耗时 119.27 ms，行李箱遍历帧 109670 耗时 103.52 ms，均与整帧 GC0 +1 重叠。尚不能据此归因 GC。

## 2026-12-06　晚间 nearest-types 实测

2.0.a 本局运行 `0.2.1-dev.20261206.nearest-types`，21:15 结束。361 次成功按 C 对应 361 份报告，29 段到期、332 段再次按 C 提前保存，共约 77 分钟。WhySoLaggy 会话 `f1b7350c3ac844e68981b72d7baa9c08`，按 Unity 帧号与扫描窗口匹配。

- 晚安莓完成 911 轮检查，两次场景初查分别为 4.45 和 11.34 ms，共 15.79 ms，回退查询 0 次、可见植株候选 0 个。上一局 581 轮空检查进行了 581 次全场查询，共 4912.9 ms。本局验证了空场景缓存，带果实的植株仍待实机采样。
- 游戏场景的 513316 个有效窗口内帧，P95 为 12.16 ms、P99 为 18.91 ms。563 帧达到 50 ms，其中 491 帧观察到 GC0。7 次至少 50 ms 的投影均在段内观察到 GC0 +1。行李箱 9322 次遍历共访问 1807708 个候选，最高三次 77.81、65.41、63.14 ms 均在段内有 GC0，其中帧 333260 为 90.23 ms。GC 发起方未知。
- 按 C 处理耗时中位数 1.48 ms、P95 1.87 ms。有 4 次连续按 C 超过 60 ms，整帧均有 GC0。两次报告组装约 66 ms，一次写入 BepInEx 日志接口 64.92 ms。第四次（帧 594485）按键处理 68.54 ms，报告组装、写盘、日志合计仅 1.13 ms，峰值尚未定位。全局首次在机场按 C 准备扫描 44.51 ms。
- 所有设置快照都是最近数量 0、每种分别计数开启、距离 500 m，无最近 N 筛选样本。Alt+C 旧版异常与随后部署的修复详见下一节。此次分析仅更新实测记录。

## 2026-12-06　Alt+C 预设窗口打不开

最近 N 实测版的 Player.log 三次记录 RebuildRows 在访问共享模式按钮时抛出 NullReferenceException。构造面板时根节点处于隐藏状态，原逻辑从文字向上搜索按钮时跳过了隐藏父节点。修复版从创建按钮的调用直接取得引用，且只在面板激活后标记已打开。228 项逻辑检查和 314 项状态流检查通过，已对比新旧 DLL 确认按钮绑定及打开顺序。Unity 中的显示效果待实测。

## 2026-12-06　最近 N 的两种规则、晚安莓索引和预设窗口优化

2.0.a 已安装 `0.2.1-dev.20261206.nearest-types`。Display 新增本地布尔开关 `NearestPerItemType`，默认开启，每个选中物品类型独立取前 N 个。关闭时按全部选中物品合计取 N。沿用 `NearestItemCount`，0 表示不限，本次部署实测配置仍为 0。ModConfig 的开关、说明及 Alt+C 的数量提示提供中文和英文。数量按目录中同一选择项合并，晚安莓植株果实和拾取物共用名额。不同种类的行李箱分别计数，日月及危险预警独立。扫描设置快照新增 `nearestPerType`。

晚安莓只在选中且地面范围生效时建立一次场景索引，使用原版 `OrbThatMakesYouSleepy.Start` 登记后续植株。缓存包含暂未激活的对象，访问时复核果实；切场重建，安装钩子失败时每轮回退全查。夹具覆盖十轮空扫描只查询一次、迟生成与重新激活、切场和回退。按 C 报告可用 `NapberryPlant.initialQueries`、`fallbackQueries` 和 `queryMs` 对照上一局 581 次空查询。

Alt+C 首开在隐藏状态组装界面，重命名弹窗按需创建。切换预设只更新已有行的选择状态，本地预设相关配置合并写盘一次。Release 零警告零错误，228 项逻辑与 314 项状态流检查通过。实机帧时间、界面显示及实际果实仍待新一局核对。

## 2026-12-06　2.0.a 分阶段诊断实测

主日志确认加载 `0.2.1-dev.20261205.scanphases`。本局 177 次成功按 C 对应 177 份报告，29 个窗口到期，148 个由下次按 C 提前保存，共 2921.52 秒。WhySoLaggy 会话为 `2c864eb892ab4afabd4de1be2e24c11c`，按同一 UnityFrame 对照各轮转 CSV。窗口内 Gameplay 且 Complete 的 344228 个整帧样本，中位 7.55 ms、P95 10.91 ms、P99 17.20 ms，337 帧达到 50 ms，其中 302 帧观察到 GC0。这是开启诊断的一局，无法估计诊断关闭后的差值。

- 晚安莓植株在 581 次查询中返回零个候选，原生查询累计 4912.9 ms，平均 8.46 ms，最慢 15.40 ms。实际执行过这项查询的 137 个窗口都能对齐各自查询峰值帧，整帧中位 15.53 ms，这 137 帧均无 GC0。帧 418508 的整帧为 23.87 ms。优先研究场景初次建索引及迟生成、重新启用与换场更新，仍需有植株的场景验证识别。
- 383879 个 WhereIsThing Update 计时段平均 0.307 ms，383730 个标签投影计时段平均 0.258 ms。全局慢投影日志的 20 次至少 50 ms 事件，投影 62.19–72.35 ms，全部在段内观察到 1 次 GC0，整帧为 68.42–83.47 ms。行李箱遍历帧 403718 为 77.85 ms（段内 GC0 +1，整帧 89.46 ms）。Photon 物品标签路径帧 539304 为 71.53 ms（整帧 80.96 ms，整帧 GC0 +1）。分配发起方未确定。
- 首次在机场按 C 的扫描准备为 41.59 ms，按键处理 45.27 ms，整帧 87.66 ms。177 次按键处理的中位数 1.44 ms、P95 2.50 ms。帧 310752 再次按 C 时组装上一份诊断报告耗时 64.90 ms，按键处理 66.50 ms，整帧 76.86 ms 且 GC0 +1。首次打开 Alt+C 耗时 49.55 ms，整帧 110.73 ms 且 GC0 为 0。两次切预设耗时 27.47、32.37 ms，其中保存预设占 20.81、23.64 ms。
- 扫描距离 500 m，最近 N 为 0，17 个物品 ID。常用组合为自定义预设 2、1、5、Ascent 8、Survival Medical，后段启用 Achievement 并关闭自定义预设 2。日月更新平均 0.0025 ms，13 个窗口出现合并状态；僵尸距离检测运行 11462 次。此次无最近 N、换色批次或色板交互样本。共享预设仅有本机提交被 Photon 接受的记录，客机实际接收需对端日志核对。

本局文件位于 2.0.a 的 `BepInEx/WhereIsThing/diagnostics/`。晚安莓峰值文件为 `phase-20261206-072405-944-36b7d2f571df4007b8640592043eb00b.txt`，行李箱峰值为 `phase-20261206-072143-966-dc289e3ba3dd466cb1d4a0753ae39849.txt`，Photon 峰值为 `phase-20261206-074132-838-e2489baaef264effaae8d9104236aefe.txt`。

## 2026-12-05　WhereIsThing 按 C 的分阶段报告

2.0.a 已部署 `0.2.1-dev.20261205.scanphases`。实测配置为 `PhaseTimingOnScan=true`、`PhaseTimingSeconds=45`、`ScanStallLogging=true`。成功按 C 会开启 45 秒窗口，再次成功按 C 会先保存上一段。报告在该 profile 的 `BepInEx/WhereIsThing/diagnostics/`。空预设、目录尚未就绪或选择为空时，失败原因写入 `BepInEx/LogOutput.log`。

- `ScanRequest` 记录按键处理帧、准备扫描耗时和到新窗口就绪的耗时。再次按 C 时后者包含保存前一份报告的开销。`PhaseReportIO` 在主日志按文件名区分组装报告、写文件和调用日志接口的耗时。`ScanSettings` 记录有效预设来源与 ID、选中物品及场景目标、距离、最近 N 等设置。每窗最多保留 16 次设置快照，多余次数单列。
- `ScanCoverage` 对已分段的来源记录查询和遍历批次的次数、累计、峰值、峰值帧号和当段观察到的 GC0 次数。带索引的首次查询可包含填充索引。完整扫描的 `passWallMs` 包含跨帧等待，`maxPassFrames` 按首尾帧都计入。GC 次数只支持判断时间重叠，不能换算停顿时长或判定触发方。
- `PhotonWindow` 汇总所有已完成的网络对象扫描批次，较慢批次另保留明细。`NearestWindow` 记录候选访问、入选和替换、空候选、跨窗结束、中断及完整一轮跨越的帧数。`ProjectionTotals` 与 `ProjectionDisplay` 汇总普通 Update 的标签投影，以及屏内名称、箭头、隐藏的更新次数和耗时。首次可见帧为 -1 表示已测的投影帧中均未显示。阶段存在包含关系，不能将所有行相加作为整帧时间。
- `LabelLifecycle` 记录标签创建、移除、复用和距离/关卡筛除。`SkyStates` 标记窗口见过的天体标签组合。主日志另记实际发生的预设、色板、共享预设和切场操作，预览更新在关闭色板时汇总。共享提交和接收可对照两端的内容哈希。

228 项逻辑及 306 项状态流检查通过，隔离 Release 构建零警告、零错误。当前仍需游戏样本验证耗时及诊断自身开销。下一局用平时的预设即可，需要最近 N 或调色的样本时再操作相应功能。部署哈希与备份见 [STATUS.md](STATUS.md)。

## 2026-12-05　扫描卡顿对照日志

2.0.a 已安装 0.2.1-dev.20261205.scanstalls。Diagnostics/ScanStallLogging 默认关闭，实测 profile 已开启。LogOutput.log 的 ScanState 记录 MOD 启用与扫描显示状态的变化。SlowProjection 记录至少 50 ms 的标签投影，含 Unity 帧号、标签数、耗时和投影期间的 GC 计数变化。可与 WhySoLaggy 的 UnityFrame 对齐。228 项回归与 293 项状态检查通过，实机待测。

## 2026-12-02　预设与最近物品的实测版

本地预设可以全部关闭，关闭最后一个立即停止当前扫描，再按 C 显示提示。允许本地编辑时，四个内置预设和最后一个本地预设均可手动删除。版本 7 将主动留空与旧版本的初始补选区分，受限客机继续独立使用共享或回退预设。

Alt+C 与本机 Display/NearestItemCount 支持 1 至 100 件，默认 0 表示不限数量。数量限制叠加于地图、距离、物品位置筛选。普通行李箱参与计数；天体、陷阱箱、场景危险与预警单独显示。候选按批比较距离平方，只创建入选标签，等距时按稳定键排序。真实密集场景的性能尚待实测。

## 2026-12-02　色板与预设、扫描范围调研

色板已实现，部署状态见 [STATUS.md](STATUS.md)。以下三项仅调研。

- 全关预设。ThingPresetSelection.Toggle 拦截最后一个，Load 从旧 ID 或可用列表第一项补选，DeleteLocalPreset 也会补选。BeginScan 已能在目标为空时清除标签。建议显式持久化“玩家选择全部关闭”，与初装、旧版迁移及失效 ID 区分，并在扫描中全关时立即结束当前显示。受限客机的共享选择独立处理。
- 删除四个内置预设。本地行隐藏删除，DeleteLocalPreset 拒绝内置 ID/最后一项，每次 LoadPresetState 又补齐四个默认项。可允许在本地编辑模式逐个删除，记录删除状态，支持删除最后一项并创建新预设。受限客机已有独立的内置回退缓存；解除限制本身无需自动删除任何内容。房主发布按本地预设组包，回归应覆盖空发布、重新进房和换房主。
- 最近 N 个物品。建议 Alt+C 扫描设置提供可选数量上限，沿用当前距离、关卡和地面/手持/背包等过滤，距离设为 0 时不限距离。同物不同实例占不同名额，背包槽位同距以稳定键决胜，天体及危险预警独立。候选与标签对象分离，复用候选缓冲并按批用距离平方筛选前 N 个；移动需重新评估候选，拾取/销毁淘汰后递补。现有所有标签逐帧投影，不应先为全部候选创建 UI 再逐帧排序。实际收益需在高密度同场景对照验证。

## 2026-12-02　太阳和月亮同时出现时合并

2.0.a 的扫描现在只维护一个天体标签。太阳单独显示与日月合并之间复用同一标签，TFA 晚帧也只重投影一次。构建与实测状态见 [STATUS.md](STATUS.md)。

## 2026-11-29　TFA 视场影响与日月重叠修正候选已部署

PEAK 反编译的 TFA 3.2.3 会随角色尺寸调整主相机 FOV，影响世界目标投影位置及场景物体的视角大小，不会直接缩放 WhereIsThing 的 Overlay 字号。修正日月同屏重叠时的水平碰撞推移，改为竖直分离；StateFlow 直接提取并测试生产方法。224 项逻辑、270 项状态流回归及隔离 Release 构建通过，0 警告/错误。`0.2.1-dev.20261129.sky-overlap` 已部署到 2.0.a，备份及 DLL/PDB 哈希见 [STATUS.md](STATUS.md)。待用户实机观察日月与普通标签字形。

## 2026-11-28　日月标签高度漂移修正候选

按实测反馈把太阳/月亮标题字号由 1.5 倍提高到 3 倍基础字号，并放开日月标题的 64 字号上限。定位改为光源方向在相机局部空间的角度投影，不再用相机/玩家世界坐标构造目标点。222 项逻辑、263 项状态流回归和隔离 Release 构建通过。未部署，位置稳定性及高低海拔切换、转身后的屏外箭头仍需实机确认，详见 [STATUS.md](STATUS.md)。

## 2026-11-28　配色交互重做、行李箱归类与日月可读性调整

根据之前聊天确认的完整要求，移除九套颜色方案 UI，改为类别和单项目标分别自选颜色；类别色块在类别名左侧，物品颜色控件排在勾选框前。快选色扩为 72 色，并保留最近颜色、HEX/RGB、自由调色及可取消预览。旧版方案颜色展平迁移成类别颜色，单项旧覆写继续保留。行李箱拆分只按游戏里的古老、大号、普通名称呈现，旧远古/诅咒/关卡枚举归并迁移；`SpawnPool.LuggageClimber` 属于关卡生成池，归入普通行李箱，并为此增加回归。日月标题和屏外箭头放大，方向锚点不受玩家高度影响。

221 项逻辑回归、262 项状态流回归和隔离 Release 构建通过。`SpawnPool.LuggageClimber` 现在作为独立探险家行李箱筛选项，包含高度生成池有效类型判定；旧攀登选择迁移到探险家类别。未部署或发行。UI 原生布局、实际配置保存、关卡行李箱映射、月牙绘制方向以及顶峰/天底位置均待实机验收，详见 [STATUS.md](STATUS.md)。

同日按用户截图修正调色窗折叠布局：RGB 控件隐藏时面板缩短且应用/取消按钮上移，展开自由 RGB 控件时恢复完整高度。221 项逻辑、262 项状态流回归通过，隔离 Release 0 警告/错误；新布局仍待游戏内目视确认。

## 2026-11-21 23:45　箱子与 Photon 慢帧实测版

箱子筛选已消除实测 DLL 中确认的临时数组和提前构造的标签闭包，按 C 的报告已支持逐个慢批次查看分段耗时。本版覆盖及部署记录见 [STATUS.md](STATUS.md)。

## 2026-11-21　扫描优化第一批已部署

海胆、爆炸蘑菇、间歇泉和陷阱宝箱共用场景候选列表。自动回归中九轮稳定复查共一次全场景查询，覆盖迟生成、重新启用、四类过滤、宝箱标签去重和钩子失败回退。按 C 的报告现在区分跳过、完整扫描零命中、匹配、标签新建与复用。部署版本、备份位置及实机待验收项见 [STATUS.md](STATUS.md)。

## 2026-11-21　scan-key 与 pickup-index 两轮实测

下午 148 份报告定位到雕像、根系扫描和字体空引用；17:14 部署 pickup-index；晚间 408 份报告验证常态扫描耗时下降，并定位后续危险物查询热点。版本、基线及两局网络差异见[联合实测记录](../../PLAYTEST_WhereIsThing_WhySoLaggy_2026-11-21.md)。

## 2026-11-18 已部署 2.0.a，等待实机验证

按用户“先装到2.0.a的目录里”要求，21:00（Asia/Shanghai）已安装WhySoLaggy 1.0.5-dev.20261117.playtest及WhereIsThing 0.1.3-dev.20261117.playtest的DLL/PDB到2.0.a/BepInEx/plugins根目录。部署前确认PEAK未运行；递归检查每文件仅一份，4项安装哈希匹配已验证产物，2份cfg哈希保持不变。旧版及配置备份在.build/deploy-playtest-20261118-210002/，部署清单deployment.json。未启动游戏、未做新实机、未修改历史发行。此条覆盖下方“未部署”历史状态。

下一步在2.0.a启动游戏，进入实际扫描场景后开启两MOD的Diagnostics/PhaseTiming；默认45秒自动关闭。先保留现有配置做对照，再读取阶段报告定位5秒尖峰。自动测试仍为WhySoLaggy 105项、WhereIsThing 184+104项；本次仅部署，未重跑测试。

## 2026-11-18 实测修复已实施，隔离验收通过

WhereIsThing已加入默认关闭、45秒默认/30–60秒范围的阶段计时，覆盖网络清理、重试、20个场景步骤、标签刷新/投影及Update，并记录峰值上下文。184+104=288项回归通过，真实依赖Release零警告零错误。未改扫描语义；5秒尖峰尚待实机归因，不宣称性能问题已消除。

已按用户“开始/继续”完成正式修改；构建标识保留20261117.playtest。当前未部署、未启动游戏，66个安装DLL/PDB/cfg及历史发行文件核验不变。旧“未实施”段落仅为历史，以本条为准。

下一步：部署后在实际扫描场景采集45秒阶段报告并做开关对照，再决定雕像缓存/网络清理分批方案；继续晚安莓、护符、共享与菜单实机矩阵。Unity Mono收益仍待验。



[实施报告、验证边界与下一轮实测](../../IMPLEMENTATION_PlaytestFixes_2026-11-18.md)。

## 2026-11-17 实测修复方案已调研，未实施

已确认67个Update峰值≥8ms；57个同录制间隔中56个在4.5–5.3秒，中位5.051885秒。场景雕像发现与网络记录清理均为5秒，不能直接认定单一根因。首选先限时阶段计量，再按证据采用sceneGeneration缓存或分帧清理；保留护符随机偏移、FakeItem隐藏/恢复、附加场景/延迟生成及晚安莓语义。

用户本轮只授权先调研。仅新增隔离实验与报告，未改正式源码/正式测试/cfg/安装DLL/发行，未部署或启动游戏；87项文件哈希核验不变。研究运行在.NET 10，不是Unity Mono实机；不能把候选回放和旧78/281正式测试相加，不能标记问题已修复。

[修复设计、被否决方案与验收边界](../../RESEARCH_PlaytestFixes_2026-11-17.md)。实验位于.build/playtest-fix-research-20261117/；仅同步本地memory。

## 2026-11-17 一局实测复核：运行确认，仍有待修缺口

WhereIsThing fixes构建正常加载：700份周期报告累计Update 699,949次、全计时覆盖、0异常，均值0.117934ms/调用；诊断窗口反复出现约5秒一次的8–15ms尖峰，最大14.7521ms。5秒场景校验/Statue全局查询为优先候选，尚未证实具体子方法。退出配置RestrictClientPresets=false、Persistent；保留用户现值，默认仍true。晚安莓/共享/菜单等功能矩阵不能仅凭日志判通过。

本局CSV覆盖19:38–21:34，安装DLL与部署哈希一致。Player.log中Compass相关空引用17,124条，不能误归因到这两个MOD；GetDisplayName/LOC: 0未复现。此次仅审计并保存报告/证据，未改生产源码、配置、DLL或发行，未启动游戏。当前属于部分实机验收，覆盖下方从未实机的旧阶段状态；旧记录保留。

[本局完整审计、数据口径与待修优先级](../../PLAYTEST_WhereIsThing_WhySoLaggy_2026-11-17.md)。证据：.build/playthrough-20261117/；只同步本地memory。

## 2026-11-17 WhereIsThing 已部署实测目录，实机待验

按用户“放到实测目录”要求，2026-11-17 00:07:42 +08:00 已将 0.1.3-dev.20261116.fixes 的 DLL/PDB 部署到 2.0.a profile 的 BepInEx/plugins 根目录，复制前确认游戏未运行。旧子目录 DLL 已备份并移除，递归核对仅各一份 DLL/PDB；配置哈希不变。

当前状态以本条为准；下方 2026-11-16 的“未部署”等描述保留为历史。184/184 helper 与 97/97 状态流程测试共 281 项逻辑检查通过，Release 构建 0 警告 0 错误，不代表实机通过。下一步启动 2.0.a profile 实测；尚未启动游戏、未实机验证、未发行或提交。

[实施与部署记录](IMPLEMENTATION_Fixes_2026-11-16.md)。哈希、安装/备份路径详见该记录；仅同步本地 memory。

## 2026-11-16 WhereIsThing 审查修复已实施，未部署

用户已授权开始修改。共享会话/发布失败重试、目录自动就绪补发、无关属性过滤、扫描计时与菜单生命周期已修；有效选择缓存、标签绑定/分类复用、距离与设置局部更新及确定残留清理已完成。184/184 helper + 97/97 生产流程回归，真实依赖 Release 0 警告 0 错误。开发标识 0.1.3-dev.20261116.fixes，未部署/实机/发行/提交。

新增生产 State.cs 与正式 Tests/StateFlow 项目；真实主 Update/重试/绑定/Picker.Tick/文本方法构建时提取测试。修复发送、初始化、计时和菜单的跨流程缺口，共 281 项逻辑检查通过。

[实施与验收记录](IMPLEMENTATION_Fixes_2026-11-16.md)。仅同步本地 memory，无可用外部 update_memory 接口。

## 2026-11-16 WhereIsThing 修复方案已调研，未实施

用户要求先调研如何修。确定共享按 Room 会话/actor/模式去重、目录就绪自动补发、无关/重复属性过滤、内容刷新与计时分离；保留协议 2、旧配置、默认客机限制和三秒房主过渡。隔离候选 47/47 检查通过，不能当作生产修复或实机通过。

补查本地 Photon 提交 bool 与回显区别、首次目录懒加载、完整属性快照、房主宽限、配置与窗口循环。原型覆盖失败节流、同名新房、空库与自动加载、无关回调、宽限到期、扫描模式切换。

[修复方案与验证边界](RESEARCH_Fixes_2026-11-16.md)。只同步本地 memory，无可用外部 update_memory 接口。

## 2026-11-16 WhereIsThing 整体审查完成，问题未修复

确认四类状态流问题：相同 payload 跨房/模式漏发布；目录解析后未重新发布；无关房间属性续时并重建窗口；外部常驻→定时保留无穷截止。现有 184/184 回归仍通过，新增隔离审计使用真实方法体和测试替身，未做实机。生产源码未改，问题尚未修复。

已审主插件、发现/标签生命周期、目录身份与预设、UI、ModConfig 集成。主要缺口在跨流程状态；184 项 helper 回归通过不能覆盖这些缺口。

[完整审查报告](REVIEW_2026-11-16.md)。仅同步本地 memory；本次没有可用的外部 update_memory 接口。

## 2026-11-16 晚安莓统一标注已实施，未部署

用户“开始”已授权实施：食物分类中的单一晚安莓条目覆盖未摘/已摘；未摘锚定果实，隐藏/采摘/更换后旧标签失效，空株不再标记。Ground控制未摘，已摘沿用地面/手持/背包规则；旧itemID或场景token预设兼容，取消勾选清除两者，共享协议不变。184/184逻辑回归、Release 0警告0错误。开发标识0.1.3-dev.20261116.napberry；仅隔离产物，未部署/改cfg/实机/发行。

此条覆盖前一阶段仅方案状态；不将逻辑回归视为实机通过。

[实施与验收记录](IMPLEMENTATION_Napberry_2026-11-16.md)。仅维护本地memory。

## 2026-11-16 晚安莓统一标注可行（仅方案）

用户追问统一标注可行性：可用单一“晚安莓”入口/标签，未摘定位果实，采摘后撤掉植株标签并沿用物品扫描；内部仍分FakeItem/Item两条发现路径，旧物品ID/场景选择应兼容。沿用先调研要求，未改生产代码、配置、构建或部署。此前空株误标缺口仍未修复。

[方案与边界](RESEARCH_Napberry_2026-11-16.md)。

## 2026-11-16 晚安莓植株扫描调研（未改代码）

只选普通晚安莓不会自动扫描植株；需另选自然危险中的“未摘下的晚安莓”。实际扫描NapBerrySpawn植株对象，未检查fakeBerry采摘/激活状态，采摘后若植株仍激活会残留标签。已用3.1源码与sharedassets4资源交叉核查，未改生产代码/配置、未构建部署或实机。该旧缺口未修复，也不在此前143项回归覆盖内。

[调研证据与修复边界](RESEARCH_Napberry_2026-11-16.md)。只维护本地memory。

## 2026-11-16 客机配置与改版整合完成，额外识别仅调研

用户认可的改动已整合到开发源码：客机 RestrictClientPresets 默认 true（本地偏好），本地多预设并集、放置物门控、蘑菇毒/无毒品种及 Clone 识别、地面过滤与标签范围优化。143/143 逻辑回归，当前 PEAK 3.1.0 隔离 Release 0 警告 0 错误。开发标识 0.1.3-dev.20261116.presets；未部署、未实机、未改发行。

新增72项逻辑检查；182个 resources Item/Backpack 资产中35个相关条目保留证据，不是可获取物品总数。

[实施与额外能力调研](IMPLEMENTATION_PresetsAndTraits_2026-11-16.md)。此条覆盖下方只对比、未授权移植状态；旧记录保留为历史。

## 2026-11-16 新增反编译静态对比

对照 renlei 0.1.3.1 与开发版0.1.3：确认多预设并集、客机自由本地预设、放置物门控、六种蘑菇prefab毒性分组、地面不可交互/点燃信号棒过滤、范围标签优化。版本日志未同步，Clone后缀与距离边缘为待实机风险。仅本地memory更新，详见 [报告](COMPARISON_Renlei_0.1.3.1_2026-11-16.md)。

## 2026-10-29 23:32 WhereIsThing 0.1.3 发行文件已备齐

按用户要求沿用 0.1.2 图片/章节/英文排版准备发行/0.1.3；README 新增本版六项更新、范围开关与 40m 回退说明，CHANGELOG 与开发版一致且保留旧历史，manifest 仅改版本。复用已验证 DLL 和旧图标；五文件及版本/hash 校验通过，旧版原样保留，未打 ZIP/上传。

## 2026-10-29 23:03 部署路径纠正

用户明确要求 DLL 放在 2.0.a/BepInEx/plugins 根目录。此前采用子目录不符合要求；本次检查时 profile 下已没有 WhereIsThing.dll/PDB，不推断移除原因。现已将验证过的 0.1.3.0 DLL 和 PDB 复制到 C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/plugins/，csproj 默认 OutputPath 同步恢复根目录。DLL 为 180224 bytes，SHA256 4D99F46134B996BB8788BFEA6F86C4C613F6B5DE8F5CD5AE7D81CFCB16C8B522，与隔离产物一致；递归复查仅一份 DLL。未改功能或配置、未重新构建/启动游戏。本条覆盖下方当前安装在子目录的历史描述。既有 71 项逻辑回归与实机待验状态不变；仅同步本地 memory。

## 2026-10-29 22:07 WhereIsThing 0.1.3 已实施

用户已授权实施，且要求国际化最后统一修。0.1.3/0.1.3.0 已完成植物真实身份与迁移、箱子折叠筛选/单实体标签、当前段/全图范围、国际化及窗口刷新；71 项逻辑回归通过，PEAK 3.0.1 隔离 Release 0 警告 0 错误，已部署原 profile 的 WUYACHIYU-WhereIsThing 子目录。未启动游戏，主客机/自定义地图/中文字体与布局待实机。历史发行与 ZIP 未改。 新增 Tests 回归项目以及 PickupIdentity/Plants/Luggage/SegmentFilter 文件；最后统一语言分支、新配置翻译和打开窗口刷新。

## 2026-10-29 0.1.3 只读调研

核对截图、源码、BetterItemInfoDisplay 0.1.5、当前配置/日志/资源和 DLL 成员。确定 Game 模式“雕像上/背包内/变体数”错误落入中文；官方表含截图物品中文。资源证明 Mandrake_Hidden 显示 Medicinal Root 但指向真实 Mandrake；现有扫描/分组未解析该引用。箱子按掉落池与特殊身份混分，陷阱存在双入口标签路径；无限距离缺段过滤。完整方案及证据：[RESEARCH_0.1.3_2026-10-29.md](RESEARCH_0.1.3_2026-10-29.md)。插件仍 0.1.2，未改代码/配置/版本/发行或部署；当前游戏 DLL 与 3.0.0 审核不同，未做全量新版本兼容验收。

## 2026-09-21 玩家名声明

发行 0.1.2 README Notes 已用英文声明玩家名仅供娱乐，不作为放置者的可靠证据；中途加入可能缺少此前放置物的玩家名。准确语义为“部分目标仅显示物品名称和距离，无玩家名”，不是“仅显示玩家名”。踏板菇/弹力菇/云雾菇依赖本机观察到的唯一近期投掷记录，缺失或歧义时留空；魔豆不显示种植者。CHANGELOG 同步，仅改文档，不改 DLL、不打 ZIP。

## 2026-09-21 发行文案纠正

发行文件已按用户纠正恢复英文，沿用上一版章节、表格、图片位置和 manifest 排版；本版更新说明明确写入 README 的 What's new 和 CHANGELOG 对应版本章节。DLL/图标/旧版目录及 ZIP 未改，未生成新 ZIP。 当前发行版本 0.1.2。

## 2026-09-21 发行文件准备完成

当前版本 `0.1.2` 的发行文件已按用户要求备齐（2026-09-21），目录 `MOD开发/WhereIsThing/发行/0.1.2`。包含 DLL、icon.png、README.md、CHANGELOG.md、manifest.json；未生成 ZIP、未上传。DLL 与上一轮通过构建/测试并部署的最终产物一致，完整实机验收仍待完成。

本版覆盖：放置物及 owner 识别、玩家放置预设、分类校正、分帧发现和标签优化、20000 排序、ModConfig 适配。

此前发行目录和 ZIP 保留原样；下方旧日期/旧版本状态为历史，不覆盖本节。

## 2026-09-21 ModConfig 集成更新

开发/测试版本 `0.1.2`，PEAK 2.4.b / ModConfig 1.8.2 / PEAKLib.UI 1.7.2 接入已更新。补齐可见菜单刷新并限制配置 UI 翻译范围。Release 0 警告 0 错误，DLL 已部署原 2.0.a profile；`发行/0.1.2` 文件已备齐（无 ZIP、未上传），完整实机验收仍待完成。

新菜单适配、声明方法去重、按配置文件/section/key 隔离标题和选项、仅修改枚举显示、合并可见 UI 刷新、保护自身配置行 LocalizedText。

WhySoLaggy.Tests 实际 23 项通过/0 跳过；四项目构建通过。完整 UI 验收未完成，详见 `../ModConfigDiagnostics/INTEGRATION_RESULT_2026-09-21.md`。

更新时间：2026-09-06

## 2026-09-20 Canvas降至20000

- 按用户要求排序32700→20000，保留GraphicRaycaster及交互逻辑；开发CHANGELOG已记录，版本仍0.1.2。
- 普通Release构建0警告0错误，IL验证排序20000；输出2.0.a/BepInEx/plugins/WhereIsThing.dll，程序集0.1.2.0，SHA256 `2ACB0BEC44002415B9EF4A29D149F22E27064C6B3582633E39A52286BFB7F0DE`。
- WIT/TFA共存实机效果待复测；未更新发行目录、未创建ZIP。

## 2026-09-06 ItemSpawnerEnhanced 分类审计与正式测试目录构建

- 新增参考源码 `引用参考代码\反编译\BepInEx\plugins\ItemSpawnerEnhanced`；其 `1.3.0` 自述基线仍为 PEAK `2.1.a`，不能整套当作 2.4.b 分类真值。
- 使用 PEAK 2.4.b `resources.assets` 只读核对：ItemSpawnerEnhanced 审阅的 137 个 prefab 名称及 37 个默认隐藏名称目前仍全部存在。
- WhereIsThing 保留互斥细分类，不改成 Food/Consumable/Equipment/Deployable/Mystical 多标签 UI；在 `ThingTypes.cs` 增加 51 项按 prefab 名精确匹配的分类覆盖，执行顺序为特殊标签、神秘标签、精确覆盖、食物标签、关键词、Misc。
- 主要修正：Jetpack/Rocketpack 归移动装备；Heat Pack、Healing Dart、Healing Puff Shroom 归医疗；神秘变体归神秘物品；EarlyWorm/Beehive 归生物；Honeycomb 归食物；Scorpion 归危险生物；棋子归玩具；三种放置蘑菇、魔豆、检查点旗、便携炉归生存工具；链条发射器/童子军大炮归武器；绳索/岩钉归攀爬装备。
- `Deployable` 仅作分类审计概念，不新增 UI 分类、不等同于可显示 owner；不直接采用 ItemSpawnerEnhanced 的 37 项隐藏策略，不改变玩家名、放置来源、预设或共享协议。
- Release 已成功覆盖到 `C:\Users\Administrator\AppData\Roaming\r2modmanPlus-local\PEAK\profiles\2.0.a\BepInEx\plugins\WhereIsThing.dll`，`0 warnings / 0 errors`；DLL 为 `0.1.2.0`、`158720` 字节、SHA-256 `AC1D98407D52BAA61E1B7B4EF33F5AB4B09CEC168E28D65E019587B048DCEFA9`。
- 本轮仍未更新 `MOD开发\WhereIsThing\发行\1.0.3`，未创建 ZIP；分类结果和既有 owner/标签功能仍需实机回归。

## 2026-09-04 PEAK 2.4.b 兼容修复（待实机验收）

- 当前游戏基线已确认为 `C:\SteamLibrary\steamapps\common\PEAK` 的 `2.4.b`；`Assembly-CSharp.dll` SHA-256 为 `21CBF3A6585A72778A2E5FB007E36CA246002DA5AE8209A6D998673633D82759`。
- 版本已调整为 `0.1.2` / `0.1.2.0`，本轮仍是测试阶段：只编译到现有 r2modman `profiles\2.0.a\BepInEx\plugins\WhereIsThing.dll`，没有更新 `发行/1.0.3`，没有新建 ZIP。
- 新增 `WhereIsThingPlugin.PlacedSources.cs`：从物品目录中的 `VineShooter.vinePrefab`、`RopeShooter.ropeAnchorWithRopePref`、`RopeTier.anchorPrefab`、`ShelfShroom/CloudFungus.instantiateOnBreak`、`ClimbingSpikeComponent.hammeredVersionPrefab` 和 `Constructable.constructedPrefab` 建立放置体正向来源索引。
- 绳索必须同时命中已知绳索物品锚点 prefab 与玩家创建的锚点 PhotonView；明确排除 `isHelicopterRope`、`TempleEntranceRope`、`BreakableRopeAnchor`、`PeakSequence` 绳索和 room/system view。
- 锁链发射器必须命中 `VineShooter` 的生成 prefab，且继续排除 `BreakableBridge`，避免海滩桥被识别为锁链发射器。
- 蘑菇 owner 保持纯客户端：订阅 `GlobalEvents.OnItemThrown`，读取游戏已写入的 `Item.lastThrownCharacter`，仅当物品、生成 prefab、2 秒窗口、12 米距离均匹配且候选唯一时显示玩家名；野生、超时或歧义实例保留标签/距离，不显示 owner。
- 场景载入后重新订阅 `OnItemThrown`，因为原版 `GlobalEvents.ResetAllRunEvents()` 会清空事件；切场景同时清理投掷证据和发现缓存。
- 删除按 `rope/piton/climbing` 对象名决定是否重试的旧路径；未分类非 room PhotonView 在 0.05/0.15/0.30/0.50/1.0/2.0 秒有限重试，每帧最多 32 个或 0.25ms。
- 已移除任意父子层级“第一个玩家 PhotonView” owner 回退。构建程序集不包含 `PhotonNetwork.Destroy`、`Player.EmptySlot`、`ConsumeDelayed`、RopeShooter 消耗补丁或 Constructable 清理补丁。
- `dotnet build MOD开发\WhereIsThing\WhereIsThing\WhereIsThing.csproj --configuration Release` 通过，`0 warnings / 0 errors`；profile DLL 版本为 `0.1.2.0`，大小 `156672` 字节，SHA-256 为 `20298B319CC160337D78842165BADBCDC5E9B48D7E9636CE57EFC2415A6E3C55`。
- 尚未完成房主/客户端实机验收；当前不得记为已发布或已全量验证。

## 2026-08-20 发布 0.1.1

- 完成 `发行/0.1.1` 散装发行目录，包含 `WhereIsThing.dll`、`README.md`、`CHANGELOG.md`、`manifest.json` 和 `icon.png`；按用户要求未创建 ZIP。
- 0.1.1 发行说明覆盖护符雕像碎片扫描范围和 ModConfig 安全本地化修复。
- Release 构建通过 `0 warnings / 0 errors`；发行 DLL 为 `0.1.1.0`、`126464` 字节，SHA-256 与 profile DLL 一致。

## 2026-08-19 ModConfig 安全本地化修复

- 移除 WhereIsThing 对 PEAKLib.ModConfig 全局缓存的清空和重新注册，不再调用 `ProcessModEntries`、`LoadModSettings` 或同类私有注册流程，避免切换语言时所有 MOD 的配置项复制。
- 配置项显示名改为按稳定的 `Definition.Section + Definition.Key` 解析；中文只作为界面文本，不写入配置 section/key 或枚举序列化值。
- 启动和语言切换的本地化请求合并为单个延迟协程，只更新 WhereIsThing 自己的描述和当前可见 UI。
- Release 构建通过 `0 warnings / 0 errors`，已部署到 `2.0.a` profile；PlayersInfo、LanternShootZombiesNight 及其他 MOD 仍需按 `memory/common/08_ModConfig本地化与安全集成规范.md` 迁移。

## 2026-08-19 护符雕像范围

- 新增 `ThingLocationScope.Statue`，并在 `Alt+C` 预设窗口的扫描范围行加入 `Statue / 雕像` 复选框；这是扫描范围，不是新的目标类别或新的“雕像碎片”可选目标。
- 当当前预设已选择四个护符中的任意一个时，开启 `Statue` 范围会扫描 `Peak.PropSpawner_AmuletStatues`，识别第 1~4 关场景雕像手中显示但未拾取的护符碎片，并用已选护符的名称显示标签。
- 行李箱逻辑不变：`Luggage` 位仍由已选行李箱类型自动维护，窗口不恢复行李箱范围复选框。
- 本次不修改版本号，仍为 `0.1.0`；`dotnet build MOD开发\WhereIsThing\WhereIsThing.slnx -v:minimal` 通过，`0 warnings / 0 errors`，DLL 已覆盖到 r2modman `2.0.a` profile。

## 2026-08-18 发布完成

- 用户确认 WhereIsThing 已完成发布；本地发行目录已有 `MOD开发/WhereIsThing/发行/0.1.0/icon.png` 和 `wuyachiyu-WhereIsThing-0.1.0.zip`。
- 发布前素材准备记录已经用完，不再作为后续待办或设计约束保留。

## 当前阶段

- 新建 `WhereIsThing` 0.1.0 工程，目标基线为 PEAK 2.1.a。
- 已复查 2.1.a 反编译：`Item.itemID`、`Item.itemState`、`Item.UIData.itemName`、`Item.data`、`BackpackData.itemSlots`、`ItemSlot.prefab` 和 `LocalizedText.GetText` 均可用于本 MOD。
- 已实现 `ThingCatalog`，从 `SingletonAsset<ItemDatabase>.Instance.itemLookup` 动态读取物品定义，按 ID 去重。
- 已实现 `ThingCatalog` 的显示名合并：同名物品组保存多个 itemID，选择一次覆盖所有变体，并显示变体数。
- 兼容旧选择配置：目录首次加载时，旧配置中命中的单个变体会扩展为整个同名组。
- 已实现 `WhereIsThingPlugin`：默认 `C` 扫描，常驻/计时显示，0.5 秒补扫一次，清理已拾取或失效目标；支持地面、手持、背包、雕像护符碎片范围，行李箱范围由已选行李箱类型自动启用。
- 已接入 `Luggage.ALL_LUGGAGE`，未打开行李箱作为独立场景目标显示，打开后由游戏生成的 Item 继续走物品扫描。
- 已实现 `ThingLabel`：世界坐标标签、距离、屏幕外方向箭头和游戏字体。
- 已实现 `ThingSelectionWindow`：Overlay Canvas、深色 ItemBrowser 风格面板、搜索、类别轮换、语言轮换、范围复选框、批量选择和分类内自适应多列网格。
- 窗口打开期间在 Update/LateUpdate 持续设置鼠标可见和解锁，关闭、应用、取消、Escape 或场景重载时恢复原状态。
- Release 构建通过：`0 warnings / 0 errors`，DLL 输出到 r2modman `2.0.a` profile 的 `BepInEx/plugins/WhereIsThing.dll`。

## 2026-08-15 光标修复

- 发现 2.1.a 的 `CursorHandler` 会根据 `GUIManager.windowShowingCursor` 每帧重新锁定和隐藏光标；单独 Overlay Canvas 的 `Cursor.visible` 设置会被覆盖。
- `ThingSelectionWindow` 现在创建一个保持 inactive 的 `MenuWindow` 代理，并在窗口打开期间注册到 `MenuWindow.AllActiveWindows`，关闭、应用、取消、Escape、场景重载和销毁时移除。
- 注册或移除代理后主动调用 `GUIManager.UpdateWindowStatus()`；窗口更新期间若被其他系统移除，会自动重新注册。
- 修复后重新构建通过：`0 warnings / 0 errors`，产物为 `C:\Users\Administrator\AppData\Roaming\r2modmanPlus-local\PEAK\profiles\2.0.a\BepInEx\plugins\WhereIsThing.dll`。

## 2026-08-15 行李箱细分

- 行李箱选择从单一 `SelectedLuggage` 布尔值扩展为 `SelectedLuggageTypes` 类型集合，窗口可分别选择复活箱、海滩、丛林、苔原、火山口、攀登、远古、诅咒、台地、根系、阴郁、城塞、小丑和其他行李箱。
- 2.1.a 中 `Luggage` 继承 `Spawner`，分类依据实例的 `spawnPool`；`RespawnChest` 单独识别，`LuggageCursed`/诅咒池和 `ClownLuggage` 标签/小丑池优先识别。
- 扫描仍使用 `Luggage.ALL_LUGGAGE`，只显示未打开且属于当前选择类型的行李箱；标签名称继续优先使用游戏原本翻译。
- 旧配置 `SelectedLuggage=true` 首次加载时迁移为全选新行李箱类型；窗口应用后同时写回新配置和旧布尔配置，保持兼容。
- 行李箱细分版本已构建到 r2modman `2.0.a` profile：`WhereIsThing.dll`，构建结果 `0 warnings / 0 errors`。

## 2026-08-16 行李箱跟随游戏语言修复

- 修复行李箱分类名在 `NameLanguage=Game` 时总是落入英文分支的问题。
- 跟随游戏模式现在读取 2.1.a 的公开字段 `LocalizedText.CURRENT_LANGUAGE`；简体中文和繁体中文显示中文分类名，其余语言使用英文分类名。
- 显式选择 `English` 或 `SimplifiedChinese` 时行为不变；Release 重新构建为 `0 warnings / 0 errors` 并覆盖 r2modman profile 中的 DLL。

## 2026-08-16 ModConfig 中英文本地化

- 新增仅作用于 `com.wuyachiyu.WhereIsThing.cfg` 的 ModConfig 本地化补丁，分组、配置项名称、说明和枚举选项会跟随游戏中英文切换。
- `ScanMode` 和 `NameLanguage` 保持 ModConfig 枚举下拉菜单，并分别显示“常驻/定时”和“跟随游戏/English/简体中文”。
- `LocationScopes` 是可组合的标志值，主要通过 `Alt+C` 窗口里的地面、手持、背包复选框修改；行李箱位由已选行李箱类型自动维护，ModConfig 说明中明确这一点。
- 选择 ID、旧行李箱布尔值和行李箱类型字符串标明为窗口维护/兼容配置，避免用户误以为需要手填。
- 监听 `LocalizedText.OnLangugageChanged` 更新说明并刷新 ModConfig 界面文字；旧版曾刷新 ModConfig 缓存，现已按 2026-08-19 安全修复移除该行为。Release 构建通过 `0 warnings / 0 errors`，DLL 已覆盖到 r2modman `2.0.a` profile。

## 2026-08-16 已选筛选与场景目标调研

- 选择窗口新增“Selected only / 仅显示已选”复选框，可与类别和搜索组合筛选；在该模式下取消目标勾选后，目标会立即从列表消失，便于批量整理当前选择。
- 2.1.a 调研确认森蕈僵尸可通过 `ZombieManager.Instance.zombies` 跟踪，并用 `MushroomZombie.currentState != Dead` 判断有效性。
- 甲虫可通过 `MobManager.instance.mobs` 过滤 `Beetle` 跟踪；风滚草没有全局管理列表，但有独立 `TumbleWeed` 组件，可在现有 0.5 秒补扫中使用 `FindObjectsByType<TumbleWeed>`。
- GhostBall 可优先通过 `Peak.GhostBallSpawner.Instance.currentGhostBall` 跟踪；生成器保证同一时间只维护一个活动球，Photon 实例销毁后引用自动失效。
- 雾沼五座钟塔的稳定运行时锚点是 `GhostFire`：它继承 `GloomSafeZone`，注册到 `GloomSafeZone.ALL_GLOOM_SAFE_ZONES`；原版 `BellringerBadge` 逻辑正是统计 5 个已点亮的 `GhostFire`。
- 动态危险与钟塔本轮仅完成可行性调研，尚未加入目录、配置或扫描；Release 构建通过 `0 warnings / 0 errors` 并覆盖 r2modman profile DLL。

## 2026-08-16 场景目标接入

- 已新增独立 `ThingSceneTargetType` 目录和 `SelectedSceneTargetTypes` 配置，窗口可在“危险”分类选择森蕈僵尸、甲虫、风滚草、鬼球，并在“地标”分类选择雾沼钟塔。
- 场景目标与 `Item`、`Luggage` 使用独立的选择集合和字符串配置持久化，不分配虚构 itemID；“仅显示已选”、搜索、类别筛选、批量选择/清除均已支持。
- 森蕈僵尸从 `ZombieManager.Instance.zombies` 跟踪并排除 `State.Dead`；甲虫从 `MobManager.instance.mobs.OfType<Beetle>()` 跟踪；风滚草每 0.5 秒使用 `FindObjectsByType<TumbleWeed>` 补扫；GhostBall 使用 `GhostBallSpawner.Instance.currentGhostBall`。
- 雾沼钟塔从 `GloomSafeZone.ALL_GLOOM_SAFE_ZONES.OfType<GhostFire>()` 跟踪，标签使用游戏名称优先并追加“已点亮/未点亮”状态。
- ModConfig 增加 `SelectedSceneTargetTypes` 的中英文名称和说明，明确该配置由 `Alt+C` 窗口维护。
- Release 构建通过：`0 warnings / 0 errors`；产物为 r2modman `2.0.a` profile 中的 `WhereIsThing.dll`。

## 2026-08-16 第一批危险目标接入

- 场景目录新增“危险生物”“自然危险”“机关陷阱”分类：危险生物为森蕈僵尸、甲虫、蝎子、蜘蛛、蜂群、Scoutmaster；自然危险为风滚草、GhostBall、地刺、蚁狮、捕蝇草、龙卷风和未摘下的晚安莓；机关陷阱为箭矢发射器、移动锯刃、滚刺机关、摆斧机关。
- 甲虫和蝎子共用 `MobManager.instance.mobs` 的一次遍历；其余目标仅在用户勾选对应类型时，以其 2.1.a 明确组件类型在现有 0.5 秒刷新周期扫描。
- 目标类型已加入 Alt+C 目录、搜索、仅显示已选、配置持久化和 ModConfig 中英文枚举显示；场景目标仍不受地面/手持/背包/行李箱范围开关限制。
- 用户明确要求本批不加入青蛙舌，故没有枚举、窗口项目或扫描分支；未加入全局环境状态、易刷屏静态地形，以及已由普通物品追踪覆盖的危险物。
- Release 构建通过：`0 warnings / 0 errors`；`WhereIsThing.dll` 已输出至 r2modman `2.0.a` profile，大小 `75776` 字节。

## 2026-08-16 同名物品与场景目标去重

- 修复蝎子等对象在窗口中同时出现“物品组”和“危险生物”两个同名入口的问题；目录现在会把英文游戏名相同的物品组与场景目标合并成一个联合条目，并使用场景行为分类。
- 联合条目勾选/取消时同步更新 itemID 和 `ThingSceneTargetType`；旧配置中任一侧已选都会在目录加载时补齐另一侧并持久化。
- 地面 `MobItem` 在对应场景目标已选时跳过普通物品标签，由 `MobManager` 统一显示；手持和背包形态仍走原物品范围逻辑，解决同一只蝎子叠加两层文字的问题。
- Release 构建通过：`0 warnings / 0 errors`，DLL 已覆盖到 r2modman `2.0.a` profile。

## 2026-08-16 行李箱范围自动化与杂项审计

- 移除选择窗口中的“Luggage / 行李箱”范围复选框，保留 Ground、Held、Backpack 三项手动范围。
- 行李箱扫描入口和标签有效性不再读取手动 `LocationScopes.Luggage` 位；只要 `SelectedLuggageTypes` 非空就扫描，全部取消后自动停止。
- 应用窗口配置和加载旧配置时都会自动同步 `LocationScopes.Luggage` 位；该枚举值及旧 `SelectedLuggage` 配置仍保留，避免旧配置失效，但不再作为新的手动入口。
- ModConfig 的 `LocationScopes` 中英文说明已改为提示：行李箱范围由已选行李箱类型自动控制。
- 使用 UnityPy 读取 2.1.a `resources.assets` 和 `SerializedTermsData`，发现当前目录按英文显示名合并后有 33 个 `Misc` 组（194 个物品 ID）；已将完整清单和建议写入 `README.md`，当前未未经用户确认直接重分类。
- Release 构建通过：`0 warnings / 0 errors`；DLL `76800` 字节，已覆盖 `C:\Users\Administrator\AppData\Roaming\r2modmanPlus-local\PEAK\profiles\2.0.a\BepInEx\plugins\WhereIsThing.dll`。

## 2026-08-16 A1+A2+B1+B2+B3

- 森蕈僵尸标签不再使用僵尸根节点位置，改为通过同一 GameObject 上的 `Character.Center` 提供躯干坐标。
- 普通行李箱标签改用 `Luggage.Center()` 的 bounds 中心；行李箱分类通过反射调用游戏 `Spawner.GetSpawnPool()`，正确处理 `LuggageBig`/`LuggageSmall` 的高度池，而不是直接读取始终为 `None` 的序列化 `spawnPool`。
- 行李箱额外按 prefab 名称识别 Ancient、Cursed、Clown，保留 RespawnChest 类型判断；无法识别的运行时对象仍归入 Other，避免漏标。
- 分类新增“生存工具”，并完成 B1/B2/B3：早起虫儿、生物蜂巢、医疗、武器、棋类/运动、食物/菌类和生存工具均脱离 Misc；AK 使用完整名称判断，避免与 Snake 的字串重叠。
- 2.1.a 资源级回归：194 个物品 ID，分类后 `Misc=0`，同名变体仍保持合并。
- Release 构建通过：`0 warnings / 0 errors`；DLL 已覆盖到 `2.0.a` profile。

## 2026-08-16 晚安莓目标名称修正

- `NapberryHypnoOrb` 的中文显示名改为“未摘下的晚安莓”，英文改为 `Unpicked Napberry`，名称依据 2.1.a 本地化表中的 `NAME_NAPBERRY = NAPBERRY / 晚安莓`。
- 确认它与 `GhostBall` 是两个独立对象：前者由 `OrbThatMakesYouSleepy` 表示，后者由 `Peak.GhostBall`/`GhostBallSpawner` 表示；英文 `Ghost Ball` 不用于晚安莓目标，避免两个自然危险入口混淆。

## 尚未完成

- 尚未在 2.1.a 实机确认物品数据库加载时机、标签遮挡、背包内容位置和大量标签性能。
- 尚未确认所有物品 prefab 的 `itemState` / `data` 生命周期，尤其是手持和嵌套背包情况。
- 尚未实机确认动态目标在多人非主机端的管理器列表同步、钟塔标签的视觉锚点，以及同时显示多只风滚草时的性能。
- 暂未接入原版 `MenuWindow` 类型，因为其 `Open`/`Close` 生命周期有 internal 边界；当前窗口保持独立 Overlay，并手动管理鼠标状态。
