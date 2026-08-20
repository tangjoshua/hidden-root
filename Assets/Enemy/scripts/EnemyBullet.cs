using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    private Vector2 moveDirection;
    private float speed;
    private float damage;
    private float lifeTime = 5.0f; // 5秒后自动销毁防止驻留

    public void Setup(Vector2 dir, float bulletSpeed, float bulletDamage)
    {
        moveDirection = dir.normalized;
        speed = bulletSpeed;
        damage = bulletDamage;

        // 旋转子弹贴图朝向飞行方向
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.Translate(Vector3.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // 尝试获取玩家身上的 PlayerAttack 组件并扣血
            if (other.TryGetComponent<PlayerAttack>(out PlayerAttack player))
            {
                player.TakeDamage(damage); // 传入子弹伤害
            }

            Destroy(gameObject); // 销毁子弹
        }
    }
}