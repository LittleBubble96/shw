# MeadowMap 接入说明

打开 Assets/Scenes/MeadowMap.unity 运行。Main Camera 上的 MeadowMap 负责创建本局、输入和渲染。模拟层可直接在编辑器测试中创建，不依赖摄像机或场景对象。通过 Tools → Forest Map → Check vision and movement 运行规则检查。

## 数据归属

- MapWorld 持有 Terrain、Rivers、资源、领土和建筑。坐标使用 Vector2Int(q,r)。六邻接、轴坐标距离和世界坐标换算均使用 HexGrid。
- MapWorld.Player 是当前本地阵营，0 为无主。通过 SetOwner 修改地块归属。所有权与视野独立，经过地块不会圈地。建筑随地块转移。释放有建筑的地块之前先拆除建筑。
- 每个阵营有独立的 Sight(faction)。以 At(cell) 区分 Unseen、Remembered、Visible。静态资源使用 Survey(cell,faction) 查询。动态敌人只应在 Visible 时绘制，不能直接用地形字典判断。
- 地块信息分布在以同一坐标为键的各系统中。通行和建造规则集中在 Passable、CanBuild。当前陆地单位可过普通河流，禁入山峰、水域。Plan 根据已知地图搜索，实际 Step 再校验相邻关系与真实地形。
- 本局结束时 MeadowMap.NewGame 会更换整个 MapWorld 实例。外部系统不要跨局缓存旧的 Sight、单位、路径或建筑 ID。目前未实现存档。

## 历史地图

通过 world.Memory(faction) 读取当前阵营最后看见的建筑与领土归属。观察者首次进入游戏时创建这份记录，离开视野后保留快照。新建筑通过 MapActors 刷新历史状态。动态单位仅在当前可见时绘制。Parchment.shader 使用内置渲染管线的相机 OnRenderImage，运行模式下检查最终画面。

## 接入视野

每个可提供视野的对象仅分配一次 ID。位置或视野半径变化时更新原 ID。移除对象或切换阵营时撤销旧来源。

```csharp
var id = world.AllocateId();
var sight = world.Sight(faction);
sight.SetSource(id, cell, range);
sight.SetSource(id, nextCell, upgradedRange);
sight.RemoveSource(id);
```

Scout、Build、Demolish 已经管理自己的来源，无需额外注册。视野为六边形距离范围，当前无地形遮挡。重叠区按来源计数，归零保留已探索状态。Vision.Changed 用于刷新迷雾，MapWorld.CellChanged 用于刷新建筑与归属。

## 新建筑

从 SiteKind、CanBuild 和 MapActors.RefreshSite 接入类型、放置规则与外观。调用 world.Build(cell,faction,kind,range) 和 world.Demolish(cell,faction)，成功后更新视野和视图。当前村庄中心固定开局出现，瞭望塔为免费演示。后续生产、成本和升级使用独立系统，建筑 ID 可作为关联键。

## 现有边界

目前只有一个可操作的白露，本地阵营界面未实现切换。多单位并行移动与占格冲突、库存、建造费用和保存均尚未接入。种子只能重建初始地图。

