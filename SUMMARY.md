# Lox 图形学说明

> 本文档聚焦与计算机图形学直接相关的三部分：场景基础设定、谜题组分的程序化模型、Shader 与渲染管线。
>
> 游戏设定与机制见 [`README.md`](README.md)；具体实现方案见 [`IMPLEMENTATION.md`](IMPLEMENTATION.md)。

---

## 1. 场景基础设定

### 1.1 场景的组织方式

启动场景是主菜单 `Assets/Scenes/Main.unity`，当前关卡场景是 `Assets/Scenes/Level01.unity`，二者均在 `ProjectSettings/EditorBuildSettings.asset` 中启用（`Main` 在前）；后续关卡使用并列的独立 `LevelXX.unity` 场景。场景里序列化好相机、平行光、输入管理与 `LevelController`；盒子骨架与 24 段边界墙位于预制体 `Assets/Prefabs/LevelBoxCube.prefab`，由 `LevelController` 在运行时实例化；谜题器件、光束、锁和外壳内层是运行时生成，铝合金包边固化在预制体中。

实际层级（局部变换已换算到世界）：

```text
BoxRoot                localRot = -90° X, localScale = 5
├─ Shell               Cube, localScale = 1.1  → 世界尺寸 5.5
│   ├─ InnerShell      运行时生成，0.95 × Shell，模拟亚克力壁厚
│   └─ AluminumEdging  预制体内固化的程序化铝合金包边
├─ Liner               Cube, localScale = 0.9  → 世界尺寸 4.5
└─ Faces
   ├─ front   local (0, 0, +0.45) → 世界 (0, +2.25, 0)，法线 +Y
   ├─ back    local (0, 0, -0.45) → 世界 (0, -2.25, 0)，法线 -Y
   ├─ left    local (-0.45, 0, 0) → 世界 (-2.25, 0, 0)，法线 -X
   ├─ right   local (+0.45, 0, 0) → 世界 (+2.25, 0, 0)，法线 +X
   ├─ top     local (0, +0.45, 0) → 世界 (0, 0, -2.25)，法线 -Z
   └─ bottom  local (0, -0.45, 0) → 世界 (0, 0, +2.25)，法线 +Z
```

每个 `face` 下有两个子节点：

- `Puzzle`：运行时由 `LevelController` 调用 `DeviceConfigLoader.BuildLevel` 生成器件；
- `BoundaryWalls`：4 段边界墙，六面共 24 段。

这里有一个容易看错、但值得说明的点：

> `BoxRoot` 自身绕 X 轴转了 `-90°`。因此序列化名字里的 `top` 面（总锁面）法线是 **-Z**，正好朝向相机；几何意义上的“上方”反而是 `front` 面（M/C 关卡）。实际启动构建时，初始画面看到的就是六色环灯 + 中心白灯的总锁面。

### 1.2 相机

`Main Camera` 的序列化参数：

| 参数 | 值 |
| --- | --- |
| 位置 | `(0, 0, -10)` |
| 旋转 | 单位四元数，朝 +Z |
| 投影 | 透视 |
| FOV | `60°` |
| 近/远裁剪 | `0.3 / 1000` |
| 清屏 | Solid Color，黑色 |
| HDR | 开启 |
| MSAA | 允许 |
| Culling Mask | 全部 |

工程上的关键点：

- 没有相机控制脚本。相机是固定的“检视相机”，玩家旋转的是 `BoxRoot`。
- `BoxRotator` 用鼠标拖动时，以相机的 `right / up` 轴旋转盒子；松手后吸附到相对相机的 24 个立方体朝向（每轴 90° 的整数倍）。
- 因此所有操作方向都以“当前屏幕”为参考系，而不是固定世界轴。
- 初始正对总锁面，适合把总锁当作“封面/终点”展示。

### 1.3 总光源与环境

场景里只有一个 `Directional Light`：

| 参数 | 值 |
| --- | --- |
| 类型 | Directional（`m_Type: 1`） |
| 颜色 | 白色 |
| 强度 | `1` |
| 旋转 | 四元数 `(0.4082, -0.2346, 0.1094, 0.8754)`，约 Euler `(50°, -30°, 0°)` |
| 阴影 | 关闭（`m_Type: 0`） |
| Cookie / Flare | 无 |

