using System.Collections.Generic;
using UnityEngine;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }

    [System.Serializable]
    public struct VFXData
    {
        public string name;
        public GameObject prefab;
        public int defaultPreloadCount; // 预加载数量
    }

    [Header("VFX Configs")]
    public List<VFXData> vfxList;

    // 存储 Prefab 的字典
    private Dictionary<string, GameObject> prefabDict = new Dictionary<string, GameObject>();
    // 存储对象池的字典
    private Dictionary<string, Queue<GameObject>> poolDict = new Dictionary<string, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitPools();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitPools()
    {
        foreach (var data in vfxList)
        {
            if (string.IsNullOrEmpty(data.name) || data.prefab == null) continue;

            prefabDict[data.name] = data.prefab;
            poolDict[data.name] = new Queue<GameObject>();

            // 预加载对象到对象池中
            for (int i = 0; i < data.defaultPreloadCount; i++)
            {
                GameObject obj = CreateNewVFXInstance(data.name, data.prefab);
                obj.SetActive(false);
                poolDict[data.name].Enqueue(obj);
            }
        }
    }

    private GameObject CreateNewVFXInstance(string key, GameObject prefab)
    {
        GameObject obj = Instantiate(prefab, transform);
        var autoReturn = obj.GetComponent<AutoReturnToPool>();
        if (autoReturn == null)
        {
            autoReturn = obj.AddComponent<AutoReturnToPool>();
        }
        autoReturn.Init(key);
        return obj;
    }

    /// <summary>
    /// 播放指定位置和旋转的特效
    /// </summary>
    public GameObject PlayVFX(string vfxName, Vector3 position, Quaternion rotation)
    {
        if (!prefabDict.ContainsKey(vfxName))
        {
            Debug.LogWarning($"[VFXManager] 未找到名为 '{vfxName}' 的特效预制体！");
            return null;
        }

        GameObject vfxObj = null;

        // 如果池里有闲置的特效，直接取出；否则新建一个
        if (poolDict[vfxName].Count > 0)
        {
            vfxObj = poolDict[vfxName].Dequeue();
        }
        else
        {
            vfxObj = CreateNewVFXInstance(vfxName, prefabDict[vfxName]);
        }

        vfxObj.transform.position = position;
        vfxObj.transform.rotation = rotation;
        vfxObj.SetActive(true);

        return vfxObj;
    }

    /// <summary>
    /// 播放特效（默认无旋转）
    /// </summary>
    public GameObject PlayVFX(string vfxName, Vector3 position)
    {
        return PlayVFX(vfxName, position, Quaternion.identity);
    }

    /// <summary>
    /// 回收特效归还对象池
    /// </summary>
    public void ReturnVFX(string key, GameObject vfxObj)
    {
        vfxObj.SetActive(false);
        if (poolDict.ContainsKey(key))
        {
            poolDict[key].Enqueue(vfxObj);
        }
        else
        {
            Destroy(vfxObj);
        }
    }
}