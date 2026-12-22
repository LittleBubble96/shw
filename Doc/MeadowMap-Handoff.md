# 《森林开拓者》地图原型与框架接入交接

更新于 2026-12-20。Unity 工程为 `TEngine/UnityProject`，本轮使用 2022.3.62f3c1。下文所有 `Assets/` 路径均相对该工程。

## 1. 新对话从这里开始

**最新进度为居民概况、村庄管理、逐栋派工和民居施工已接入。** 下文第 2 至 6 节保留原型阶段记录，若与以下进度冲突，以本节为准。

- [建筑表](../TEngine/Configs/GameConfig/Datas/ForestBuilding.xlsx) 管理村庄、瞭望塔、民居及三种生产建筑的视距、造价、岗位、产量、住房容量和施工量。建筑 ID 对应 `SiteKind`，名称从多语言表读取。改表后执行 Unity 菜单 `TEngine/Luban/转表`。探索者视距仍在 Inspector。
- 在[建造菜单](Art/MeadowMap/HUD/ForestHomeCard.png)选建筑，点击己方空地确认。生产建筑即时落地，瞭望塔仍免费。民居消耗 12 木材和 8 石料，需 12 人秒，完工后人口上限增加 2。一次只施工一栋，撤走全部建筑工会暂停。拆除不返还材料，若拆除后住房不足则禁止拆除。
- [居民页](Art/MeadowMap/HUD/ForestResidents.png)只查看人口、闲置人数、职业分布和状态。点击地图村庄或底栏[村庄](Art/MeadowMap/HUD/ForestVillage.png)招募、调整村庄基础岗位及建筑工。点击探索者控制移动。
- 点击[农场、伐木场或采石场](Art/MeadowMap/HUD/ForestProduction.png)，在详情中用加减按钮给该栋建筑派工。新建筑默认无人，同类建筑各自分配，拆除只释放本栋工人。每 60 秒按结算时的在岗人数产出并扣除口粮，缺粮时木石产量减半。地图资源储量尚不扣减。换图重开，无存档。
- 本轮在 Unity 独立地图验证了居民概况、村庄管理、民居建拆和逐栋派工。运行 `Tools/Forest Map/Check vision and movement` 可复测地图、库存和岗位规则。未验证微信真机。后续可考虑自由选址与世界树布局 C。

新聊天可直接发送以下内容：

> 接手《森林开拓者》。请先读 Doc/MeadowMap-Handoff.md 和 TEngine/AGENTS.md，核对当前工作区与实际运行截图。先给出下一步最小可验证的开发方案，等我确认后再修改代码。

- 先读 `TEngine/AGENTS.md`。同一条业务规则只实现一次，复用现有入口。迭代时替换旧实现，清掉旧入口和兼容分支。校验集中在输入和资源边界。Demo 只维护当前存档结构。
- 以当前工作区为准。交接时 Git HEAD 为 `ae064ee`，大量地图脚本、场景配套资源、.meta 和预览图仍未跟踪。仅检出该提交无法还原原型。保留现场和其他功能的改动，勿清理未跟踪文件或重置仓库。
- 正式入口为 [main.unity](../TEngine/UnityProject/Assets/Scenes/main.unity) → 首页「出发」→ 森林地图 → 右上齿轮 →「返回主页」。另一个开始按钮仍是旧关卡。也可以单独打开 [MeadowMap.unity](../TEngine/UnityProject/Assets/AssetRaw/Scenes/MeadowMap.unity) 进入 Play，独立模式不显示返回。

## 2. 游戏方向与已定决策

目标为横屏微信小游戏单机策略，采用可暂停即时制，俯视调度单位。当前只实现了即时移动。旧文档 `Doc/游戏总体方案.md` 的射击玩法不在本项目范围。