注意：平行光的位置没有意义。它的 Transform 位置虽然是 `(0,0,0)`，但真正决定光照方向的是旋转；不要写成“光源位于原点”。

环境设置：

- `RenderSettings.m_Fog: 0`，关闭雾效；
- 环境光为 Flat 模式，颜色约 `0.25` 灰，强度 `1`；
- 默认 Skybox 材质还在，但相机 Clear Flags 是 Solid Color 黑色，所以画面背景是纯黑；
- 没有烘焙 Lightmap、没有 Light Probe Group、没有后处理 Volume、没有 Bloom。

因此实际成像大致是：

```text
最终颜色 ≈ 平面环境光
         + 一盏平行光的 Lambert / Blinn-Phong
         + 默认反射 Cubemap 的环境反射
         + 各 Shader 自己叠加的边缘光、Fresnel、加色光晕
```

阴影关闭意味着 `MeshRenderer.shadowCastingMode` 虽然按 JSON 的 `castShadows` 设置了，但在这盏灯下不会真正产生阴影贴图。

### 1.4 尺度约定

- `BoxRoot` 缩放为 `5`；
- 六个面根节点在 `±0.45`，世界坐标就是 `±2.25`；
- 器件默认 `z = 0.05`，世界坐标离面 `0.25`；
- 器件尺寸大致 `0.02 ~ 0.215`，世界尺寸约 `0.1 ~ 1.075`；
- 外壳 `1.1`、内胆 `0.9`，所以外壳与内胆之间在世界空间相差 `0.5`，这就是视觉上的壁厚。

**重要**：光学仿真使用的是“面内局部坐标”，不是世界坐标。焦距、半径、孔径等参数都在同一套局部单位里；`BoxRoot` 的 5 倍缩放只影响画面，不影响光学计算。

---

## 2. 谜题组分的模型创建

### 2.1 装配管线

入口在 `Assets/Scripts/DeviceConfigLoader.cs`：

```text
level_01.json
  → JsonUtility 解析为 DeviceConfigFile / DeviceConfigEntry
  → DeviceConfigLoader.BuildLevel()
      ├─ BuildGoal()
      ├─ BuildStatelessDevices()   镜、墙、透镜、滤光片、棱镜
      ├─ BuildReceivers()
      ├─ BuildEmitters()
      └─ BuildBeams()
  → MeshFor(type) + MaterialFor(type)
  → CreateMeshObject(): GameObject + MeshFilter + MeshRenderer
  → AddDeviceCollider() + DeviceSelectable + Inspectable
  → 若 unlockRequires 非空，再 AddComponent<LaserLock>()
```

`MeshFor` 是一张按 `type` 分发的表：

| JSON type | 网格来源 |
| --- | --- |
| `emitter` | `EmitterMesh.Create()` |
| `receiver` | `ReceiverMesh` 的三种变体 |
| `cylindrical_lens` | `LevelAssets.lensMesh`（预制 `OliveLens`） |
| `filter` | `FilterMesh.Create()` |
| `mirror` | 内置 `Cube.fbx` |
| `wall` | 内置 `Cube.fbx` |
| `prism` | `PrismMesh.Create()` |
| `concave_mirror` | `ConcaveMirrorMesh.Create()` |

`CreateMeshObject` 统一负责：

- 设置 `localPosition / localRotation / localScale`；
- 添加 `MeshFilter`、`MeshRenderer`；
- 按 `castShadows` 设置投影/接收阴影；
- 先 `SetActive(false)`，等整关构建完再统一激活，避免半成品状态被其他组件看到。

### 2.2 各类网格的具体做法

#### 发射器 `EmitterMesh`

不是简单圆柱，而是由几段参数化几何拼成：

- 底座：内外两个圆环 + 上下端面，形成中空圆台；
- 颈部：沿 Z 轴的圆柱；
- 枪管：沿 X 轴的圆柱；
- 发光部分：绕 X 轴的一个圆环（torus）+ 枪口小圆柱。

主要常量：

```text
底座外半径 0.042，内半径 0.016，半深 0.016
颈部半径 0.014
枪管半径 0.027，x ∈ [-0.020, 0.024]
圆环中心 x = 0.026，主半径 0.021，管半径 0.006
枪口半径 0.009，x ∈ [0.020, 0.033]
径向分段 40，圆环 40 × 16
```

网格有两个 submesh：

