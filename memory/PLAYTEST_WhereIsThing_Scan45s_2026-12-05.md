# WhereIsThing 按 C 后的 45 秒阶段耗时

2026-12-05，2.0.a，WhereIsThing 0.2.1-dev.20261205.scanstalls，WhySoLaggy 1.0.5-dev.20261205.framegc。本局的 402 份阶段报告中，35 份到期，366 份被再次按 C 提前结束，1 份在退出时结束。以下明细只取 35 个完整窗口，涵盖机场、进入关卡和游玩。

35 个窗口合计 194,139 次 Update。按调用数加权，每次 Update 平均 0.2413 ms。标签投影占累计 Update 的 84.2%。完成 45 秒的窗口属于连续观测段，玩家频繁按 C 的时段主要出现在短窗口。

## 全部已计时阶段

单位为毫秒。单次均值取累计耗时除以执行次数。每窗累计均值取累计耗时除以 35。刷新与扫描按各自频率执行。父阶段包含内部计时，如 NetworkDiscovery 包含 NetworkCleanup、LabelRefresh 包含 RegisteredTargets。峰值帧按实际 UnityFrame 对齐，GC 列为该游戏帧的回收次数。

| 阶段 | 有记录的窗口 | 执行次数 | 单次均值 | 每窗累计均值 | 单次最高 | Unity 帧 | 整帧耗时 | 整帧 GC |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Update | 35 | 194,139 | 0.24130 | 1338.456 | 74.7963 | [345127](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_203535_389.csv:4348) | 94.389 | 1 |
| NetworkDiscovery | 35 | 190,970 | 0.02301 | 125.567 | 35.2891 | [53562](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32051) | 81.787 | 0 |
| ClassificationRetries | 35 | 190,970 | 0.00133 | 7.271 | 1.5270 | [209731](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_201317_564.csv:8529) | 14.427 | 0 |
| NetworkCleanup | 35 | 303 | 0.29891 | 2.588 | 0.5450 | [267400](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_202146_592.csv:14089) | 7.993 | 0 |
| LabelRefresh | 35 | 3,083 | 0.37901 | 33.386 | 66.4929 | [339518](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_203125_818.csv:33051) | 75.708 | 1 |
| LabelProjection | 35 | 190,970 | 0.20659 | 1127.191 | 63.5819 | [285609](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_202613_069.csv:5283) | 74.530 | 1 |
| Scene00Statues | 35 | 604 | 0.07243 | 1.250 | 9.4103 | [53554](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32032) | 277.336 | 0 |
| Scene01Tumbleweed | 35 | 307 | 0.00569 | 0.050 | 1.0335 | [25904](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3859) | 38.151 | 0 |
| Scene02GloomBell | 35 | 307 | 0.00176 | 0.015 | 0.0061 | [25905](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3860) | 11.283 | 0 |
| Scene03Spider | 35 | 307 | 0.00255 | 0.022 | 0.0265 | [25906](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3861) | 8.050 | 0 |
| Scene04Bees | 35 | 307 | 0.00246 | 0.022 | 0.0334 | [25907](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3862) | 4.856 | 0 |
| Scene05Scoutmaster | 35 | 307 | 0.00222 | 0.019 | 0.1149 | [25908](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3863) | 8.126 | 0 |
| Scene06Spikes | 35 | 307 | 0.00204 | 0.018 | 0.2440 | [25909](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3864) | 4.506 | 0 |
| Scene07Antlion | 35 | 307 | 0.00224 | 0.020 | 0.0335 | [25910](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3865) | 3.431 | 0 |
| Scene08Venus | 35 | 307 | 0.00267 | 0.023 | 0.0386 | [25911](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3866) | 6.964 | 0 |
| Scene09Tornado | 35 | 307 | 0.00226 | 0.020 | 0.0383 | [25912](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3867) | 3.425 | 0 |
| Scene10Napberry | 35 | 307 | 2.52255 | 22.126 | 72.7927 | [594004](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_210803_783.csv:5971) | 79.822 | 1 |
| Scene11Arrows | 35 | 305 | 0.00233 | 0.020 | 0.0346 | [25914](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3869) | 6.927 | 0 |
| Scene12Saw | 35 | 305 | 0.00255 | 0.022 | 0.0353 | [25915](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3870) | 4.504 | 0 |
| Scene13Roller | 35 | 305 | 0.00251 | 0.022 | 0.0354 | [25916](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3871) | 3.590 | 0 |
| Scene14Axe | 35 | 305 | 0.00260 | 0.023 | 0.0341 | [25917](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3872) | 6.574 | 0 |
| Scene15Jellyfish | 35 | 304 | 0.00243 | 0.021 | 0.0339 | [25918](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3873) | 7.706 | 0 |
| Scene17RunSettings | 35 | 304 | 0.00467 | 0.041 | 0.5140 | [25919](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:3874) | 4.258 | 0 |
| Scene18RootItems | 35 | 304 | 0.11233 | 0.976 | 2.0669 | [184017](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_200834_994.csv:8246) | 11.973 | 0 |
| Scene19RootFakeItems | 35 | 593 | 0.03211 | 0.544 | 0.3934 | [53576](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32065) | 14.715 | 0 |
| PickupSceneQuery | 2 | 2 | 6.96110 | 0.398 | 9.4081 | [53554](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32032) | 277.336 | 0 |
| RegisteredTargets | 35 | 3,083 | 0.29122 | 25.652 | 65.9044 | [339518](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_203125_818.csv:33051) | 75.708 | 1 |
| LabelTextRefresh | 35 | 3,083 | 0.07347 | 6.471 | 0.6401 | [339213](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_203125_818.csv:32718) | 11.097 | 0 |
| NetworkClassify | 35 | 1,825 | 0.10075 | 5.253 | 35.2783 | [53562](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32051) | 81.787 | 0 |
| Scene20Condor | 35 | 305 | 0.00675 | 0.059 | 0.7898 | [533934](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_210040_486.csv:10456) | 7.106 | 0 |
| ZombieProximityCheck | 35 | 6,058 | 0.00123 | 0.213 | 0.0175 | [212656](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_201317_564.csv:12496) | 23.544 | 0 |
| StatueParents | 34 | 35,076 | 0.00033 | 0.333 | 0.0381 | [728913](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_212152_016.csv:12497) | 7.634 | 0 |
| StatueFragment | 15 | 111 | 0.01499 | 0.048 | 0.4899 | [53557](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_194723_941.csv:32045) | 70.789 | 0 |
| CreateLabel | 25 | 288 | 0.26065 | 2.145 | 0.5901 | [184017](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_200834_994.csv:8246) | 11.973 | 0 |
| WarningHudUpdate | 1 | 3 | 0.05110 | 0.004 | 0.0625 | [270011](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_202146_592.csv:17370) | 11.609 | 0 |
| WarningSoundPrepare | 1 | 1 | 0.00280 | 0.000 | 0.0028 | [268528](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_202146_592.csv:15536) | 13.935 | 0 |
| ZombieSoundPlay | 1 | 1 | 1.56460 | 0.045 | 1.5646 | [268528](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_202146_592.csv:15536) | 13.935 | 0 |
| CondorWarningEvent | 2 | 2 | 0.00400 | 0.000 | 0.0075 | [553761](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/whysolaggy_data_size_20261205_210040_486.csv:32360) | 21.294 | 0 |

