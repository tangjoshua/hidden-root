using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // 如果使用 TextMeshPro 显示倒计时文本，需引入此命名空间

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("结局 UI 面板")]
    [SerializeField] private GameObject victoryPanel; // 胜利 UI 面板
    [SerializeField] private GameObject defeatPanel;  // 失败 UI 面板

    [Header("倒计时复活设置")]
    [SerializeField] private float respawnDelay = 3f;  // 自定义复活倒计时秒数（默认 3 秒）
    [SerializeField] private TextMeshProUGUI defeatTimerText; // 失败界面上的倒计时文本 (可选，留空亦可)

    [Header("游戏状态")]
    public bool isGameOver = false;

    private Coroutine respawnCoroutine;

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
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);

        Time.timeScale = 1f;
        isGameOver = false;
    }

    /// <summary>
    /// 1. 击败 Boss 时调用此方法 (触发胜利剧情链)
    /// </summary>
/// <summary>
/// 1. 击败 Boss 时调用此方法 (触发胜利剧情链)
/// </summary>
    public void TriggerVictory()
    {
        if (isGameOver) return;

        Debug.Log("🎉 Boss 已死亡！准备开始播放胜利剧情...");

        // 剧情开始前，确保隐藏 Victory Panel
        if (victoryPanel != null) victoryPanel.SetActive(false);

        if (VictoryCutsceneManager.Instance != null)
        {
            VictoryCutsceneManager.Instance.StartVictoryCutscene();
        }
        else
        {
            ShowVictoryUI();
        }
    }

/// <summary>
/// 2. 剧情播放完毕后调用 (根据需求决定是否显示胜利面板)
/// </summary>
    public void ShowVictoryUI()
    {
        isGameOver = true;

        // 如果希望剧情播完后弹胜利面板，取消下面这行注释即可；如果不希望弹面板，保持 SetActive(false)
        if (victoryPanel != null) victoryPanel.SetActive(false);

        Time.timeScale = 1f; // 保证游戏不冻结，玩家可以继续自由行动
    }

        /// <summary>
        /// 2. 剧情播放完后调用此方法 (正式暂停游戏并弹窗)
        /// </summary>
    /// <summary>
    /// 2. 剧情播放完后调用此方法 (标记胜利状态)
    /// </summary>


    /// <summary>
    /// 触发失败结局（玩家死亡时调用，开启倒计时）
    /// </summary>
    public void ShowDefeatUI()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("💥💥💥【结局】玩家死亡，开启倒计时复活...");

        if (defeatPanel != null) defeatPanel.SetActive(true);

        // 启动倒计时协程 (注意：此时不能设 Time.timeScale = 0，否则 WaitForSeconds 会卡住)
        if (respawnCoroutine != null) StopCoroutine(respawnCoroutine);
        respawnCoroutine = StartCoroutine(RespawnSequence());
    }

    /// <summary>
    /// 倒计时复活协程
    /// </summary>
    private IEnumerator RespawnSequence()
    {
        float timer = respawnDelay;

        while (timer > 0)
        {
            // 更新 UI 上的倒计时文字（如果有绑定的话）
            if (defeatTimerText != null)
            {
                defeatTimerText.text = $"将在 {Mathf.CeilToInt(timer)} 秒后复活...";
            }

            Debug.Log($"⏳ 复活倒计时: {Mathf.CeilToInt(timer)} 秒");
            yield return new WaitForSeconds(1f);
            timer -= 1f;
        }

        // 倒计时结束，执行复活
        RespawnAtCheckpoint();
    }

    /// <summary>
    /// 从检查点复活玩家
    /// </summary>
    public void RespawnAtCheckpoint()
    {
        // 隐藏失败面板
        if (defeatPanel != null) defeatPanel.SetActive(false);

        // 重置游戏结束状态
        isGameOver = false;
        Time.timeScale = 1f;

        // 获取最后记录的检查点坐标并复活玩家
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerAttack player = playerObj.GetComponent<PlayerAttack>();
            Vector3 respawnPos = CheckpointManager.Instance != null 
                ? CheckpointManager.Instance.GetRespawnPosition() 
                : playerObj.transform.position;

            if (player != null)
            {
                player.Respawn(respawnPos);
            }
        }
    }

    /// <summary>
    /// 手动重新开始整关 (保留给按钮点击)
    /// </summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}