- 童话奇幻森林与局部腐化势力。居民可能是人类或其他物种，不要把居民、职业和物种写死为动物。天然敌对势力与可外交文明分开考虑，均未实装。
- 玩家希望自由选址。下表的 C 布局以后应按选址中心计算相对位置，现阶段仍是固定开局。
- 先做一条完整胜利路线，当前建议优先繁荣胜利和森林圣城。自然、科技、生命等路线留待后续。世界树 Lv.5 解锁胜利工程、繁荣评分及各项数值仍是设计草案。
- 不设常驻固定任务清单。左侧只留消息入口，未来通过动态需求、事件、可选里程碑和多途径成长引导发展。
- 生产建筑的「工作岗位」表示可分配的劳动力数量，民居用「人口上限」。地图资源储量与文明可用库存分开。农场产量、临河加成、造价等目前仅为 UI 示例。

**中心布局已选 C，尚未落地。**

| 位置 | 当前原型 | 计划用途 |
| --- | --- | --- |
| (0,0) | 村庄 | 世界树幼苗，代表文明等级，提供全局加成和成长时的三选一 |
| (-1,0) | 邻近地块 | 村庄，负责招募、仓储、管理和扩张 |
| (1,0) | 白鹿探索者 | 保留白鹿开局位置 |

开局现有中心及周围共 7 格己方领土。资源生成目前为中心留空，并在周围安排食物、木材、石料。改布局时同步调整资源生成，防止村庄压住资源，检查初始视野和资源可达性。

现有草地、河流、海洋和羊皮纸迷雾已经认可。新增美术使用透明底、暖色水彩剪纸。**场景建筑和树木、石头遵循同一条规则，离地的外轮廓保留浅色木板厚度，接触地面处断开木边。** 参照 `PlumTreeMain` 和 `MossRock`，屋顶、屋檐和悬空侧边露出木板，墙脚、柱脚和岩石落地处直接贴地，用草、碎石和轻柔接触阴影衔接。不要横铺底板、展台或整块地皮。场景建筑以[六种建筑近景](Art/MeadowMap/HUD/BuildingsClose.png)和[地图远景](Art/MeadowMap/HUD/BuildingsMap.png)为准。农场、村庄和瞭望塔分别使用 `Assets/Scenes/` 下的 `Farm.png`、`VillageHall.png` 和 `Watchtower.png`，伐木场、采石场和民居使用 `Assets/Scenes/ForestBuildings.png` 中对应切片，菜单图标单独使用。用略俯视的三分之四视角、柔和的侧墙明暗、屋檐下的阴影和右侧木质切面体现厚度。沿用农场的低饱和水彩和纸张质感。换图时按实际墙脚调整精灵定位点，让门前和侧墙的接触阴影贴合底边。探索者和脚底阴影已缩小约 30%，不用重复缩放。

## 3. 当前能玩的内容

拖动和缩放地图，点击探索者或底栏「居民」后选目的地，右侧按钮可以停止移动。可在己方空地免费建造或拆除瞭望塔，观察视野变化。可切换网格、领土和资源标记，使用归位、全图、换图。资源标记默认关闭。换图会重开，当前没有存档。

| 模块 | 运行脚本位于 Assets/GameScripts/HotFix/GameLogic/Game/Forest 下 |
| --- | --- |
| 场景入口 | ForestScene 负责 TEngine 叠加加载、镜头交接、卸载和恢复首页。ForestLevel 挂在地图相机上，ForestMapView、ForestHud 为其分部类。ForestCamera 和 ForestMapInput 负责镜头和指针操作。|
| 单局 | ForestSession 持有 MapWorld、Scout、路径、目标与逻辑位置，按移动距离逐格推进，负责瞭望塔操作判定。换图重建单局并解除旧订阅。 |
| 地形 | `HexGrid.cs` 采用尖顶六边形轴坐标，默认半径 10，共 331 格，默认种子 42。`MeadowTerrain.cs` 生成草地、森林、丘陵、山峰、湖海。 |
| 河流与资源 | `RiverNetwork.cs` 用相邻格共享边连接河道，`RiverMesh.cs` 和 `MeadowRiver.shader` 绘制水面。`Deposits.cs` 分布木材、食物、石料、铁和鱼，记录数量，尚无采集生产。 |
| 地图规则 | `MapWorld.cs` 管理归属、村庄与瞭望塔，已有 Owner、SetOwner、CanBuild、Build、Demolish 等入口。中立为 0，玩家为 1。探索者用 BFS 寻路，可向未知区域探索，遇阻重算，避开山峰和水域，可跨普通河流。当前按时间逐格移动，到格更新视野。 |
| 视野与记忆 | `Vision.cs` 按阵营累计重叠视野，村庄、白鹿、塔的视距分别为 3、2、4 格。`MapMemory.cs` 保存上次看见的建筑和归属快照。 |
| 表现 | `MapActors.cs` 管理白鹿、村庄、瞭望塔和山峰。`FogView.cs`、`Parchment.shader`、`Parchment.png` 负责迷雾表现，依赖内置渲染管线的 OnRenderImage。`MeadowMap.shader` 绘制领土边界。 |