## 每个完整窗口

左列是报告保存时间（北京时间），链接到该次原始报告。阶段列是对应 45 秒内累计的毫秒数。P95 列沿用该窗口的直方图上界。

| 保存时间 | Update 次数 | Update 均值 ms | Update P95 上界 ms | Update 累计 | 投影累计 | 网络发现累计 | 标签刷新累计 | 晚安莓阶段累计 | 窗口 GC |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| [19:45:06](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-114506-788-2a713a7ceea840bfa9e63b7421e887b7.txt) | 9,721 | 0.0253 | 0.0254 | 245.55 | 101.48 | 82.19 | 14.62 | 0.31 | 4 |
| [19:46:54](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-114654-721-c02f9dd7a0814d4598fac59b24fa294d.txt) | 6,827 | 0.0900 | 0.4064 | 614.72 | 361.38 | 189.45 | 27.86 | 0.02 | 14 |
| [19:55:30](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-115530-246-e811134a679e45acaeb17bf53a6bcbd4.txt) | 5,038 | 0.2756 | 0.5120 | 1388.39 | 1252.96 | 88.86 | 24.26 | 0.01 | 12 |
| [19:56:21](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-115621-358-8d87e4b0f97741689dbd8df2f03b3e12.txt) | 5,681 | 0.2742 | 0.5120 | 1557.46 | 1398.36 | 109.17 | 25.12 | 0.02 | 5 |
| [19:58:58](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-115858-476-e2066b3583ee4216a2849d3bba47898d.txt) | 5,558 | 0.2685 | 0.5120 | 1492.15 | 1345.98 | 96.52 | 25.07 | 0.02 | 4 |
| [20:02:23](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-120223-984-26df6a99fa564146a3938d4108dec6ab.txt) | 5,107 | 0.1781 | 0.6451 | 909.42 | 814.48 | 59.00 | 18.79 | 0.00 | 14 |
| [20:05:40](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-120540-582-696ed30e9b37458385f629c068757c46.txt) | 3,959 | 0.4770 | 1.0240 | 1888.55 | 1642.33 | 164.52 | 58.94 | 0.01 | 6 |
| [20:09:00](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-120900-487-60643236fede4357b1727fe9456cea94.txt) | 4,163 | 0.4342 | 1.0240 | 1807.75 | 1593.71 | 146.82 | 45.93 | 0.01 | 5 |
| [20:10:22](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-121022-371-221c4e6411ad48b8b40064697da90b8b.txt) | 3,988 | 0.4331 | 1.0240 | 1727.34 | 1515.60 | 144.44 | 46.75 | 0.01 | 5 |
| [20:11:33](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-121133-115-e1ea53b56bda410fbc8ddf0d8b19cb18.txt) | 4,293 | 0.4116 | 1.0240 | 1766.94 | 1575.21 | 123.77 | 45.83 | 0.02 | 5 |
| [20:14:24](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-121424-659-c03b022ef98341929e3ffcdb62fd1205.txt) | 4,376 | 0.4117 | 1.0240 | 1801.65 | 1586.43 | 149.50 | 44.08 | 0.02 | 6 |
| [20:20:08](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-122008-222-38004dc18b544998899880f613a03449.txt) | 4,275 | 0.2961 | 0.8127 | 1265.90 | 1067.59 | 135.43 | 40.06 | 0.02 | 5 |
| [20:22:33](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-122233-504-76d830efb4914f46a628cd21af69a6df.txt) | 5,065 | 0.2863 | 0.6451 | 1450.30 | 1261.96 | 127.58 | 37.85 | 0.02 | 6 |
| [20:23:23](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-122323-884-bd8db54142ec438a963fe6f579df10c7.txt) | 5,312 | 0.2744 | 0.6451 | 1457.53 | 1263.34 | 131.51 | 38.78 | 0.02 | 4 |
| [20:24:41](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-122441-330-cf92d60e46c04a6ea33cd19d8d78556f.txt) | 4,653 | 0.3002 | 0.6451 | 1396.72 | 1184.53 | 146.17 | 43.19 | 0.02 | 5 |
| [20:27:20](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-122720-323-bb7b14dca85147d3bc784e35c497f19a.txt) | 5,293 | 0.2987 | 0.6451 | 1580.91 | 1349.00 | 154.55 | 41.72 | 0.02 | 5 |
| [20:31:13](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123113-434-9e0f6f1c8a254d1b826a745f68ec9b15.txt) | 4,091 | 1.0044 | 2.0480 | 4109.03 | 3784.41 | 164.57 | 136.63 | 0.02 | 4 |
| [20:32:35](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123235-410-f8f0a6def9d740a79d0affc7c5e01231.txt) | 4,836 | 0.4818 | 1.2902 | 2330.16 | 1904.67 | 266.48 | 53.32 | 0.02 | 6 |
| [20:34:41](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123441-186-4e0744fd8d03425cbf6c1673bdc237fa.txt) | 5,462 | 0.2593 | 0.5120 | 1416.29 | 1253.07 | 98.59 | 35.35 | 0.02 | 4 |
| [20:35:59](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123559-207-ada78d204a834476b20526a5e9575abd.txt) | 5,899 | 0.2849 | 0.6451 | 1680.43 | 1512.99 | 104.08 | 32.97 | 0.02 | 4 |
| [20:37:59](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123759-517-a3add5544a304c02b779b7dff1bd4e26.txt) | 5,586 | 0.2642 | 0.6451 | 1476.04 | 1296.02 | 118.53 | 31.68 | 0.02 | 14 |
| [20:40:22](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-124022-466-7a01a8d8026c49c8bbdc7ef182de8370.txt) | 5,550 | 0.2485 | 0.6451 | 1379.41 | 1220.22 | 98.08 | 30.98 | 0.02 | 4 |
| [20:48:16](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-124816-801-b2e405a97c5e49488c78d3adc69f4f54.txt) | 5,599 | 0.2314 | 0.5120 | 1295.66 | 1080.94 | 99.20 | 30.28 | 56.07 | 5 |
| [20:50:11](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-125011-702-5ef760dbdb04449fb6ae602378d2c727.txt) | 5,578 | 0.2360 | 0.5120 | 1316.41 | 1100.13 | 101.19 | 29.56 | 56.09 | 4 |
| [20:51:34](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-125134-816-6a0812dadc1f4cfabf9c5e7b1ffb1f1f.txt) | 5,779 | 0.2313 | 0.5120 | 1336.69 | 1109.81 | 111.81 | 29.75 | 55.73 | 4 |
| [20:55:00](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-125500-824-9fdcf14c7dbd408abd3020f71d3f5c62.txt) | 5,942 | 0.2356 | 0.5120 | 1399.89 | 1168.71 | 113.70 | 31.24 | 55.84 | 4 |
| [20:56:18](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-125618-373-82a00300da32410cbad7e0e06aca383f.txt) | 6,070 | 0.2187 | 0.5120 | 1327.74 | 1090.03 | 118.97 | 30.35 | 57.40 | 5 |
| [20:58:10](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-125810-673-d78fac474e71460497ca03dfbca4f6c1.txt) | 5,583 | 0.1468 | 0.3225 | 819.34 | 570.11 | 131.65 | 23.77 | 62.78 | 5 |
| [21:00:33](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-130033-279-830d15a67bc042699b1bb2d7a8d6cd3b.txt) | 5,553 | 0.1278 | 0.3225 | 709.74 | 498.83 | 114.94 | 14.44 | 53.06 | 4 |
| [21:02:15](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-130215-007-1a23badd65b447f6a650d7adc3085ae5.txt) | 5,851 | 0.1105 | 0.2560 | 646.26 | 440.65 | 107.75 | 13.79 | 54.78 | 4 |
| [21:05:51](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-130551-745-2dc2154617474862a45357740559c29f.txt) | 6,426 | 0.0916 | 0.2560 | 588.71 | 312.99 | 114.30 | 11.96 | 118.21 | 13 |
| [21:07:53](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-130753-351-e3a76773e1bc469eba340f58304687e6.txt) | 6,729 | 0.1070 | 0.2560 | 719.87 | 475.32 | 145.69 | 14.64 | 52.18 | 16 |
| [21:09:20](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-130920-997-16a722f4815b44aa8ca9cf1ca70cf418.txt) | 7,208 | 0.1067 | 0.2560 | 769.38 | 574.96 | 99.74 | 12.90 | 48.09 | 5 |
| [21:10:42](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-131042-037-82a946500e2a4e6d9974a695f5d352fc.txt) | 6,557 | 0.1048 | 0.2560 | 687.27 | 490.99 | 103.73 | 13.41 | 47.64 | 4 |
| [21:20:07](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-132007-988-482a692b325a4db18a85b5bd17ddad2f.txt) | 6,531 | 0.0745 | 0.2560 | 486.37 | 252.49 | 132.34 | 12.64 | 55.91 | 7 |

