using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("玩家感知与战斗距离设置")]
    [SerializeField] private string playerTag = "Player";                   // 玩家 Tag
    [SerializeField] private float detectRadius = 6.0f;                     // 发现玩家的警戒范围
    [SerializeField] private float preferredCombatDistance = 4.0f;          // 与玩家保持的最佳战斗距离

    [Header("远程攻击配置")]
    [SerializeField] private GameObject bulletPrefab;                      // 子弹预制体 (必须配置)
    [SerializeField] private float bulletSpeed = 8.0f;                      // 子弹飞行速度
    [SerializeField] private float attackDamage = 10f;                     // 子弹伤害
    [SerializeField] private float attackCooldown = 1.5f;                  // 发射频率 (间隔秒数)
    [SerializeField] private Transform firePoint;                          // 子弹发射位置 (留空则默认从敌人中心发射)

    [Header("调试与音效")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private AudioClip attckSFX;                           // 敌人在 Inspector 里拖入自己的攻击音效

    private Transform playerTransform;
    private EnemyMovement enemyMovement;
    private Rigidbody2D rb;
    private float nextAttackTime = 0f;

    private void Awake()
    {
        enemyMovement = GetComponent<EnemyMovement>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        // 查找场景中的玩家
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null || bulletPrefab == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        // 判断玩家是否进入警戒范围
        if (distanceToPlayer <= detectRadius)
        {
            // 1. 暂停随机巡逻，接管移动
            if (enemyMovement != null && enemyMovement.enabled) 
                enemyMovement.enabled = false;

            // 2. 保持设定的远程战斗距离
            MaintainCombatDistance(distanceToPlayer);

            // 3. 冷却结束且持有子弹预制体时发射子弹
            if (Time.time >= nextAttackTime)
            {
                ShootBullet(); // 此时调用无参方法，不再报错
                nextAttackTime = Time.time + attackCooldown;
            }
        }
        else
        {
            // 玩家离开警戒范围，恢复随机巡逻
            if (enemyMovement != null && !enemyMovement.enabled)
            {
                enemyMovement.enabled = true;
            }
        }
    }

    /// <summary>
    /// 保持与玩家的自定义战斗距离
    /// </summary>
    private void MaintainCombatDistance(float currentDistance)
    {
        Vector2 directionToPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

        // 太远则靠近
        if (currentDistance > preferredCombatDistance + 0.5f)
        {
            Vector2 targetPos = Vector2.MoveTowards(rb.position, playerTransform.position, 2.5f * Time.deltaTime);
            rb.MovePosition(targetPos);
        }
        // 太近则后退
        else if (currentDistance < preferredCombatDistance - 0.5f)
        {
            Vector2 targetPos = Vector2.MoveTowards(rb.position, (Vector2)transform.position - directionToPlayer, 2.0f * Time.deltaTime);
            rb.MovePosition(targetPos);
        }
    }

    /// <summary>
    /// 纯远程子弹发射 (已修复参数匹配问题)
    /// </summary>
    private void ShootBullet()
    {
        Vector2 shootDirection = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

        // 确定生成点与朝向（未配置 firePoint 时默认使用敌人本身）
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Quaternion spawnRotation = firePoint != null ? firePoint.rotation : transform.rotation;

        GameObject bulletGO = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);

        // 挂载/获取子弹控制组件并初始化参数
        EnemyBullet bullet = bulletGO.GetComponent<EnemyBullet>();
        if (bullet == null) bullet = bulletGO.AddComponent<EnemyBullet>();

        bullet.Setup(shootDirection, bulletSpeed, attackDamage);

        Debug.Log($"[敌人射击] 向玩家发射子弹 | 速度: {bulletSpeed} | 伤害: {attackDamage}");

        // 1. 播放开火特效
        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayVFX("FireEffect", spawnPos, spawnRotation);
        }

        // 2. 播放开火音效
        if (SoundEffectManager.Instance != null && attckSFX != null)
        {
            SoundEffectManager.Instance.PlaySFXAtPoint(attckSFX, spawnPos);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        // 红色圈：警戒/发现范围
        Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, detectRadius);

        // 蓝色圈：希望保持的战斗距离
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, preferredCombatDistance);
    }
}