**重构时保留以下交互和视觉规则**

- 未探索区域显示空白羊皮纸。已探索但离开视野后显示旧地图，地形褐色、水面偏蓝，建筑和归属停留在上次看见时。重新进入视野才更新。当前可见区域正常彩色。
- 领土仅沿同阵营地块的最外围描边，己方薄荷绿，其他阵营用不同颜色，中立无边。地面保持原色。单格选中独立呈现，用内缩、圆角、半透明金色高亮。保留现有点击逻辑。
- 白鹿素材在 `Assets/AssetRaw/Actor/BaiLuPaper/Sprites`，村庄、塔、山峰素材在场景目录。移动 Unity 资源时保留 .meta 和 GUID。

多单位调度、AI、主动扩地、回合结算、经济、存读档、科技、世界树和胜利判定均未在地图原型中完成。

## 4. 工程接入和后续工作

**建议顺序，等用户选择。** 若先做配置，检查 `TEngine/Configs/GameConfig/gen_code_bin_to_project_lazyload.bat`、`GameScripts/HotFix/GameProto/ConfigSystem.cs` 和 `GameLogic/GameApp.cs`。先用现有村庄、瞭望塔与探索者的视距打通一条读取链，验证改表后地图视野、UI、换图和独立场景一致。避免保留 Inspector 和表格两套规则。若先做自由选址，重点检查 `MapWorld` 构造函数、`ForestSession`、地形和资源生成对原点的假设。后续再分步做时间、经济、存档、居民、扩地与第一条胜利路线。

- 启动沿用 ProcedureLoadAssembly → GameApp.Entrance → StartGameLogic → UIHome。UIHomeLevelTabContentWidget.EnterLevelAsync 复用原家园按钮。主场景保留音频监听器，地图退出时恢复主镜头。
- 森林脚本随 GameLogic 热更。场景通过 AssetRaw/Scenes 的文件名地址 MeadowMap 加载。原脚本及场景保留 GUID，贴图和 Shader 仍由场景直接引用。
- 地图已使用 GameModule.UI 的 UIForestMain，场景参数仍沿用 Inspector。后续配置使用 Configs/GameConfig 下 Luban 生成脚本和 GameProto/ConfigSystem。旧 CorePlay 启动及预热仍服务另一个首页按钮。
- 后续时间推进由单局控制，暂停时应允许查看地图。存档需要保留种子、地块变化、移动进度、实体标识、资源与各阵营历史快照，恢复后重建实时视野。未决定下一阶段实施范围。
- 布局 C 仍待实施。首批候选建筑为世界树、村庄、瞭望塔、农场、伐木场、采石场、民居、仓库。

## 5. 森林横屏 UI

