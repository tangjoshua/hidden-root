using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BGMZone : MonoBehaviour
{
    [Header("区域音乐设置")]
    [Tooltip("该区域播放的背景音乐")]
    [SerializeField] private AudioClip zoneBGM;

    [Tooltip("音乐切换的淡入淡出时间（秒）")]
    [SerializeField] private float fadeDuration = 1.5f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && zoneBGM != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.EnterZoneBGM(zoneBGM, fadeDuration);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && zoneBGM != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.ExitZoneBGM(zoneBGM, fadeDuration);
            }
        }
    }

    // 在 Scene 视口画出触发器区域（方便在编辑器里预览领地范围）
    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.3f);
            if (col is BoxCollider2D box)
            {
                Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
            }
        }
    }
}