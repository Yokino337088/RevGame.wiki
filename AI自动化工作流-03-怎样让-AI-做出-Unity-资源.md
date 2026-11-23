你点大厅里的「项目开源」，一本纸书弹出来，能翻页，还会显示作者填写的正文。看起来就是几张图和两个箭头，做出来才知道，图片、翻页按钮、文字配置和大厅入口得一起接通。**RevCLI 让 AI 通过 Unity 自己的编辑接口制作和检查这些资源，RevGame 的代码决定它们怎样在游戏里工作。** 🧰

(AI自动化工作流-04-怎样自动导表打包和构建)

## 🧩 先认清要做的三样东西

| 东西 | 新手可以这样理解 | 「项目开源」里的实物 |
| --- | --- | --- |
| Prefab（预制体） | 预先装好的一组 Unity 对象，像一个带零件和接线的成品模块 | `ProjectOpenSourcePanel.prefab` 装着纸张、页面和按钮。`HomePanel.prefab` 上有打开它的入口 |
| ScriptableObject（SO，可保存成文件的 Unity 配置对象） | 可以在 Inspector（编辑器属性面板）里填写、由界面引用的数据 | `ProjectOpenSourceConfig.asset` 保存「作者的话」和群邀请链接 |
| 美术及表现资产 | 图片、材质（物体怎样显示的设置）、动画等供模块使用的零件 | 书本复用收藏书的部分原画和材质，按钮引用对应的 Sprite（用于界面绘制的图片） |

还要认清三个名字。**`Assets/GameRes/...` 是 Unity 编辑器找源资产的位置，GUID 是藏在 `.meta` 文件里的身份编号，逻辑路径是游戏运行时找东西用的名字。** 例如书本 Prefab 位于 `Assets/GameRes/UI/Panel/ProjectOpenSource/ProjectOpenSourcePanel.prefab`。面板声明 `[RevUIPanel(RevResPath.UI_Panel + "ProjectOpenSource", ...)]`，传的是面板所在的逻辑目录，框架会拼接面板类名。移动资产用编辑器的 `asset.move` 等入口保住 GUID，还要同步检查逻辑目录和打包映射。编辑器引用认得出你的搬家，运行时也得拿到新地址。 [资产制作规则][assets] · [项目书面板声明][panel] · [面板路径约定][uiattrs]

## 🔎 第一步，先查库里有几份

先向在线 Editor 查现有资产与引用。`asset.find` 支持 Unity 搜索语法，例如 `t:Prefab HomePanel`，也可用 `folders` 缩小范围。`asset.inspect` 看资产属性，`asset.importer` 看导入设置，`prefab.inspect` 查中心按钮、父节点和原图。需要判断素材是否重复时，`asset.import-plan` 可在**当前实际导入平台**分析已导入的候选资产，返回字节摘要、导入器是否相容、GUID、包名和图集。外部候选也可先与已有源文件比内容，遇到改名或重新编码的情况，再按解码后的画面和实际用途核对。 [项目资源复用规则][assets] · [导入预检实现][import]

找到可以用的底板，**就沿用这份资产和原有 AB 归属**。文件名改成 `按钮_最终版_这次真最终.png`，可不会替项目省一字节。只有切片、采样或格式确实需要两种交付结果时，才准备独立变体。相同 Sprite 在用时应落在唯一一个 Sprite Atlas V2（把多张小图装成一张大图的 Unity 图集）里，源图与图集同包。Shader（控制像素怎么画的程序）直接采样的独立纹理、字体纹理和 RenderTexture（渲染结果用的纹理）走各自的资源规则。 [RevGame 资源与图集规则][assets] · [从美术目录到玩家设备](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8408-%E8%B5%84%E6%BA%90%E4%BB%8E%E7%BE%8E%E6%9C%AF%E7%9B%AE%E5%BD%95%E5%88%B0%E7%8E%A9%E5%AE%B6%E8%AE%BE%E5%A4%87)

## 🧪 第二步，在练习位置做一个可读回的 Prefab

下面用 **在线 Editor 的编辑态和独立练习目录**。变量 `$revPython`、`$revCli` 和 `$revProject` 沿用[编辑器篇](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-02-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%93%8D%E4%BD%9C-Unity-%E7%BC%96%E8%BE%91%E5%99%A8)。先用 `commands --live --action prefab.compose` 和 `commands --live --action prefab.inspect` 检查本机注册。Unity 退出 Prefab 编辑舞台后，在 `.codex/work/<任务>` 保存下面的 UTF-8 参数文件 `practice-prefab.json`，并把它的绝对路径存到 `$taskPayload`。

