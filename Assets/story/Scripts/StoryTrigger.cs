using System.Collections.Generic;
using UnityEngine;
using TMPro; // Unity 6 默认 UI 文本库

[System.Serializable]
public class DialogueStep
{
    [Header("--- UI 对话框设置 ---")]
    [Tooltip("勾选：显示对话框；取消勾选：隐藏对话框（例如纯动画/镜头展示）")]
    public bool showDialoguePanel = true;

    [Header("说话人名字")]
    public string speakerName = "???";

    [Header("对话台词")]
    [TextArea(2, 4)]
    public string dialogueText = "这是一段台词...";

    [Header("--- 动画播放设置 ---")]
    [Tooltip("勾选：播放指定的动画；取消勾选：跳过动画，只处理文本")]
    public bool playAnimation = false;

    [Header("方式一：直接拖入 AnimationClip (.anim)")]
    [Tooltip("拖入要播放的 AnimationClip，同时设置播放该 Clip 的 GameObject（需带有 Animation 组件，脚本会自动补全）")]
    public AnimationClip targetClip;               // 🌟 单独开放的 AnimationClip 入口
    public GameObject clipTargetObject;            // 播放此 Clip 的游戏物体

    [Header("方式二：基于 Animator 状态机")]
    public Animator targetAnimator;   // 谁播放动画 (例如把场景里的 Boss 拖进来)
    public string animStateName;      // 动画状态名字 (Animator 里设置的状态名)

    [Header("--- 物品销毁控制 ---")]
    [Tooltip("勾选：在这句对话结束后（按键推进到下一步时），销毁指定的物品")]
    public bool destroyObjectAfterStep = false;
    [Tooltip("要销毁的物品 GameObject（例如场景里的道具、钥匙、NPC 等）")]
    public GameObject targetObjectToDestroy;
}

public class StoryTrigger : MonoBehaviour
{
    [Header("剧情对话列表 (在 Inspector 按顺序添加)")]
    [SerializeField] private List<DialogueStep> dialogueList = new List<DialogueStep>();

    [Header("按哪个键推进下一步")]
    [SerializeField] private KeyCode advanceKey = KeyCode.Space; // 默认空格键

    [Header("剧情期间冻结的对象绑定")]
    [SerializeField] private MonoBehaviour playerMovementScript; // 玩家移动脚本
    [SerializeField] private MonoBehaviour playerAttackScript;   // 玩家攻击脚本
    [SerializeField] private EnemyMovement bossMovementScript;   // Boss 移动巡逻脚本
    [SerializeField] private EnemyAttack bossAttackScript;       // Boss 远程攻击脚本

    [Header("UI 界面组件绑定 (Unity 6 对应 TMP_Text)")]
    [SerializeField] private GameObject dialoguePanel;   // 对话框整体面板
    [SerializeField] private TMP_Text speakerText;       // 说话人名字文本
    [SerializeField] private TMP_Text contentText;       // 台词内容文本

    private int currentIndex = 0;
    private bool isPlaying = false;
    private bool hasTriggered = false; // 是否已经触发过