- submesh 0：金属外壳；
- submesh 1：发光圆环 + 枪口。

最后根据发射方向绕 Z 轴旋转，再整体除以 `scale`。工程上有个细节：

> `EmitterMesh` 先把顶点除以 `scale`，Transform 再乘回 `scale`，两者抵消。因此发射器的最终可见尺寸主要由网格常量决定，JSON 的 `size` 对发射器基本不改变视觉大小。

两个 submesh 在 `DeviceConfigLoader` 中被替换为：

```csharp
sharedMaterials = new[] { FrostedAluminumEdge, Beam_<color> };
```

所以发射器的“颜色”来自发光部分的材质，而不是整个外壳。

#### 接收器 `ReceiverMesh`

接收器有三种形态，取决于它贴在墙的哪一侧：

| 情况 | 网格 | 角度 |
| --- | --- | --- |
| 贴在一面墙 | `CreateHalfCylinder` | 180° |
| 贴在墙角 | `CreateQuarterCylinder` | 90° |
| 自由摆放 | `CreateFullCylinder` | 360° |

网格本身是单位尺寸：

```text
外半径 0.5，半深 0.5，内圈半径 0.30，外圈发光半径 0.40
```

构造方式：

- 沿圆周采样 `segments+1` 个点；
- 每个点生成前/后两层顶点，形成圆柱侧面；
- 前面圆心与内外圈之间生成环形端面；
- 内圈到外圈之间生成第二 submesh，作为接收器发光环；
- 半圆/四分之一圆只生成可见扇区，背面不生成几何。

放置时，`ReceiverPivot` 计算贴墙点/墙角点，网格的圆心就是该 pivot，因此接收器的“半圆”正好贴在墙面上。`localScale` 设置为：

```text
(diameter, diameter, depth)
```

例如直径 `0.066`，深度 `0.066`。

光学判定使用的是 `LaserReceiver.HitCenter` 和 `HitRadius`，其中 `faceRadius` 来自 JSON 的 `size.x / 2`；只有在没有显式半径时才退回到网格包围盒。视觉网格和光学判定是两套数据，但共享同一组尺寸参数。

#### 滤光片 `FilterMesh`

滤光片是一个“圆角薄板”，不是简单 Cube。做法是标准的圆角盒投影：

1. 先构造单位立方体六个面的采样网格；
2. 在每条棱附近插入密集的圆角采样带；
3. 对每个采样点：
   - `nearest = clamp(p, -inner, inner)`；
   - `delta = p - nearest`；
   - `scaled = delta / radii`；
   - 投影到圆角盒表面；
   - 法线取 `normalize(scaled / radii)`；
4. 最后逐三角形检查绕序，保证法线朝外。

参数：

```text
DefaultCornerRadius = 0.0015（世界单位）
FilletSegments = 6
FlatSegments = 2
```

网格仍保持在单位立方体内，实际尺寸由 Transform 的 `localScale` 决定，例如 `0.02 × 0.215 × 0.08`。这样原有的光学薄板判定和包围盒都不受影响。

#### 平面镜与凹面镜

- 平面镜：直接使用内置 `Cube`，缩放成 `0.02 × 0.1075 × 0.1` 的薄板。
- 凹面镜：`ConcaveMirrorMesh` 生成一段圆弧棱柱。

凹面镜算法：

```text
半孔径 halfAperture = min(aperture/2, radius*0.98)
半角 beta = asin(halfAperture / radius)
圆心 (-radius, 0, 0)
角度从 -beta 到 +beta 采样
前表面半径 = radius
后表面半径 = radius + thickness
沿 Z 轴挤出 ±depth/2
```

每段生成四个面：前弧面、后弧面、外缘、内缘；两端再补端盖。最后 `RecalculateNormals()`，所以凹面是平滑着色。

#### 墙

墙使用内置 `Cube` + `SatinGlassWall` 材质，并附加 `LaserWall`。作为 `device` 时通常设置 `nonSelectable = true`，保留 `BoxCollider` 和光学阻挡，但不生成 `DeviceSelectable` / `Inspectable`。

#### 三棱镜 `PrismMesh`

三棱镜是等边三角形截面的直棱柱：

```text
截面：a = (-w/2, -h/3)
      b = (+w/2, -h/3)
      c = (0, +2h/3)
沿 Z 轴挤出 ±d/2
```

