using System.Collections;
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    [Header("巡逻范围设置")]
    [SerializeField] private Vector2 patrolCenter;       // 巡逻中心点 (默认是 spawn 时的位置)
    [SerializeField] private float patrolRadius = 5.0f;  // 巡逻半径 (怪物活动的最大范围)
    [SerializeField] private bool useCurrentPosAsCenter = true; // 是否自动将初始位置设为中心点

    [Header("移动属性")]
    [SerializeField] private float moveSpeed = 2.0f;      // 移动速度
    [SerializeField] private float minWaitTime = 1.0f;   // 原地静止的最短时间 (秒)
    [SerializeField] private float maxWaitTime = 3.0f;   // 原地静止的最长时间 (秒)

    [Header("调试显示")]
    [SerializeField] private bool showPatrolArea = true; // 是否在 Scene 窗口画出巡逻范围

    private Vector2 targetPosition;
    private bool isMoving = false;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (useCurrentPosAsCenter)
        {
            patrolCenter = transform.position;
        }

        // 启动行为循环：发呆 -> 决定新目标点 -> 移动 -> 发呆...
        StartCoroutine(PatrolRoutine());
    }

    private void FixedUpdate()
    {
        // 如果处于移动状态，向目标点平滑移动
        if (isMoving)
        {
            Vector2 newPos = Vector2.MoveTowards(rb.position, targetPosition, moveSpeed * Time.fixedDeltaTime);
            rb.MovePosition(newPos);

            // 到达目标点附近后止步
            if (Vector2.Distance(rb.position, targetPosition) < 0.1f)
            {
                isMoving = false;
            }
        }
    }

    /// <summary>
    /// 巡逻行为主循环协程
    /// </summary>
    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            // 1. 原地止步 / 静止发呆
            isMoving = false;
            float waitDuration = Random.Range(minWaitTime, maxWaitTime);
            yield return new WaitForSeconds(waitDuration);

            // 2. 在指定范围内随机挑选一个目标位置
            targetPosition = GetRandomPointInPatrolArea();

            // 3. 开始移动
            isMoving = true;

            // 等待直到移动结束 (到达目标点)
            while (isMoving)
            {
                yield return null;
            }
        }
    }

    /// <summary>
    /// 在巡逻圆圈内随机采样一个坐标点
    /// </summary>
    private Vector2 GetRandomPointInPatrolArea()
    {
        Vector2 randomCirclePoint = Random.insideUnitCircle * patrolRadius;
        return patrolCenter + randomCirclePoint;
    }

    /// <summary>
    /// 在 Scene 窗口画出黄色巡逻圈，方便调参
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!showPatrolArea) return;

        Gizmos.color = new Color(1f, 0.92f, 0.01f, 0.5f); // 黄色半透明范围
        Vector3 center = useCurrentPosAsCenter && !Application.isPlaying ? transform.position : (Vector3)patrolCenter;
        Gizmos.DrawWireSphere(center, patrolRadius);
    }
}