    private void Start()
    {
        // 游戏刚开始时，确保对话框是隐藏的
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || !other.CompareTag("Player")) return;
        StartDialogue();
    }

    private void Update()
    {
        if (!isPlaying) return;

        if (Input.GetKeyDown(advanceKey) || Input.GetMouseButtonDown(0))
        {
            ShowNextStep();
        }
    }

    private void StartDialogue()
    {
        if (dialogueList.Count == 0) return;

        isPlaying = true;
        hasTriggered = true;
        currentIndex = 0;

        // 🔒 1. 剧情开始：冻结玩家与 Boss 行为
        FreezeGameEntities(true);

        // 2. 播放第一句/第一步
        DisplayStep(dialogueList[currentIndex]);
    }

    private void DisplayStep(DialogueStep step)
    {
        // 1. 根据开关，控制对话框显隐
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(step.showDialoguePanel);
        }

        // 2. 如果开启了对话框，更新文字 UI
        if (step.showDialoguePanel)
        {
            if (speakerText != null) speakerText.text = step.speakerName;
            if (contentText != null) contentText.text = step.dialogueText;
        }

        // 3. 根据【playAnimation 开关】决定要不要播放动画
        if (step.playAnimation)
        {
            // 🌟 优先尝试直接播放拖入的 AnimationClip
            if (step.targetClip != null && step.clipTargetObject != null)
            {
                PlayAnimationClipDirectly(step.clipTargetObject, step.targetClip);
                Debug.Log($"[剧情动画] {step.clipTargetObject.name} 直接播放 Clip: {step.targetClip.name}");
            }
            // 次之：按 Animator 状态机播放
            else if (step.targetAnimator != null && !string.IsNullOrEmpty(step.animStateName))
            {
                step.targetAnimator.Play(step.animStateName);
                Debug.Log($"[剧情动画] {step.targetAnimator.name} 播放 Animator 状态: {step.animStateName}");
            }
            else
            {
                Debug.LogWarning($"[剧情警告] 第 {currentIndex + 1} 步勾选了播放动画，但未正确设置 AnimationClip 或 Animator 状态！");
            }
        }

        Debug.Log($"[剧情] 第 {currentIndex + 1}/{dialogueList.Count} 步 | 显示对话: {step.showDialoguePanel} | 播放动画: {step.playAnimation}");
    }

    private void PlayAnimationClipDirectly(GameObject targetObj, AnimationClip clip)
    {
        if (targetObj == null || clip == null) return;

        // 🌟 关键点：将动画 Clip 强制标记为 Legacy 模式，允许旧版 Animation 组件直接播放
        clip.legacy = true;

        Animation anim = targetObj.GetComponent<Animation>();
        if (anim == null)
        {
            anim = targetObj.AddComponent<Animation>();
        }

        // 添加并播放
        anim.AddClip(clip, clip.name);
        anim.Play(clip.name);
    }

    private void ShowNextStep()
    {
        // 🌟 在切到下一步前，检查刚刚结束的这一步是否需要销毁物品
        CheckAndDestroyPreviousStepObject(currentIndex);

        currentIndex++;

        if (currentIndex < dialogueList.Count)
        {
            DisplayStep(dialogueList[currentIndex]);
        }
        else
        {
            EndDialogue();
        }
    }

    /// <summary>
    /// 检查刚播放完的对话，如果勾选了销毁，则在此时刻执行 Destroy
    /// </summary>
    private void CheckAndDestroyPreviousStepObject(int stepIndex)
    {
        if (stepIndex >= 0 && stepIndex < dialogueList.Count)
        {
            DialogueStep step = dialogueList[stepIndex];
            if (step.destroyObjectAfterStep && step.targetObjectToDestroy != null)
            {
                Debug.Log($"🗑️ [剧情] 对话节点【{stepIndex + 1}】已结束，销毁目标物品: {step.targetObjectToDestroy.name}");
                Destroy(step.targetObjectToDestroy);
            }
        }
    }

    private void EndDialogue()
    {
        // 🌟 防漏保障：如果最后一步台词也勾选了销毁物品，结束剧情时确保销毁
        CheckAndDestroyPreviousStepObject(currentIndex);

        isPlaying = false;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        FreezeGameEntities(false);
        Debug.Log("[剧情] 剧情播放完毕，恢复正常战斗操控！");
    }

    private void FreezeGameEntities(bool freeze)
    {
        bool enableState = !freeze;

        if (playerMovementScript != null) playerMovementScript.enabled = enableState;
        if (playerAttackScript != null) playerAttackScript.enabled = enableState;

        if (bossMovementScript != null) bossMovementScript.enabled = enableState;
        if (bossAttackScript != null) bossAttackScript.enabled = enableState;

        if (freeze)
        {
            if (playerMovementScript != null)
            {
                Rigidbody2D pRb = playerMovementScript.GetComponent<Rigidbody2D>();
                if (pRb != null) pRb.linearVelocity = Vector2.zero;
            }
            if (bossMovementScript != null)
            {
                Rigidbody2D bRb = bossMovementScript.GetComponent<Rigidbody2D>();
                if (bRb != null) bRb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.4f);
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            Gizmos.DrawCube(transform.position + (Vector3)col.offset, col.size);
        }
    }
}