一共 6 个顶点、8 个三角形：前后两个三角端面 + 三个矩形侧面（每个拆成两个三角形）。枢轴放在三角形重心附近，保证旋转时视觉和光学截面一致。

默认尺寸来自 JSON：

```text
0.16 × 0.138564 × 0.1
```

其中 `0.138564` 即底边 `0.16` 的等边三角形高度 `0.16 × √3 / 2`。

#### 透镜 `OliveLens`

透镜不是代码生成的，而是预制网格 `Assets/Meshes/OliveLens.asset`：

```text
96 个顶点，564 个索引（188 个三角形）
包围盒：x ±0.025，y ±0.1075，z ±0.04
```

它是一个“橄榄形”柱面透镜的视觉网格。放置时只缩放 Y：

```csharp
scale = (1, aperture / 0.215, 1)
```

这样视觉孔径与 JSON 的 `aperture` 保持一致。

但要注意：光学上的焦距 `focalLength` 是独立参数，不是从网格形状推导出来的。`LaserLens.TryRefract` 使用的是薄透镜近似，网格只负责视觉。

#### 锁、指示灯、总锁

- 锁体/锁盖：`CylinderMesh.Unit`，96 段圆柱；
- 小型锁顶部指示灯：`SphericalCapMesh.Unit`，球冠，24 段 × 6 环，冠高为球半径的一半；
- 总锁：环形底座 + 锁盖 + 灯环，环网格 96 段；
- `⊙` 按钮贴花：`TopLockMechanism.CreateSymbolQuad()`，4 顶点、2 三角形、UV 0..1；
- 脉冲光圈：同一个 quad，靠 Shader 的 `_InnerRadius / _OuterRadius` 画圆环。

#### 外壳和包边

- `Shell`：内置 Cube，缩放 `1.1`；
- `Liner`：内置 Cube，缩放 `0.9`；
- `InnerShell`：运行时复制 Shell 的网格与材质，缩放 `0.95`，制造“壁厚”；
- `AluminumEdging`：`ShellAluminumEdgingMesh` 程序化生成的一圈包边，参数为半边长 `0.5`、带宽 `0.0909`、板厚 `0.012`、圆角 `0.018`。

### 2.3 网格工程约定

1. **法线**：基本都调用 `RecalculateNormals()`；内置 Cube 除外。
2. **UV**：大多数网格不需要 UV。只有 `EndSymbol` 的 quad、`PulseRing` 的 quad、`LineRenderer` 光束需要 UV；发射器设置了空 UV。
3. **枢轴**：
   - 三棱镜在截面重心；
   - 接收器在贴墙点；
   - 凹面镜在圆弧中心偏移处；
   - 透镜在包围盒中心。
4. **视觉与光学分离**：
   - 镜面、透镜、棱镜的光学参数来自 JSON，不依赖网格顶点；
   - 接收器的光学半径优先用 `size.x / 2`；
   - 网格包围盒只在没有显式参数时作为兜底。
5. **碰撞体**：发射器/接收器用 CapsuleCollider，透镜/滤光片/镜子/棱镜用 BoxCollider；碰撞体只服务鼠标拾取，不参与光学求交。

---

## 3. Shader 细节与应用方式

### 3.1 Shader 的应用链路

所有材质集中在 `Assets/Resources/LevelAssets.asset`：

```csharp
public Material[] materials;
public Mesh lensMesh;

public Material FindMaterial(string materialName)
```

`DeviceConfigLoader` 通过 `FindMaterial("名字")` 取材质，再按器件类型分配：

| 对象 | 材质 |
| --- | --- |
| 外壳 `Shell` | `BoxShell` → `Lox/AcrylicGlass` |
| 内胆 `Liner` | `SatinGlassLiner` → `Lox/SatinFrostedGlass` |
| 边界墙 | `SatinGlassWall` → `Lox/SatinFrostedGlass` |
| 发射器外壳 | `FrostedAluminumEdge` → `Lox/FrostedAluminum` |
| 发射器发光部 | `Beam_<color>` 或 `Device_<color>` |
| 接收器外壳 | `FrostedAluminumEdge` |
| 接收器发光环 | 运行时复制 `Beam_W`，改 `_Color` |
| 透镜 | `Lens` → `Lox/AcrylicGlass` |
| 滤光片 | `Filter_<color>` → `Lox/AcrylicGlass` |
| 平面镜 / 凹面镜 | `Mirror` → 内置 `Standard` |
| 三棱镜 | 运行时复制 `Lens`，改名 `Prism_Acrylic`，调整颜色/透明度 |
| 锁体 | `LockBase` → `Lox/SatinFrostedGlass` |
| 指示灯 | `Lamp` → 内置无光照 Shader + `LampGlow` 加色光晕 |
| 光束 | `Beam_<color>` 内置无光照 + `BeamGlow` 加色光晕 |
| 选中轮廓 | `SelectionGlow` |
| 通关按钮底座 | `ButtonBase_Aluminum` → `Lox/FrostedAluminum` |
| 通关按钮 | `Button_Green` → `Lox/SatinFrostedGlass` |
| `⊙` 贴花 | `EndSymbol` |
| 脉冲光圈 | `PulseRing` |

