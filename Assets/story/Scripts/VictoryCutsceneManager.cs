using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum CutsceneNodeType
{
    Dialogue,   // 对话框
    WaitTime    // 纯等待时间
}

// 画面淡化模式枚举
public enum FadeMode
{
    None,            // 不触发渐变
    ToBlack,         // 屏幕变黑 (Fade Out)
    ToWhite,         // 屏幕变白 (Fade Out)
    FromCurrentColor // 恢复正常/淡出 (Fade In，从当前的黑/白变回完全透明)
}

[System.Serializable]
public class CutsceneNode
{
    public CutsceneNodeType nodeType;

    [Header("--- 对话内容设置 (仅 Dialogue 类型生效) ---")]
    public string speakerName = "NPC/Boss"; 
    [TextArea(2, 5)]
    public string dialogueText = "对话内容..."; 

    [Header("--- 字体颜色自定义 ---")]
    [Tooltip("说话人名字的颜色")]
    public Color speakerColor = Color.white;
    [Tooltip("台词文本的颜色")]
    public Color textColor = Color.white;

    [Header("--- 屏幕渐变控制 ---")]
    [Tooltip("选择屏幕渐变模式：None（无）、ToBlack（变黑）、ToWhite（变白）、FromCurrentColor（恢复正常透明）")]
    public FadeMode fadeMode = FadeMode.None;
    [Tooltip("屏幕渐变持续时间（秒）")]
    public float fadeDuration = 1.5f;

    [Header("--- 生成 NPC / 人物控制 ---")]
    [Tooltip("勾选后：在此节点开始/完成后，生成指定的 NPC 或人物 Prefab")]
    public bool spawnEntityAfterDialogue = false;
    [Tooltip("要生成的 NPC 或人物的 Prefab 预制体")]
    public GameObject entityPrefabToSpawn;
    [Tooltip("生成的位置（拖入场景中的一个空物体作为 Transform 锚点）")]
    public Transform spawnPoint;

    [Header("--- 玩家强制移动控制 ---")]
    [Tooltip("勾选后：玩家将自动平滑移动到指定的目标位置")]
    public bool movePlayerToPoint = false;
    [Tooltip("玩家要移动到的目标点 (场景中的 Transform)")]
    public Transform playerTargetPoint;
    [Tooltip("玩家移动的速度")]
    public float playerMoveSpeed = 3.0f;

    [Header("--- 等待时间 (仅 WaitTime 类型生效) ---")]
    public float waitDuration = 1.0f;
}

public class VictoryCutsceneManager : MonoBehaviour
{
    public static VictoryCutsceneManager Instance { get; private set; }

    [Header("剧情流程节点列表")]
    [SerializeField] private List<CutsceneNode> cutsceneNodes = new List<CutsceneNode>();

    [Header("剧情 UI 元素")]
    [SerializeField] private GameObject dialoguePanel;      
    [SerializeField] private TextMeshProUGUI speakerText;   
    [SerializeField] private TextMeshProUGUI contentText;   
    [SerializeField] private GameObject nextTipText;       

    [Header("屏幕淡化遮罩设置")]
    [SerializeField] private Image fadeImage; // 拖入场景 UI Canvas 里的全屏遮罩 Image

