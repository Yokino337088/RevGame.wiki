using Revolution;  // 动作序列、运行器、句柄和缓动都来自 Revolution。
using UnityEngine;  // 相机、灯光、坐标和基础模型都由 Unity 提供。

// 把脚本挂到原点的空物体，测试舞台在 Awake 里用代码创建。
public sealed class CodeBossEntranceDemo : MonoBehaviour
{
    private static readonly Vector3 BossStart = new Vector3(-3.4f, 1f, 0f);     // 从画面左侧出发，脚贴地。
    private static readonly Vector3 BossMark = new Vector3(0f, 1f, 0f);        // 到达舞台中央，保持相同高度。
    private static readonly Vector3 WideView = new Vector3(0f, 2.55f, -9f);     // 全景机位。
    private static readonly Vector3 CloseView = new Vector3(0f, 2.2f, -9f);     // 特写机位，构图向下微调。
    private static readonly Vector3 PulseStart = new Vector3(.18f, .035f, .18f); // 压扁圆柱，形成脚下光盘。
    private static readonly Vector3 PulseEnd = new Vector3(3.2f, .035f, 3.2f);  // 只在 X、Z 方向铺开。

    // 定义构建一次。每次播放时，从 ctx.Source 取得本次要控制的组件。
    private static readonly RevSequenceDefinition Entrance = RevSequence
        // 用同一宿主重播时，拒绝覆盖当前还在运行的序列。
        .Create("Boss 走进舞台", RevSequenceConcurrency.RejectPerSource)
        // 先重置角色、光盘和相机，再允许会跨帧的动作开始。
        .Do("准备镜头和起点", ctx => ctx.SourceAs<CodeBossEntranceDemo>().ResetRun())
        // 把位移和镜头组成并行步骤，同一运行器负责两条轨的时间。
        .Parallel("Boss 走近，同时推镜", group => group
            // MoveTo 启动时读取 Boss 当前世界坐标，0.9 秒走到脚下标记。
            .MoveTo("走到标记", BossMark, .9f, RevEase.OutQuad,
                // 指向本次播放的 Boss 显示节点，位置插值写在它自己的 Transform 上。
                target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._boss)
            // 镜头也用 0.9 秒。两个子步骤都跑完，才到下一行点亮地面。
            .Tween("运镜至特写", .9f,
                // 使用缓动后的 t 混合远近镜头，镜头两端的速度平缓。
                (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(t), RevEase.InOutQuad))
        // 角色与相机都到标记后，才开颜色醒目的地面反馈。
        .Do("到达时点亮地面", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(true))
        // 扩大光盘局部缩放，开始扩得快，临近边缘减速。
        .ScaleTo("光盘向外铺开", PulseEnd, .45f, RevEase.OutQuad,
            // 缩放只写光盘，舞台地板保持静止。
            target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse)
        // 光盘铺开的等候结束后，马上关掉这一层。
        .Do("光盘熄灭", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(false))
        // 另开一段 .65 秒的补间，逐步恢复全景构图。
        .Tween("把全景交还给玩家", .65f,
            // t 从 0 到 1，特写权重从 1 到 0，回程复用同一个相机函数。
            (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(1f - t), RevEase.InOutQuad)
        // 两种结束路径都关灯、归还镜头。取消另有一步，负责把未走完的 Boss 藏起来。
        .Finally(cleanup => cleanup.Do("归还机位与灯效", ctx => ctx.SourceAs<CodeBossEntranceDemo>().RestoreStage()))
        // 完成时胶囊留场，取消时藏好尚未完成位移的胶囊。
        .OnCancelled(run => run.Context.SourceAs<CodeBossEntranceDemo>().HideBoss())
        // 封存本次步骤表。真正播放发生在组件的 PlayEntrance。
        .Build();

    private readonly RevSequenceRunner _runner = new RevSequenceRunner();  // 该组件独占一个运行器。
    private RevSequenceHandle _active;   // 用当前句柄挡住重复点击。
    private Camera _camera;             // 示例自己创建并拥有的相机。
    private Transform _boss;            // 黄色胶囊的视觉节点。
    private Transform _pulse;           // 青色脚下光盘的视觉节点。

    // 为示例创建一套可独立运行的舞台。三个形体都用 Unity 内置网格。
    private void Awake()
    {
        _camera = new GameObject("Demo Camera", typeof(Camera)).GetComponent<Camera>(); // 创建并取到镜头组件。
        _camera.transform.SetParent(transform, false); // 挂到宿主下面，销毁宿主时一并回收。
        _camera.transform.rotation = Quaternion.Euler(8f, 0f, 0f); // 略微俯看，能看清脚下光盘。
        _camera.orthographic = true; // 景别交给 orthographicSize 控制。
        _camera.clearFlags = CameraClearFlags.SolidColor; // 空舞台用纯色填背景。
        _camera.backgroundColor = new Color(.07f, .09f, .14f); // 暗背景方便看亮色主角。
        SetCameraBlend(0f); // 初始画面能同时容纳出发点和终点。

        Light key = new GameObject("Demo Light", typeof(Light)).GetComponent<Light>(); // 用一盏光看清轮廓。
        key.transform.SetParent(transform, false); // 与示例相机使用同一生命周期。
        key.type = LightType.Directional; // 平行光只由旋转决定照射方向。
        key.transform.rotation = Quaternion.Euler(42f, -30f, 0f); // 从斜上方打亮胶囊和地板。

        // 地板顶面在 Y=0，靠近地面的薄圆柱放在 Y=.05 以免和地板重叠。
        MakeShape(PrimitiveType.Cube, "Stage", new Vector3(0f, -.1f, 0f),
            new Vector3(9f, .2f, 4f), new Color(.28f, .31f, .39f)); // 让地板横向够宽，留出清楚的入口。
        // 创建角色代理并保存它的 Transform，后续由 MoveTo 推进。
        _boss = MakeShape(PrimitiveType.Capsule, "Boss", BossStart, Vector3.one, new Color(1f, .64f, .22f));
        // 舞台中央准备一个独立光盘，随后只更改显隐与缩放。
        _pulse = MakeShape(PrimitiveType.Cylinder, "Ground Pulse", new Vector3(0f, .05f, 0f),
            PulseStart, new Color(.22f, .92f, 1f)); // 初始光盘很小，从胶囊脚下铺开。
        HideBoss(); // 等 ResetRun 把它摆回起点才亮相。
        _pulse.gameObject.SetActive(false); // 等 MoveTo 完成才显示光盘。
    }

    // 进入 Play 后自动播一遍。也可以用组件菜单手动重播。
    private void Start() => PlayEntrance();

    // 用真实帧间隔推进。项目有慢动作时，这条演出仍按自己的秒数走。
    private void Update() => _runner.Tick(Time.unscaledDeltaTime);

    // 把入口挂到 Inspector 的组件菜单，方便重复比较。
    [ContextMenu("播放 Boss 入场")]
    public void PlayEntrance()
    {
        // 在编辑态、组件禁用或序列已经在播时，忽略菜单触发。
        if (!Application.isPlaying || !isActiveAndEnabled || _active.IsValid)
        {
            return; // 保住当前正在播的演出，下次空闲时可以重播。
        }
        // this 随运行上下文交给步骤，返回句柄用于挡住再次触发。
        _active = _runner.Play(Entrance, this);
    }

    // 用同一个入口测试手动停止和组件禁用两种路径。
    [ContextMenu("取消 Boss 入场")]
    public void CancelEntrance()
    {
        // 单个 Stop 只记下取消请求。专用运行器的 StopAll 会在安全点执行收尾。
        _runner.StopAll();
    }

    // 禁用后没有 Update，因此在这里主动收尾。
    private void OnDisable() => CancelEntrance();

    // Awake 创建的对象都是子节点，由 Unity 随宿主一起销毁。
    private void OnDestroy() => _runner.Dispose();

    // 重播每次都从同一起点，镜头和光盘尺寸也回到初值。
    private void ResetRun()
    {
        RestoreStage(); // 先还全景并关光盘。
        _pulse.localScale = PulseStart; // 重播时从小光盘开始。
        _boss.position = BossStart; // 先摆好，再显示，避免闪出上一轮终点。
        // 站位重置完成后再显示角色，让下一帧从正确的位置起播。
        _boss.gameObject.SetActive(true);
    }

    // blend 为 0 时是全景，为 1 时是特写。景别和位置分别插值。
    private void SetCameraBlend(float blend)
    {
        _camera.transform.position = Vector3.Lerp(WideView, CloseView, blend); // 第一条插值改机位。
        _camera.orthographicSize = Mathf.Lerp(3.2f, 1.8f, blend); // 第二条插值改能看见的世界高度。
    }

    // 清理允许重复调用，卸载场景时也能应对子节点先被销毁。
    private void RestoreStage()
    {
        // 卸载场景时相机可能先被清掉，只归还仍存活的对象。
        if (_camera != null)
        {
            // 接管权重为零，位置和正交大小一起回到全景。
            SetCameraBlend(0f);
        }
        // 临时光盘也独立检查，便于收尾重复到达。
        if (_pulse != null)
        {
            _pulse.gameObject.SetActive(false); // 收掉尚未播完的地面反馈。
        }
    }

    // 成功时 Boss 留在舞台中央。只有取消路径会再次隐藏它。
    // 角色归属仍是这个示例，取消时只改它的可见状态。
    private void HideBoss()
    {
        if (_boss != null)
        {
            // 取消后隐藏在半途的角色，下一次从起点重新显示。
            _boss.gameObject.SetActive(false);
        }
    }

    // 创建视觉节点，通过渲染器属性块上色，沿用内置网格和共享材质。
    private Transform MakeShape(PrimitiveType shape, string label, Vector3 position, Vector3 scale, Color color)
    {
        GameObject visual = GameObject.CreatePrimitive(shape); // Unity 内置网格配默认渲染器。
        visual.name = label; // 在 Hierarchy 里能认出是地板、Boss 还是光盘。
        visual.transform.SetParent(transform, false); // 宿主统一管理创建出的节点。
        visual.transform.position = position; // 舞台标记采用世界坐标。
        visual.transform.localScale = scale; // 只调整这个形体的比例。
        visual.GetComponent<Collider>().enabled = false; // 形体负责展示，物理无需参与。

        // Built-in Standard 用 _Color，URP Lit 用 _BaseColor。只在建舞台时提交。
        MaterialPropertyBlock tint = new MaterialPropertyBlock(); // 每个新节点设置一次自己的颜色。
        tint.SetColor("_Color", color); // 给使用 _Color 的材质读取。
        tint.SetColor("_BaseColor", color); // 给使用 _BaseColor 的材质读取。
        visual.GetComponent<Renderer>().SetPropertyBlock(tint); // 交给渲染器，不复制材质。
        return visual.transform; // 后续序列只需要这个节点的位置、缩放和显隐。
    }
}
