# Unity_3D_Demo

Unity 2022.3.62f2c1 / URP 14.0.12 第三人称角色控制示例。

主场景：`Assets/Scenes/SampleScene.unity`

## 运行

打开场景后 Play。修改脚本后按 `Ctrl + R` 刷新（Auto Refresh 曾关闭）。

## 操作

| 输入 | 功能 |
|---|---|
| `W/A/S/D` 或方向键 | 相机相对移动 |
| `Left Shift` | 行走（2.5） |
| 不按 Shift | 跑步（5） |
| `Space` | 跳跃 |
| 按住鼠标右键拖动 | 旋转摄像机 |
| 鼠标滚轮 | 缩放距离 |

## 场景层级

```text
Player
├─ Rigidbody / CapsuleCollider / PlayerController
├─ Rogue_Hooded（FBX 模型 + Animator）
└─ GroundCheck（脚底射线起点）

Main Camera：CameraFollow
Plane / Obstacle：Layer 6
```

原胶囊 MeshRenderer 已禁用，仅保留碰撞。

## 脚本

### `Assets/Scripts/PlayerController.cs`

- 相机相对移动，加速度/减速度控制水平速度
- `Left Shift` 切换 walk/run
- 地面检测：从 `GroundCheck` 向下射线，`normal.y > 0.5f`
- 地面图层：Layer 6
- 跳跃：Y 速度清零后 `AddForce(Impulse)`
- Animator 参数：`Speed`、`IsGrounded`、`Jump`
- 模型子节点朝移动方向旋转

### `Assets/Scripts/CameraFollow.cs`

- 跟随 `target`，观察点高度 1.5
- 右键拖动旋转，滚轮缩放（2~15）
- `LateUpdate` 中平滑跟随

## 动画

Controller：`Assets/Arts/Animations/RogueController.controller`

Animator 挂在 `Rogue_Hooded` 上，`Apply Root Motion` 关闭，Generic Avatar。

Blend Tree（`Speed`）：

| 阈值 | 动画 |
|---:|---|
| 0 | Idle |
| 2.5 | Walk |
| 5 | Run |

跳跃参数：`Jump`（Trigger）、`IsGrounded`（Bool）。

动画来源：

```text
Assets/Arts/ThirdAssets/KayKit_Adventurers_2.0_FREE/Animations/fbx/Rig_Medium/
```

重新勾选 Clip 的 Loop Time 后，需把带 `(1)` 的新 Clip 重新拖入 Animator。

## 资源

```text
Assets/Arts/Animations/RogueController.controller
Assets/Arts/ThirdAssets/KayKit_Adventurers_2.0_FREE/
  Characters/fbx/        角色模型与贴图
  Animations/fbx/        动画
  Assets/fbx/            道具
  Assets/fbx(unity)/     Unity 版道具
  License.txt            CC0 许可
```

仅保留 FBX；GLB/GLTF/OBJ/MTL/Samples 已移除。

## 排查

- 脚本未生效：`Ctrl + R`
- 跳跃失败：检查 `GroundCheck`、`groundLayer`（Layer 6）和 Scene 视图检测射线
- 脚底悬空/陷地：调整 `Rogue_Hooded` 本地 Y（约 -1.015）
- 角色倒走：将 `Rogue_Hooded` 绕 Y 旋转 180°
- Plastic SCM 路径提示：可忽略，不影响运行