运行时还会创建一些材质实例：

- 接收器发光环：`ReceiverGlow_<color>`；
- 三棱镜：`Prism_Acrylic`；
- 每段光束：复制 `Beam_<color>`，再 `SetColor("_Color", 段颜色)`；
- 锁体和锁盖：复制 `LockBase`；
- 指示灯颜色：用 `MaterialPropertyBlock` 改 `_Color`，避免为每盏灯实例化材质；
- 脉冲光圈：用 `MaterialPropertyBlock` 改 `_InnerRadius / _OuterRadius / _Color`。

双 submesh 的对象通过：

```csharp
renderer.sharedMaterials = new[] { 外壳材质, 发光材质 };
```

### 3.2 九个 Shader 一览

| Shader | 类型/混合 | 主要用途 | 关键技术 |
| --- | --- | --- | --- |
| `Lox/AcrylicGlass` | 透明，Alpha + Additive 两 Pass | 外壳、滤光片、透镜、三棱镜 | Fresnel、边缘距离遮罩、Cubemap 反射、双 Pass |
| `Lox/SatinFrostedGlass` | 不透明 | 内胆、边界墙、锁体、绿色按钮 | Wrap Diffuse、值噪声、Blinn-Phong、Fresnel Sheen |
| `Lox/FrostedAluminum` | 不透明，Cull Off | 发射器外壳、包边、按钮底座 | 金属/漫反射拆分、Env LOD、Fresnel |
| `Lox/Lens` | 透明，Alpha | 备用透镜材质 | 纯色无光照 |
| `Lox/BeamGlow` | 加色 | 光束外发光 | UV.y 横向衰减 |
| `Lox/LampGlow` | 加色 | 指示灯外发光 | Fresnel 边缘光 |
| `Lox/SelectionGlow` | 透明 + 模板 | 选中轮廓 | Stencil 遮罩 + 屏幕空间扩张 |
| `Lox/EndSymbol` | 透明，Alpha | `⊙` 贴花 | 纹理采样、ZTest LEqual |
| `Lox/PulseRing` | 透明，Alpha | 通关脉冲环 | UV 径向 smoothstep |

### 3.3 重点 Shader 拆解

#### `Lox/AcrylicGlass`：亚克力外壳

这是项目里最“图形学”的 Shader，包含两个 Pass。

**Pass 1：AcrylicSurface**

渲染状态：

```text
Queue = Transparent
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
Cull Off
```

核心计算：

```hlsl
float fresnel = pow(1.0 - saturate(dot(n, v)), _FresnelPower);

// 到最近棱边的距离：单位立方体局部坐标下，
// d = 0.5 - abs(localPos)，三个分量中最小的必为 0，
// 中间值就是“到当前面最近棱边”的距离。
float edgeDistance = EdgeDistance(localPos);

float core = 1 - smoothstep(0, _EdgeCoreWidth, edgeDistance);
float halo = 1 - smoothstep(0, _EdgeHaloWidth, edgeDistance);
float band = 1 - smoothstep(0, _ThicknessWidth, edgeDistance);
```

颜色：

```hlsl
color  = _Color * (ambient + 0.04);
color += env * _ReflectionStrength * (0.04 + fresnel * 0.7);
color += _Color * (core * 0.18 + halo * 0.06 + band * _ThicknessGlow);
```

Alpha：

```hlsl
alpha  = _BaseAlpha;
alpha += fresnel * _FresnelAlpha;
alpha += core * _EdgeAlpha + halo * _EdgeAlpha * 0.45;
alpha += band * _ThicknessAlpha;
```

