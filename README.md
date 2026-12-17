# 合成大西瓜（Watermelon）

基于 Unity 2022.3（URP 2D、Android 竖屏）的合成类 2D 休闲小游戏：拖动水果调整落点，相同等级的水果碰撞后合成更高级水果；水果堆过死亡线并停留超时即游戏结束。

## 当前进度

| 阶段 | 状态 | 内容 |
|---|---|---|
| 基础质量 | 已完成 | 存档与设置、显式接线、对象池、面板 Prefab 化、首局教程、安全区适配、程序集拆分与 EditMode 测试 |
| 留存与变现 | 已完成 | 金币经济、复活、7 日每日奖励、本地 Top 10 排行榜、分享/评分入口、广告抽象层与 Mock 广告、水果配置数据化 |
| 发布准备 | 进行中 | 已完成包名、IL2CPP、ARMv7 + ARM64、竖屏锁定、应用图标、背景自适应与广告测试面板；正式签名、合规、真机验收等待补全 |

当前版本号：`0.1.0`

## 玩法

- 按住屏幕（鼠标左键）左右拖动当前水果，松手后水果受重力下落。
- 两个**相同等级**的水果碰撞后合成高一级水果并得分；最高级为 `Fruit6`，不再合成。
- 水果在红色死亡线区域停留超过阈值（默认 2 秒）判定游戏结束。
- 得分按 `(水果等级 + 1) × 10` 结算，合并同时产出金币。
- 首页 / 结算面板 / 对局 HUD 左上角“设置”可打开设置面板：音效、音乐、震动、重置存档（二次确认）、广告测试入口。

## 主要功能

### 核心流程与表现
- 状态机：`Ready`（首页）→ `InProgress`（对局）→ `GameOver`（结算）。
- 对象池复用水果、飘分文本与合并粒子，清场通过活跃水果登记表完成，不再全场景扫描。
- DOTween 动画：面板切换淡入/弹入、子元素依次入场、分数脉冲、最高分破纪录闪烁、按钮悬停/按下反馈、相机抖动。
- 首局进入对局时显示玩法提示，确认后不再出现。
- 对局中打开设置会暂停时间（`Time.timeScale = 0`），关闭后恢复；按钮动画不受暂停影响。

### 存档与设置
- 存档以 JSON 存于 `PlayerPrefs`（键 `Watermelon.Profile.v1`，当前结构版本 3），包含最高分、金币、每日奖励进度、去广告开关、本地排行榜、累计局数、音效/音乐/震动开关与教程标记。
- 兼容旧最高分键 `WatermelonHighScore` 的只读迁移；坏档或高版本存档会备份原文并回退默认档。
- 设置项修改即保存；重置存档会清空最高分与金币、恢复默认开关，并重新显示教程。

### 金币与复活
- 合并获得金币，存档记录金币余额与历史累计；首页与结算展示金币，结算展示本局获得金币。
- 每局一次复活机会：5 秒实时倒计时内可选择观看激励广告或消耗金币复活；复活后清除死亡线以上水果并给予短暂保护。放弃、倒计时结束或广告未完成都会直接进入结算。

### 每日奖励与本地排行榜
- 7 日循环每日奖励，按 UTC 日期跨天，支持连续与断签重置；奖励数值由 `DailyRewards` 配置资产定义。
- 本地排行榜保留前 10 条记录（玩家名、分数、UTC 时间），结算高亮本次名次，数据随存档持久化。

### 广告与分享
- 广告通过 `IAdService` 抽象（激励、插屏、Banner、去广告标记）。
- 默认使用 `MockAdService`：提供模拟广告流程与调试按钮（立即看完 / 播放失败 / 用户跳过），便于在无广告 SDK 环境调试奖励发放逻辑。
- 已提供 `UnityAdsService` 适配骨架（激励/插屏/Banner 回调与频控）；未填写正式广告位 ID 时回退到 Mock，正式使用前需在 Inspector 配置对应 ID。
- 分享会把分数文案复制到剪贴板并尝试调起系统邮件；评分入口在配置应用标识后跳转应用商店，未配置时隐藏。

### 数据配置
- 水果合并分与生成权重由 `Assets/Resources/Config/Fruits.asset`（`FruitConfig`）配置；等级仍为 6 级。
- 每日奖励由 `Assets/Resources/Config/DailyRewards.asset` 配置。

## 运行与开发

- 引擎版本：**Unity 2022.3.62f2c1**。
- 打开场景：`Assets/Scenes/SampleScene.unity`。
- 主要依赖：URP 2D（`com.unity.render-pipelines.universal 14.0.12`）、DOTween、TextMeshPro、Test Framework 1.1.33、Unity Ads 4.12.0（Advertisement Legacy）。
- 编辑器菜单：
  - `Watermelon/Setup Assets`：补齐缺失的粒子、飘分、面板等 Prefab 与测试面板。
  - `Watermelon/Setup Scene`：幂等重建/修复 Canvas、安全区、主面板、对象池与场景引用绑定，可重复执行。
- 音频资源暂未加入：三个音效插槽为空，对应播放静默跳过，不报错；音乐开关只做持久化。

## 目录结构

```
Assets/
  Scenes/SampleScene.unity        主场景
  Scripts/
    GameManager.cs                游戏总控、状态机、生成调度、合并结算
    Fruit.cs                      水果状态机、拖拽、下落、碰撞合并
    DeathLine.cs                  死亡线判定
    UIManager.cs                  面板切换、分数/金币/预览更新
    AudioManager.cs               音效播放与开关
    EffectsManager.cs             合并粒子与相机抖动
    ScorePopup*.cs                飘分动画与池化
    VibrationManager.cs           震动反馈
    UIButtonAnimator.cs           按钮交互动画
    FruitConfig.cs                水果合并分/权重配置
    Data/                         存档模型、存档服务、每日奖励、排行榜数据
    Services/                     对象池、广告接口/Mock/Unity Ads 适配、分享服务、背景适配
    UI/                           设置、复活、每日奖励、排行榜、教程、广告测试面板与安全区适配
  Editor/                         场景与 Prefab 搭建工具
  Prefab/                         水果、特效、UI 面板与飘分预制体
  Resources/Config/               水果与每日奖励配置资产
  Tests/EditMode/                 EditMode 测试
  Settings/                       URP 渲染配置
  Plugins/Demigiant/DOTween/      第三方补间库
Packages/                         包清单
ProjectSettings/                  工程与构建设置
```

## 测试

Unity 菜单 `Window → General → Test Runner` → **EditMode** → 运行 `Watermelon.Tests.EditMode`。
覆盖存档加载/容错/迁移/重置、金币经济、每日奖励、排行榜等；测试使用内存存储，不读写真实存档。

## 已知限制与后续

- 广告：正式广告位 ID 尚未配置，默认走 Mock；需要接入真实广告账号后替换配置。
- 发布：当前为 debug 签名，正式发布前需配置发布签名；隐私政策、合规声明、真机适配与性能验收待完成。
- 音频：无音频资源，音效与 BGM 仅保留接口与开关。
- 可选后续：在线排行榜、本地通知、内购去广告、多语言、埋点分析与远程配置。

## License

MIT License（见 `LICENSE`）。