    private int currentIndex = 0;
    private bool isWaitingForInput = false;
    private bool isCutscenePlaying = false;
    private bool isBusy = false; // 是否处于过渡中（淡化/移动中，防止按键跳过）

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        
        // 游戏刚开始时，确保遮罩是完全透明的
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
        }
    }

    private void Update()
    {
        // 处于自动淡化或玩家移动过程中时，禁止玩家按键跳过
        if (isBusy) return;

        if (isCutscenePlaying && isWaitingForInput)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
            {
                isWaitingForInput = false;
                OnInputAdvance();
            }
        }
    }

    public void StartVictoryCutscene()
    {
        Debug.Log("🔍 进入胜利剧情，锁死玩家自主移动与攻击...");

        if (cutsceneNodes == null || cutsceneNodes.Count == 0)
        {
            Debug.LogWarning("⚠️ 胜利剧情节点为空，跳过剧情");
            EndCutscene();
            return;
        }

        isCutscenePlaying = true;
        currentIndex = 0;

        SetPlayerControlActive(false);
        ExecuteNextNode();
    }

    private void ExecuteNextNode()
    {
        if (currentIndex >= cutsceneNodes.Count)
        {
            EndCutscene();
            return;
        }

        CutsceneNode node = cutsceneNodes[currentIndex];
        currentIndex++;

        switch (node.nodeType)
        {
            case CutsceneNodeType.Dialogue:
                ShowDialogue(node);
                break;

            case CutsceneNodeType.WaitTime:
                StartCoroutine(WaitDurationRoutine(node.waitDuration));
                break;
        }
    }

    private void ShowDialogue(CutsceneNode node)
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        // 设置文本内容
        if (speakerText != null) 
        {
            speakerText.text = node.speakerName;
            speakerText.color = node.speakerColor; // 🎨 自定义名字颜色
        }

        if (contentText != null) 
        {
            contentText.text = node.dialogueText;
            contentText.color = node.textColor;   // 🎨 自定义台词颜色
        }

        if (nextTipText != null) nextTipText.SetActive(true);

        isWaitingForInput = true;
    }

    /// <summary>
    /// 当玩家按键推进对话时调用
    /// </summary>
    private void OnInputAdvance()
    {
        // 检查刚完成的节点（索引为 currentIndex - 1）
        int previousIndex = currentIndex - 1;
        if (previousIndex >= 0 && previousIndex < cutsceneNodes.Count)
        {
            CutsceneNode lastNode = cutsceneNodes[previousIndex];

            // 开启协程依次处理事件（生成 NPC -> 移动玩家 -> 屏幕渐变）
            StartCoroutine(ProcessPostDialogueEvents(lastNode));
            return;
        }

        ExecuteNextNode();
    }

    /// <summary>
    /// 对话完毕后触发的特殊事件链协程
    /// </summary>
    private IEnumerator ProcessPostDialogueEvents(CutsceneNode node)
    {
        isBusy = true;

        // 1. 处理生成 NPC 逻辑
        if (node.spawnEntityAfterDialogue)
        {
            SpawnEntity(node);
        }

        // 2. 处理玩家移动逻辑
        if (node.movePlayerToPoint && node.playerTargetPoint != null)
        {
            yield return StartCoroutine(MovePlayerRoutine(node.playerTargetPoint, node.playerMoveSpeed));
        }

        // 3. 处理屏幕渐变逻辑 (变黑/变白/恢复透明)
        if (node.fadeMode != FadeMode.None && fadeImage != null)
        {
            yield return StartCoroutine(FadeRoutine(node.fadeMode, node.fadeDuration));
        }

        isBusy = false;

        // 所有事件处理完成后，推进到下一个节点
        ExecuteNextNode();
    }

    /// <summary>
    /// 平滑移动玩家到指定位置
    /// </summary>
    private IEnumerator MovePlayerRoutine(Transform targetTransform, float speed)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("⚠️ 未找到 Tag 为 Player 的游戏物体，无法执行玩家移动！");
            yield break;
        }

        Vector3 targetPos = targetTransform.position;
        // 保持玩家原来的 Z 轴深度（防止 2D 游戏 Z 轴错乱掉出相机）
        targetPos.z = player.transform.position.z;

        while (Vector3.Distance(player.transform.position, targetPos) > 0.05f)
        {
            player.transform.position = Vector3.MoveTowards(
                player.transform.position, 
                targetPos, 
                speed * Time.deltaTime
            );
            yield return null;
        }

        player.transform.position = targetPos; // 确保精确到达
        Debug.Log($"🏃【剧情移动】玩家已自动移动到目标点: {targetTransform.name}");
    }

    /// <summary>
    /// 生成指定的 NPC / 人物
    /// </summary>
    private void SpawnEntity(CutsceneNode node)
    {
        if (node.entityPrefabToSpawn == null)
        {
            Debug.LogWarning($"⚠️ 第 {currentIndex} 步勾选了生成 NPC，但未指定 Entity Prefab To Spawn！");
            return;
        }

        Vector3 spawnPosition = Vector3.zero;
        Quaternion spawnRotation = Quaternion.identity;

        if (node.spawnPoint != null)
        {
            spawnPosition = node.spawnPoint.position;
            spawnRotation = node.spawnPoint.rotation;
        }

        GameObject spawnedObj = Instantiate(node.entityPrefabToSpawn, spawnPosition, spawnRotation);
        Debug.Log($"✨【剧情生成】成功生成 NPC: {spawnedObj.name} 于位置 {spawnPosition}");
    }

    /// <summary>
    /// 通用屏幕渐变协程（包含变黑、变白、恢复正常透明）
    /// </summary>
    private IEnumerator FadeRoutine(FadeMode mode, float duration)
    {
        float timer = 0f;
        Color startColor = fadeImage.color;
        Color targetColor = startColor;

        if (mode == FadeMode.ToBlack)
        {
            startColor = new Color(0, 0, 0, 0);
            targetColor = new Color(0, 0, 0, 1);
        }
        else if (mode == FadeMode.ToWhite)
        {
            startColor = new Color(1, 1, 1, 0);
            targetColor = new Color(1, 1, 1, 1);
        }
        else if (mode == FadeMode.FromCurrentColor)
        {
            // 从当前的颜色 Alpha=1 逐渐变回到 Alpha=0（恢复正常视界）
            targetColor.a = 0f;
        }

        fadeImage.color = startColor;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            fadeImage.color = Color.Lerp(startColor, targetColor, timer / duration);
            yield return null;
        }

        fadeImage.color = targetColor;
    }

    private IEnumerator WaitDurationRoutine(float duration)
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        yield return new WaitForSeconds(duration);
        ExecuteNextNode();
    }

    private void EndCutscene()
    {
        isCutscenePlaying = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        SetPlayerControlActive(true);
        Time.timeScale = 1f;

        Debug.Log("🏁 胜利剧情播放完毕，玩家恢复正常！");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowVictoryUI();
        }
    }

    private void SetPlayerControlActive(bool active)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Rigidbody2D rb2d = player.GetComponent<Rigidbody2D>();
        if (rb2d != null)
        {
            rb2d.linearVelocity = Vector2.zero;
        }

        MonoBehaviour[] scripts = player.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            if (script != null && script != this)
            {
                script.enabled = active;
            }
        }
    }
}