效果是：正面几乎全透明，只在轮廓边缘、棱边和菲涅尔角度出现亮边；环境反射让玻璃有“厚度感”。

**Pass 2：AcrylicHighlight**

```text
Blend One One
Cull Back
ZWrite Off
```

这是加色高光 Pass：

```hlsl
spec = pow(saturate(dot(n, h)), _Glossiness);
color = _LightColor0.rgb * spec * _SpecularStrength;
color += _Color.rgb * (core * _EdgeGlow + halo * _EdgeGlow * 0.3 + ...);
```

为什么需要两个 Pass：

- 主体 Pass 的 Alpha 很低，单独看几乎不可见；
- 高光 Pass 用加色叠加，让反射和边缘光在透明表面上仍然醒目；
- 两种混合模式分开，比在一个 Pass 里同时做透明和加色更容易控制。

**工程约束**：`EdgeDistance` 假设网格是单位立方体（局部坐标 `[-0.5, 0.5]`）。外壳、内胆、内层壳都用内置 Cube 且等比缩放，所以成立；如果以后换成非单位网格，边缘亮边会算错。

#### `Lox/SatinFrostedGlass`：缎面磨砂玻璃

不透明 Pass，核心是“磨砂感”：

```hlsl
// 平滑值噪声
float grain = FrostNoise(grainPos * _GrainScale) - 0.5;

// Wrap Diffuse：让背光面不至于全黑
float diffuse = saturate((NdotL + _Wrap) / (1 + _Wrap));
diffuse = saturate(diffuse + grain * _Grain);
```

`grainPos` 在顶点阶段由 `v.vertex.xyz * objectScale` 得到，其中 `objectScale` 取 `unity_ObjectToWorld` 三个基向量的长度。这样噪声固定在物体表面，盒子旋转时颗粒不会相对表面“流动”；乘世界缩放则保证非均匀缩放的对象（例如边界墙）仍有接近世界尺度的颗粒密度。

光照组合：

```hlsl
float3 ambient = ShadeSH9(float4(n, 1));
float3 color = base * (ambient + _LightColor0.rgb * diffuse * 0.9);

// 宽而弱的高光
float gloss = lerp(6, 80, _Smoothness * _Smoothness);
float spec = pow(NdotH, gloss) * _SpecularStrength;

// 菲涅尔薄雾
float fresnel = pow(1 - saturate(NdotV), 5) * _Sheen;
color += _LightColor0.rgb * (spec + fresnel) * (0.5 + 0.5 * base);
```

`FrostHash` + 三线性插值实现 3D 值噪声，不依赖贴图。

噪声采样空间从早期版本的世界坐标改成了“对象局部坐标 × 世界缩放”，因此磨砂颗粒固定在材料表面，旋转盒子时不再相对表面滑动。

#### `Lox/FrostedAluminum`：磨砂铝合金

不透明，`Cull Off`（因为包边由多段盒子拼接，双面渲染更稳）。

光照拆分：

```hlsl
diffuse = (1 - _Metallic) * 0.8;
color  = base * (ambient * (1 - _Metallic) + light * NdotL * diffuse);
color += light * spec * base * lerp(0.35, 1.0, _Metallic);
color += env * _ReflectionStrength * (base * _Metallic + 0.03) * (0.25 + fresnel);
```

高光指数和反射 LOD 都由 `_Smoothness` 控制：

```hlsl
gloss = lerp(10, 120, _Smoothness * _Smoothness);
envLOD = lerp(6, 1, _Smoothness);
```

这是典型的“简化 PBR”：用 Blinn-Phong 代替 GGX，用 Cubemap LOD 代替粗糙度卷积。

#### `Lox/BeamGlow`：光束外发光

非常短，但很实用：

```hlsl
Blend SrcAlpha One
ZWrite Off
Cull Off

float edge = saturate(1 - abs(uv.y * 2 - 1));
float alpha = edge * edge * _Color.a;
```

`LineRenderer` 会把线宽方向映射到 UV.y，所以这个 Shader 能让光束中心亮、两侧渐隐。它不需要纹理，也不需要法线。

#### `Lox/LampGlow`：指示灯外发光

```hlsl
float facing = saturate(dot(n, v));
float alpha = pow(1 - facing, 2.5) * _Color.a;
```

