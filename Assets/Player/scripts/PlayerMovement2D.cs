using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))] // 强制要求 Animator 组件
public class PlayerMovement2D : MonoBehaviour
{
    [Header("移动设置")]
    [SerializeField] private float moveSpeed = 6.0f;       // 基础移动速度
    [SerializeField] private float runSpeed = 10.0f;        // 冲刺速度

    [Header("八方向颜色标记 (调试用)")]
    [SerializeField] private Color defaultColor = Color.gray;   // 静止时的颜色
    [SerializeField] private Color upColor = Color.red;         // 上
    [SerializeField] private Color downColor = Color.blue;      // 下
    [SerializeField] private Color leftColor = Color.yellow;    // 左
    [SerializeField] private Color rightColor = Color.green;    // 右
    [SerializeField] private Color upLeftColor = Color.magenta; // 左上
    [SerializeField] private Color upRightColor = Color.cyan;   // 右上
    [SerializeField] private Color downLeftColor = new Color(1f, 0.5f, 0f);  // 左下 (橙色)
    [SerializeField] private Color downRightColor = new Color(0.5f, 0f, 1f); // 右下 (紫色)

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private Vector2 rawInput;           // 原始输入
    private Vector2 snapDirection;      // 量化后的八方向向量
    private Vector2 lastFacingDirection = Vector2.down; // 保存最后的朝向，默认朝下
    private Color currentColor;         // 当前方向对应的颜色
    private bool isRunning;

    // Animator 参数哈希化优化
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        // 2D 无重力设置
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        currentColor = defaultColor;
    }

    private void Update()
    {
        // 1. 获取基础输入
        float inputX = Input.GetAxisRaw("Horizontal");
        float inputY = Input.GetAxisRaw("Vertical");
        rawInput = new Vector2(inputX, inputY);

        // 2. 将输入锁定为精确的 8 个方向
        snapDirection = SnapToEightDirections(rawInput);

        // 3. 更新动画控制逻辑 (八方位)
        UpdateAnimation(snapDirection);

        // 4. 根据当前八方向计算/更新对应的显示颜色
        UpdateDirectionColor(snapDirection);

        // 5. 按住 Shift 冲刺
        isRunning = Input.GetKey(KeyCode.LeftShift);
    }

    private void FixedUpdate()
    {
        // 6. 按照八方向向量执行物理平滑位移
        float currentSpeed = isRunning ? runSpeed : moveSpeed;
        rb.linearVelocity = snapDirection * currentSpeed;
    }

    /// <summary>
    /// 将 8 方向向量同步传递给 Animator
    /// </summary>
    private void UpdateAnimation(Vector2 dir)
    {
        if (animator == null) return;

        bool isMoving = dir.sqrMagnitude > 0.01f;
        animator.SetBool(IsMovingHash, isMoving);

        if (isMoving)
        {
            // 移动时记录当前 8 方向，并同步更新 Animator
            lastFacingDirection = dir;
            animator.SetFloat(MoveXHash, dir.x);
            animator.SetFloat(MoveYHash, dir.y);
        }
        else
        {
            // 停下时保留最后的朝向，让 Idle 状态保持正确的方向
            animator.SetFloat(MoveXHash, lastFacingDirection.x);
            animator.SetFloat(MoveYHash, lastFacingDirection.y);
        }
    }

    /// <summary>
    /// 将输入的二维向量锁死在 8 个离散角度上
    /// </summary>
    private Vector2 SnapToEightDirections(Vector2 input)
    {
        if (input.magnitude < 0.1f) return Vector2.zero;

        // 计算当前输入角度（以弧度表示，并取整到最接近的 45 度/ PI/4）
        float angle = Mathf.Atan2(input.y, input.x);
        float octant = Mathf.Round(angle / (Mathf.PI / 4f));
        float snappedAngle = octant * (Mathf.PI / 4f);

        // 转回标准的八方向单位向量
        return new Vector2(Mathf.Cos(snappedAngle), Mathf.Sin(snappedAngle)).normalized;
    }

    /// <summary>
    /// 根据当前所处的八方向分配自定义标记颜色
    /// </summary>
    private void UpdateDirectionColor(Vector2 dir)
    {
        if (dir == Vector2.zero)
        {
            currentColor = defaultColor;
            SetSpriteColor(defaultColor);
            return;
        }

        // 精确匹配 8 个方向 (浮点数判断使用 > 0.5f / < -0.5f 保证稳定性)
        if (dir.x > 0.5f && dir.y > 0.5f)         currentColor = upRightColor;   // 右上
        else if (dir.x < -0.5f && dir.y > 0.5f)  currentColor = upLeftColor;    // 左上
        else if (dir.x > 0.5f && dir.y < -0.5f)  currentColor = downRightColor; // 右下
        else if (dir.x < -0.5f && dir.y < -0.5f) currentColor = downLeftColor;  // 左下
        else if (dir.y > 0.5f)                   currentColor = upColor;        // 上
        else if (dir.y < -0.5f)                  currentColor = downColor;      // 下
        else if (dir.x < -0.5f)                  currentColor = leftColor;      // 左
        else if (dir.x > 0.5f)                   currentColor = rightColor;     // 右

        // 如果物体上有 SpriteRenderer，自动渲染颜色改变
        SetSpriteColor(currentColor);
    }

    private void SetSpriteColor(Color color)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
    }

    /// <summary>
    /// 在 Unity 编辑器的 Scene 窗口中画出测试射线和方向球
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        // 绘制方向指示线
        Gizmos.color = currentColor;
        Vector3 startPos = transform.position;
        Vector3 endPos = startPos + (Vector3)snapDirection * 1.5f;

        Gizmos.DrawLine(startPos, endPos);
        Gizmos.DrawWireSphere(endPos, 0.2f);
    }
}