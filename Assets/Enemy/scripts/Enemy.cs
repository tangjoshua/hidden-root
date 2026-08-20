using System.Collections;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("通用敌人属性")]
    [SerializeField] private string enemyName = "普通敌人";
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float currentHealth;
    [SerializeField] private AudioClip hurtSFX; // 敌人在 Inspector 里拖入自己的受击音效

    [Header("受击视觉反馈")]
    [SerializeField] private Color hitColor = Color.red; // 受击闪红颜色
    private Color originalColor;
    private SpriteRenderer spriteRenderer;

    [Header("--- 受击特效设置 ---")]
    [Tooltip("受击时生成的特效 Prefab（例如血花、火花粒子系统）")]
    [SerializeField] private GameObject hurtVFXPrefab;
    [Tooltip("特效销毁的延迟时间（秒）")]
    [SerializeField] private float vfxDestroyDelay = 1.0f;

    [Header("--- 受击击退效果 (可选) ---")]
    [Tooltip("是否启用击退效果")]
    [SerializeField] private bool enableKnockback = true;
    [Tooltip("击退力度")]
    [SerializeField] private float knockbackForce = 5f;
    [Tooltip("击退持续时间")]
    [SerializeField] private float knockbackDuration = 0.1f;

    private Rigidbody2D rb2d;

    private void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb2d = GetComponent<Rigidbody2D>();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    /// <summary>
    /// 统一接收伤害接口
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);

        Debug.Log($"【受击】{enemyName} 受到 {damage} 点伤害！剩余血量: {currentHealth}/{maxHealth}");

        // 1. 受击闪红
        if (spriteRenderer != null && gameObject.activeInHierarchy)
        {
            StopAllCoroutines();
            StartCoroutine(FlashHitEffect());
        }

        // 2. 生成受伤特效粒子
        SpawnHurtVFX();

        // 3. 触发受击击退
        if (enableKnockback && rb2d != null && gameObject.activeInHierarchy)
        {
            StartCoroutine(ApplyKnockbackRoutine());
        }

        // 4. 音效播放
        if (SoundEffectManager.Instance != null && hurtSFX != null)
        {
            SoundEffectManager.Instance.PlaySFXAtPoint(hurtSFX, transform.position);
        }

        // 5. 检测死亡
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 生成受击粒子特效
    /// </summary>
    private void SpawnHurtVFX()
    {
        if (hurtVFXPrefab == null) return;

        // 在敌人当前位置实例化受击特效
        GameObject vfxInstance = Instantiate(hurtVFXPrefab, transform.position, Quaternion.identity);

        // 自动销毁特效，防止内存泄漏
        Destroy(vfxInstance, vfxDestroyDelay);
    }

    /// <summary>
    /// 击退效果协程
    /// </summary>
    private IEnumerator ApplyKnockbackRoutine()
    {
        // 尝试寻找玩家位置，反向施加击退力；若未找到则默认向后推
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector2 knockbackDir = Vector2.left; // 默认方向

        if (player != null)
        {
            knockbackDir = (transform.position - player.transform.position).normalized;
        }

        // 施加击退冲量
        rb2d.linearVelocity = knockbackDir * knockbackForce;

        yield return new WaitForSeconds(knockbackDuration);

        // 恢复速度
        rb2d.linearVelocity = Vector2.zero;
    }

    private IEnumerator FlashHitEffect()
    {
        spriteRenderer.color = hitColor;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        Debug.Log($"💥【死亡】{gameObject.name} 被击败！准备触发胜利剧情...");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory();
        }
        else
        {
            Debug.LogError("❌ [错误] 场景中找不到 GameManager 实例！");
        }

        Destroy(gameObject);
    }
}