```json
{
  "path": "Assets/WorkflowPractice/PracticeCanvas.prefab",
  "nodes": [
    {
      "name": "PracticeCanvas",
      "ui": "Canvas",
      "children": [
        {
          "name": "NextButton",
          "ui": "Button",
          "rect": {
            "anchorMin": [0.5, 0.5],
            "anchorMax": [0.5, 0.5],
            "sizeDelta": [240, 64],
            "anchoredPosition": [0, -120]
          }
        }
      ]
    }
  ]
}
```

```powershell
if (!(Test-Path -LiteralPath (Join-Path $revProject 'Assets/WorkflowPractice'))) {
    & $revPython $revCli --project $revProject --mode live asset mkdir --path Assets/WorkflowPractice
}
& $revPython $revCli --project $revProject --mode live call prefab.compose --json $taskPayload

$taskInspect = Join-Path (Split-Path -Parent $taskPayload) 'practice-inspect.json'
'{"path":"Assets/WorkflowPractice/PracticeCanvas.prefab","objectPath":"NextButton","type":"UnityEngine.UI.Button","property":"m_Interactable"}' |
    Set-Content -LiteralPath $taskInspect -Encoding ASCII
& $revPython $revCli --project $revProject --mode live prefab inspect --json $taskInspect
```

逐条核对 `success=true`，失败时先查原因。装配回执有目标 `data.path` 和 `data.guid`。读取回执里的 `data.target.path` 应指向 `PracticeCanvas/NextButton`，`data.properties` 应有可交互属性 `m_Interactable`。继续核对布局时，可将查询参数里的 `type` 改成 `UnityEngine.RectTransform` 并去掉 `property`，读取锚点、尺寸与位置。`prefab.compose` 在临时场景按单根对象树装配，关闭临时场景后恢复活动场景和选择，目标路径已存在会明确失败。这个 Canvas 是为了让练习按钮可独立装配。**正式项目面板挂在已有的 UI Canvas 下面，沿用现有事件系统、分层与安全区。** 本例只写 `Assets/WorkflowPractice` 下的练习资产和临时参数文件。用完只清理本次新建的文件，确认目录为空再决定是否删目录。 [Prefab 与场景装配实现][compose] · [UGUI 控件与画布规则][author]

还有一条适合边看边做的路。编辑态用 `ui.create` 生成控件，把当前画布的 `id` 放进 `parent`，再用 `rect.set` 摆放、`component.get` 查组件字段、`component.set` 接 Sprite 或脚本引用。确认后用 `prefab.create` 保存场景对象。已有 Prefab 用 `prefab.inspect` 定位，再用 `prefab.modify` 更新指定节点和字段。只改一个箭头时，能把差异收在箭头上。画布里突然多出一整套大厅，就有点「李时珍的皮」了。 [现场编辑、创建与修改入口][workspace] · [批量组装示例][batch]

## 📝 第三步，创建 SO，再证明界面读得到

1. **先有配置类型。** 项目书已有 `RevGame.Data.ProjectOpenSourceConfig`，它继承 `ScriptableObject`。若本次新增类型，先保存到项目业务目录，完成[编译回执核对](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-02-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%93%8D%E4%BD%9C-Unity-%E7%BC%96%E8%BE%91%E5%99%A8)，再用当前已编译的完整类型名。
2. **只在需要新数据时建一个 .asset。** 用 `call asset.create --json <参数文件>`，参数形如 `{"path":"Assets/WorkflowPractice/PracticeBook.asset","type":"RevGame.Data.ProjectOpenSourceConfig"}`。正式书本已经有 `ProjectOpenSourceConfig.asset`，改作者正文直接沿用这份。用 `asset.inspect` 查 `authorMessage` 和字段可写状态，用 `asset.set` 传 `{"path":"Assets/WorkflowPractice/PracticeBook.asset","changes":{"authorMessage":"这是练习数据"}}`，再读回这条字段。
3. **让面板引用对应的数据。** 正式 `ProjectOpenSourcePanel` 上的 `configuration` 是序列化字段（Unity 会随资产保存的属性）。项目配方把 SO 赋给它。用 `prefab.inspect` 核对这个字段，再调用 `ui.binding-check`，传 `{"prefab":"Assets/GameRes/UI/Panel/ProjectOpenSource/ProjectOpenSourcePanel.prefab"}`。重点看 `data.errors`，这份数组列出 `[RevBind]`（根据节点路径自动找对应组件的标记）找不到或类型不匹配的字段。例如 `Navigation/btnNext` 这个名字改了，脚本中的按钮绑定也需要一起核对。
4. 🎮 **走玩家入口验证。** 进 Play，从大厅打开「项目开源」，看正文是否来自 SO、翻页按钮是否能点、返回后大厅能否继续操作。可继续发现 `project-book.state` 读取页码和转场状态。界面只靠截图通过容易漏掉透明遮挡、按钮没挂回调和授权隔离失效。 [项目 SO 定义][so] · [Unity 资产创建及保存入口][workspace] · [绑定检查实现][bindings] · [项目书运行态查询][bookauto]