- **包体优先。** 沿透明边界紧凑切图，能复用就复用，面板按钮尽量九宫格，文字和数值由组件绘制。仅少量草叶装饰。代码引用的节点与字段使用 `m_` 前缀，模块设独立根节点，例如 `titleRoot/bg` 和 `titleRoot/m_title`。按锚点及安全区适配，避免改动首页共享画布。
- [预制体生成器](../TEngine/UnityProject/Assets/Scenes/Editor/ForestPrefabBuilder.cs) · [运行时界面代码](../TEngine/UnityProject/Assets/GameScripts/HotFix/GameLogic/UI/Forest) · [地图与单局代码](../TEngine/UnityProject/Assets/GameScripts/HotFix/GameLogic/Game/Forest) · [图集](../TEngine/UnityProject/Assets/AssetRaw/UI/Forest/ForestSprites.png)
- [完整布局预览](Art/MeadowMap/HUD/ForestMain.png) · [瞭望塔选址](Art/MeadowMap/HUD/ForestBuild.png)。图中资源、倍速、造价为编辑器样例。当前运行时瞭望塔仍免费，底栏「居民」暂时选择探索者，「村庄」定位初始村庄。后续若做自由选址应同步改掉原点定位。

- [预制体](../TEngine/UnityProject/Assets/AssetRaw/UI/Forest/UIForestMain.prefab) 由 GameLogic/UI/Forest 下的 UIForestMain、ForestHudView 和 ForestMiniMap 驱动。独立场景 Play 加载同一份预制体。代码绑定节点用 m_ 前缀，标题、日期、造价等模块独立分组。以 1600×900 为基准，左右锚定建造栏，按安全区缩放。
- 底栏「建造」打开六张卡片，点卡片查看详情。仅瞭望塔已开放，点「选择位置」或再次点塔后选择己方空地。左下小地图可点击定位、收起、切换图层。铃铛查看探索数，齿轮可换图。仓库、势力等灰色功能尚未开放。
- 编辑器 Play 选中 UIForestMain 实例，在 ForestHudView 组件菜单点「切换预览数据」，查看带资源、倍速、造价的排版。示例数据不参与模拟。[默认状态](Art/MeadowMap/HUD/ForestLive.png) · [建造预览](Art/MeadowMap/HUD/ForestTip.png) · [宽屏预览](Art/MeadowMap/HUD/ForestWideTip.png)
- ForestSprites.png 为单张 512×512 多精灵图集。四个底图支持九宫格，圆形按钮等比缩放。原稿和工具在 Tools/ForestUI，均不进 Unity 包。森林界面使用资源圆体 CN Medium 的 TMP 主字库。更新 Language.xlsx 后在 Unity 使用 TEngine/Luban/转表，导出时同时收集森林脚本与预制体生成器中的汉字。启动界面和调试工具使用同款精简字体，改动这些界面文字后运行 Tools/ForestUI/BuildLegacyFont.ps1。Tools/Forest Map/Rebuild UI prefab 会覆盖手工修改，修改生成器后再使用。
- 已跑正式首页进出两轮、独立场景、瞭望塔建拆、换图和按钮射线检查，正式场景使用 1280×720 和 1600×720 离屏渲染。尚未验证微信真机、安全区胶囊和实际包体。

## 6. 验证与参考

- [MapWorldChecks.cs](../TEngine/UnityProject/Assets/Scenes/Editor/MapWorldChecks.cs) 提供 Unity 菜单 `Tools/Forest Map/Check vision and movement`，包含 50 个种子的循环检查。逻辑检查之外，还要在 Play 里核对后处理、视野重叠、旧地图信息和边界显示。
- 之前出现过 Main Camera 脚本或 riverShader 引用丢失，导致创建材质时 shader 为空。此前已修正场景引用。若复现，先检查场景 m_Script、riverShader、对应 .meta GUID 和 Console 首条异常，保存重开后复测。
- 正式工程使用 Unity 2022.3.62f2 验证。Library/MeadowReferenceTest 中的辅助脚本不属于正式源码。微信打包、真机触控和视觉复核仍待进行。
- [早期接入笔记](Art/MeadowMap/Integration.md) 可作补充。边界参考 [MintBorder](Art/MeadowMap/MintBorder.png) 和 [MintVillage](Art/MeadowMap/MintVillage.png)，迷雾参考 [paperAtlas](Art/MeadowMap/paperAtlas.png)。截图来自不同阶段，以当前代码和上面的最新决策为准。
