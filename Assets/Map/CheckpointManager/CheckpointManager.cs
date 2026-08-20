using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [Header("默认出生点 (若未触碰任何检查点)")]
    [SerializeField] private Transform defaultSpawnPoint;

    // 记录玩家最后触碰的检查点位置
    private Vector3 lastCheckpointPosition;
    private bool hasReachedCheckpoint = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 如果配置了默认出生点，初始化为默认位置
        if (defaultSpawnPoint != null)
        {
            lastCheckpointPosition = defaultSpawnPoint.position;
        }
        else
        {
            // 若未配置，默认使用起点玩家的位置
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                lastCheckpointPosition = player.transform.position;
            }
        }
    }

    /// <summary>
    /// 设置新的检查点坐标 (由 Checkpoint 脚本触发)
    /// </summary>
    public void SetCheckpoint(Vector3 newPosition)
    {
        lastCheckpointPosition = newPosition;
        hasReachedCheckpoint = true;
        Debug.Log($"🚩【检查点更新】已激活新检查点，坐标: {newPosition}");
    }

    /// <summary>
    /// 获取最后记录的复活坐标
    /// </summary>
    public Vector3 GetRespawnPosition()
    {
        return lastCheckpointPosition;
    }

    /// <summary>
    /// 是否激活过检查点
    /// </summary>
    public bool HasReachedCheckpoint => hasReachedCheckpoint;
}