本页编写时，在 RevGame 的 Unity 2022.3 编辑态只读查到真实的 `Navigation/btnNext`（类型为 `UnityEngine.UI.Button`）、正式 SO（类型为 `RevGame.Data.ProjectOpenSourceConfig`）以及 `ui.binding-check` 的 `errors: []`。这些回执对应现有资产结构和绑定。新练习件和正式游戏交互需要按上面的步骤取得各自的验证结果。 [项目书实际接线][bookbuild] · [大厅的项目书入口][home]

## 🎨 其他资源也按「查询、制作、读回」走

| 需要制作 | RevCLI 里可以发现什么 | 找它的验收点 |
| --- | --- | --- |
| 场景、对象、脚本组件 | `scene.capture`、`scene.compose`、`component.types`、`script.attach` | 对象在正确场景、正确父级，引用和保存状态对得上；启动场景走项目正常交接 |
| 图片、模型、音频 | `asset.import-file`、`asset.importer`、`asset.importer-set` | 复用优先；导入规格与用途吻合，美术表现由实际目标平台确认 |
| 材质与 Shader | `material.create`、`material.inspect`、`material.set` | 材质放 `Assets/GameRes/Material/<模块>`，Shader 放 `Assets/GameShader`；查实际材质、图像、变体和依赖 |
| 动画 | `clip.create`、`clip.curve`、`animator.create`、`animator.state`、`animator.transition` | 核对动画曲线挂到正确节点、默认状态与退出后停止，进 Play 看动起来的那一刻 |
| 项目图集和打标 | `atlas.inspect`、`game.resources.audit`、`game.resources.configure`、`game.resources.validate` | 先查真正使用者和包名；归属改动走项目配置入口，最终查图集覆盖、包依赖与真 AB 首次加载 |

重复制作一整本书时，复用项目配方 `game.project-book.configure`。它手里有已有图、材质、作者配置、Prefab 和大厅入口的装配步骤，使用 `GetOrCreateConfig` 保留已有配置，重装配也沿用已有 Prefab 的 GUID。**局部改动找维护这份资产的源头。** 如果它由配方生成，永久修正写回生成器，免得下次重建把你昨晚改的布局「一键还原」。保存后先跑 `python tools/RevPolicy/check.py`，再按变更核对图集、分包和真实画面。 [项目书动作注册][bookaction] · [实际制作配方][bookbuild] · [项目资源配置与验收动作][resourceauto]

📌 到这里，资产应当能在 Unity 里被读回，脚本也能对上正确的节点与配置。下一篇继续追这套 Prefab、Sprite 和数据文件怎样进包，以及玩家第一次启动时为什么还要再验一遍。 [怎样自动导表打包和构建](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-04-%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%AF%BC%E8%A1%A8%E6%89%93%E5%8C%85%E5%92%8C%E6%9E%84%E5%BB%BA)

[assets]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/unity-and-assets.md
[panel]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/ProjectOpenSource/ProjectOpenSourcePanel.cs
[uiattrs]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevUISystem/Core/RevUIAttributes.cs
[import]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAssetImportPlan.cs
[compose]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationWorld.cs
[author]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationAuthoring.cs
[workspace]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationWorkspace.cs
[batch]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/examples/ui-compose.batch.json
[so]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Data/ProjectOpenSource/ProjectOpenSourceConfig.cs
[bindings]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevUIBindingCheck.cs
[bookauto]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/ProjectOpenSource/ProjectOpenSourceAutomation.cs
[home]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Lobby/HomePanel.Memories.cs
[bookaction]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameProjectOpenSourceBuildAction.cs
[bookbuild]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Story/GameProjectOpenSourceBuild.cs
[resourceauto]: https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameResourceUsageAutomation.cs

[上一篇 · 02](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-02-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%93%8D%E4%BD%9C-Unity-%E7%BC%96%E8%BE%91%E5%99%A8) · [回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 04](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-04-%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%AF%BC%E8%A1%A8%E6%89%93%E5%8C%85%E5%92%8C%E6%9E%84%E5%BB%BA)
