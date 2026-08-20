using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 武器数据结构
/// </summary>
[System.Serializable]
public class Weapon
{
    public string weaponName = "新武器";
    public float weaponDamage = 10f;       // 额外伤害
    public float attackCooldown = 0.5f;    // 攻击冷却

    [Header("攻击范围参数")]
    public bool useBoxShape = false;       // true: 矩形, false: 圆形
    public float attackRadius = 1.2f;      // 圆形范围半径
    public Vector2 attackBoxSize = new Vector2(1.5f, 1.2f); // 矩形范围尺寸

    public Sprite weaponIcon;
}

[RequireComponent(typeof(Animator))]
public class PlayerAttack : MonoBehaviour
{
    [Header("玩家基础属性")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;
    [SerializeField] private float baseAttackDamage = 5.0f; // 基础伤害

    [Header("武器配置")]
    [SerializeField] private List<Weapon> weaponList = new List<Weapon>(); 
    [SerializeField] private int currentWeaponIndex = 0;                  
    [SerializeField] private SpriteRenderer weaponSpriteRenderer;         

    [Header("攻击判定设置")]
    [SerializeField] private LayerMask enemyLayer;                         // 敌人 Layer
    [SerializeField] private Vector2 attackOffset = new Vector2(1.0f, 0f); // 攻击框相对偏移

    [Header("调试与显示")]
    [SerializeField] private bool showAttackGizmo = true;                   
    [SerializeField] private Color gizmoColor = new Color(1f, 0f, 0f, 0.8f);

    [Header("音效与特效")]
    [SerializeField] private AudioClip attackSFX; 
    [SerializeField] private AudioClip hurtSFX;   

    private float nextAttackTime = 0f;
    private Vector2 lastFacingDir = Vector2.right; // 记录玩家朝向
    private bool isDead = false;                  

    private Animator animator;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HurtHash = Animator.StringToHash("Hurt");
    private static readonly int DeadHash = Animator.StringToHash("Dead");

    public Weapon CurrentWeapon => (weaponList.Count > 0 && currentWeaponIndex < weaponList.Count) ? weaponList[currentWeaponIndex] : null;
    public float TotalDamage => baseAttackDamage + (CurrentWeapon != null ? CurrentWeapon.weaponDamage : 0f);

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        isDead = false;

        if (weaponList.Count > 0)
        {
            SwitchWeapon(currentWeaponIndex);
        }
    }

    private void Update()
    {
        if (isDead) return;

        // 1. 同步玩家朝向（用于偏移计算）
        float inputX = Input.GetAxisRaw("Horizontal");
        float inputY = Input.GetAxisRaw("Vertical");
        Vector2 inputDir = new Vector2(inputX, inputY);

        if (inputDir.magnitude > 0.1f)
        {
            lastFacingDir = inputDir.normalized;
        }

        // 2. 监听攻击输入
        if (Input.GetMouseButtonDown(0))
        {
            TryAttack();
        }

        // 3. 监听武器切换
        HandleWeaponSwitchInput();
    }

    // ==========================================
    // ⚔️ 攻击逻辑
    // ==========================================

    private Vector2 GetAttackCenter()
    {
        float angle = Mathf.Atan2(lastFacingDir.y, lastFacingDir.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        return (Vector2)transform.position + (Vector2)(rotation * attackOffset);
    }

    private void TryAttack()
    {
        if (Time.time >= nextAttackTime)
        {
            PerformAttack();

            float cooldown = CurrentWeapon != null ? CurrentWeapon.attackCooldown : 0.5f;
            nextAttackTime = Time.time + cooldown;
        }
    }

    private void PerformAttack()
    {
        // 1. 触发攻击动画
        if (animator != null) animator.SetTrigger(AttackHash);

        // 2. 判定范围与敌人扣血
        Vector2 attackCenter = GetAttackCenter();
        Collider2D[] hitEnemies;

        if (CurrentWeapon != null && CurrentWeapon.useBoxShape)
        {
            float angle = Mathf.Atan2(lastFacingDir.y, lastFacingDir.x) * Mathf.Rad2Deg;
            hitEnemies = Physics2D.OverlapBoxAll(attackCenter, CurrentWeapon.attackBoxSize, angle, enemyLayer);
        }
        else
        {
            float radius = CurrentWeapon != null ? CurrentWeapon.attackRadius : 1.2f;
            hitEnemies = Physics2D.OverlapCircleAll(attackCenter, radius, enemyLayer);
        }

        foreach (Collider2D enemyCollider in hitEnemies)
        {
            if (enemyCollider.TryGetComponent<Enemy>(out Enemy enemy))
            {
                enemy.TakeDamage(TotalDamage);

                // 在击中位置生成受击特效
                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.PlayVFX("Hit_Spark", enemyCollider.transform.position);
                }
            }
        }

        // 3. 播放攻击音效
        if (SoundEffectManager.Instance != null && attackSFX != null)
        {
            SoundEffectManager.Instance.PlaySFXAtPoint(attackSFX, transform.position);
        }
    }

    // ==========================================
    // ❤️ 生命状态管理
    // ==========================================

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (animator != null) animator.SetTrigger(HurtHash);

        if (SoundEffectManager.Instance != null && hurtSFX != null)
        {
            SoundEffectManager.Instance.PlaySFXAtPoint(hurtSFX, transform.position);
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (animator != null) animator.SetBool(DeadHash, true);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowDefeatUI();
        }
    }

    public void Respawn(Vector3 respawnPosition)
    {
        isDead = false;
        currentHealth = maxHealth;

        if (animator != null) animator.SetBool(DeadHash, false);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;

        transform.position = respawnPosition;
    }

    // ==========================================
    // 🗡️ 武器切换与 Debug
    // ==========================================

    private void HandleWeaponSwitchInput()
    {
        if (weaponList.Count <= 1) return;

        int previousIndex = currentWeaponIndex;
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll > 0f) currentWeaponIndex = (currentWeaponIndex + 1) % weaponList.Count;
        else if (scroll < 0f) currentWeaponIndex = (currentWeaponIndex - 1 + weaponList.Count) % weaponList.Count;

        for (int i = 0; i < Mathf.Min(weaponList.Count, 9); i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                currentWeaponIndex = i;
                break;
            }
        }

        if (previousIndex != currentWeaponIndex) SwitchWeapon(currentWeaponIndex);
    }

    public void SwitchWeapon(int index)
    {
        if (index < 0 || index >= weaponList.Count) return;

        currentWeaponIndex = index;
        Weapon activeWeapon = weaponList[currentWeaponIndex];

        if (weaponSpriteRenderer != null && activeWeapon.weaponIcon != null)
        {
            weaponSpriteRenderer.sprite = activeWeapon.weaponIcon;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showAttackGizmo) return;

        Gizmos.color = gizmoColor;
        Vector3 attackCenter = GetAttackCenter();

        if (CurrentWeapon != null && CurrentWeapon.useBoxShape)
        {
            float angle = Mathf.Atan2(lastFacingDir.y, lastFacingDir.x) * Mathf.Rad2Deg;
            Matrix4x4 originalMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(attackCenter, Quaternion.Euler(0, 0, angle), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(CurrentWeapon.attackBoxSize.x, CurrentWeapon.attackBoxSize.y, 0.1f));
            Gizmos.matrix = originalMatrix;
        }
        else
        {
            float radius = CurrentWeapon != null ? CurrentWeapon.attackRadius : 1.2f;
            Gizmos.DrawWireSphere(attackCenter, radius);
        }
    }
}