## 关卡内的重点记录

20:30:28 至 20:31:13 左右，4,091 帧内 Update 平均 1.004 ms，投影平均 0.925 ms。投影最慢帧记录到 236 个标签。同窗口 20:31:07 的刷新花了 66.493 ms，其中已登记目标刷新为 65.904 ms，该游戏帧发生 1 次 GC。

选中晚安莓植株的 13 个窗口内，116 次扫描累计 773.793 ms，平均每次 6.671 ms。21:05 左右有一个窗口查了 9 次，候选均为零。最慢的一次为 72.793 ms，该帧发生 1 次 GC。其余 8 次合计 45.419 ms。刷新逻辑在选中果实且包含地面范围时调用 FindObjectsByType<OrbThatMakesYouSleepy>。

20:22:23 的慢投影日志在投影自身区间内记录到 1 次 GC。其余阶段表里的 GC 来自 WhySoLaggy 帧边界，只能定位到同一整帧。阶段窗口从 BeginScan 成功后启动，首次按键进入 BeginScan 的耗时及阶段报告写盘不在新窗口的 Update 计时内。

## 新功能在本局的计时覆盖

复核范围为本局全部 402 份报告，包括提前结束的窗口。20:30:28 保存的窗口长 44.933 秒，再次按 C 时结束。这个窗口记录了 3 次配色变更，3 次均完成，最慢的一次用 8 帧完成。24 帧的标签改色累计 0.3505 ms，平均 0.0146 ms/处理帧，最高 0.0991 ms。峰值当时有 241 个标签。该计时覆盖已有标签的分批着色，色板打开、预览、保存配置和刷新窗口色块没有独立耗时。[改色报告](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-123028-428-84c290348207407a85cd4354c74aa608.txt:34)

最近 N 件筛选和日月定位共用投影阶段的计时。报告没有记录当前 N、候选数或日月定位的独立耗时。结束后配置为 NearestItemCount = 0。全关或删除预设的交互、逐帧 GC 读取和慢投影日志自身开销也缺少独立计时。

预警有独立采样。僵尸接近检查 19,119 次，平均 0.00118 ms，最高 0.0313 ms。秃鹫预警事件处理 4 次，最高 0.0075 ms。预警 HUD 更新 14 次，最高 20.9812 ms，当时的游戏帧为 38.3203 ms，帧内 GC 计数为零。[预警 HUD 记录](/C:/Users/Administrator/AppData/Roaming/r2modmanPlus-local/PEAK/profiles/2.0.a/BepInEx/WhereIsThing/diagnostics/phase-20261205-120637-698-71fc6b554b5f49b9b04ae3bef6694603.txt)
