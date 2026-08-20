using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AutoReturnToPool : MonoBehaviour
{
    private ParticleSystem ps;
    private string vfxKey;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
    }

    /// <summary>
    /// 初始化设置该特效对应的对象池 Key
    /// </summary>
    public void Init(string key)
    {
        vfxKey = key;
    }

    private void OnEnable()
    {
        // 每次激活时重新播放
        if (ps != null)
        {
            ps.Play();
        }
    }

    private void Update()
    {
        // 当粒子系统完全播放完毕且无存活粒子时，回收回对象池
        if (ps != null && !ps.IsAlive(true))
        {
            VFXManager.Instance.ReturnVFX(vfxKey, gameObject);
        }
    }
}