典型的 Fresnel 边缘光：正对相机的地方透明，边缘更亮，形成“球冠外的一圈光晕”。

#### `Lox/SelectionGlow`：选中轮廓

两个 Pass：

1. **SilhouetteMask**：`ColorMask 0`，只写 Stencil，把物体覆盖的像素标记为 `2`；
2. **SilhouetteOutline**：`Stencil Comp NotEqual`，只在物体外部绘制。

顶点阶段做屏幕空间扩张：

```hlsl
float4 clip = UnityObjectToClipPos(v.vertex);
float4 pivot = UnityObjectToClipPos(float4(0,0,0,1));

float2 dir = clip.xy/clip.w - pivot.xy/pivot.w;
dir = normalize(dir);

float pixelScale = _ScreenParams.y / 1080.0;
clip.xy += dir * (_OutlineWidth * pixelScale * 2.0 / _ScreenParams.xy) * clip.w;
```

这样轮廓宽度在不同分辨率下保持约 `3px`，而不是随物体远近变化。方向是“从物体原点到顶点的屏幕方向”，不是真正的法线扩张，但对紧凑器件足够。

#### `Lox/EndSymbol`：`⊙` 贴花

```hlsl
Cull Off
Lighting Off
ZWrite Off
ZTest LEqual
Blend SrcAlpha OneMinusSrcAlpha

color = tex2D(_MainTex, uv) * _Color;
```

`ZTest LEqual` 保证贴花不会穿透按钮表面；`ZWrite Off` 避免影响后续透明物体。

#### `Lox/PulseRing`：脉冲光圈

```hlsl
float2 p = uv * 2 - 1;
float r = length(p);

float inner = smoothstep(_InnerRadius - feather, _InnerRadius + feather, r);
float outer = 1 - smoothstep(_OuterRadius - feather, _OuterRadius + feather, r);
float alpha = inner * outer * _Color.a;
```

用一张 quad 画圆环，`TopLockPulseRings` 每帧通过 `MaterialPropertyBlock` 改内外半径和透明度，形成从按钮边缘向外扩散并渐隐的效果。

### 3.4 渲染状态与顺序

| 类别 | Queue | ZWrite | Blend |
| --- | --- | --- | --- |
| 内胆、墙体、锁体、器件、镜子 | Geometry | On | Opaque |
| 亚克力、透镜、滤光片 | Transparent (3000) | Off | Alpha |
| 光束、灯光晕 | Transparent | Off | Additive |
| `⊙` 贴花、脉冲环 | Transparent | Off | Alpha + ZTest LEqual |
| 选中轮廓 | Transparent+10 | Off | Alpha + Stencil |

工程上的注意点：

- 所有透明物体都关闭深度写入，依靠 Queue 和渲染顺序；
- 加色光晕不写深度，彼此叠加会变亮；
- `EndSymbol` 和 `PulseRing` 用 `ZTest LEqual`，所以会被按钮正确遮挡；
- 没有后处理 Bloom，光晕完全由几何 + 加色 Shader 模拟；
- 没有阴影贴图，所以画面主要靠环境光、方向光高光和反射 Cubemap 撑起立体感；
- 所有 Shader 都是 Built-in Render Pipeline 的 `ForwardBase`，没有 URP/HDRP，也没有 Shader Graph。

### 3.5 图形学要点清单

1. **程序化网格**：参数化圆柱/圆环、扫掠、挤出、圆角盒投影、球冠。
2. **坐标系统**：面内二维 `(x,y)` + 面法线 `z`，再通过 `BoxRoot` 变换到世界。
3. **光照模型**：Lambert、Blinn-Phong、Wrap Diffuse、Fresnel、SH 环境光、Cubemap 反射。
4. **透明渲染**：Alpha Blend 与 Additive Blend 的分工，`ZWrite Off` 的代价。
5. **模板缓冲**：用 Stencil 做“只画轮廓外部”的选中描边。
6. **屏幕空间扩张**：在裁剪空间沿屏幕方向偏移顶点，实现分辨率无关的描边。
7. **程序化噪声**：3D 值噪声做磨砂颗粒，不依赖纹理。
8. **贴花与深度测试**：`ZTest LEqual` 让 `⊙` 正确贴在按钮表面。
9. **无后处理光晕**：用加色几何和 Fresnel 边缘光模拟 Bloom。
