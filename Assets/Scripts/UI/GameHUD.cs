using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 현재 단계 안내와 진행률을 보여주고, 결과 화면을 표시한다.
/// 결과 화면에서 A 버튼(또는 키보드 R)을 누르면 씬을 다시 시작한다.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private AssemblyManager assembly;
    [SerializeField] private DustSpawner dust;
    [SerializeField] private FloorDirtMap floor;

    [Header("HUD")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private TMP_Text stepText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text percentText;
    [Tooltip("Image Type을 Filled / Horizontal 로 설정한 이미지")]
    [SerializeField] private Image progressFill;

    [Header("Result")]
    [SerializeField] private GameObject resultRoot;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultDetailText;
    [Tooltip("첫 번째 값(초) 이내면 3성, 두 번째 값 이내면 2성, 그 이후는 1성")]
    [SerializeField] private float[] starTimeLimits = { 300f, 480f };
    [Tooltip("결과 화면이 뜬 뒤 이 시간(초) 동안은 재시작 입력을 무시한다.")]
    [SerializeField] private float restartInputDelay = 1.5f;

    private float startTime;
    private float resultShownTime;
    private bool resultShown;
    private bool dirty = true;

    private int asmFilled, asmTotal;
    private float dustProgress, floorProgress;

    private InputAction restartAction;

    private void Awake()
    {
        restartAction = new InputAction("Restart", InputActionType.Button);
        restartAction.AddBinding("<XRController>{RightHand}/primaryButton");
        restartAction.AddBinding("<XRController>{LeftHand}/primaryButton");
        restartAction.AddBinding("<Keyboard>/r");
        restartAction.performed += OnRestartPerformed;
    }

    private void Start()
    {
        startTime = Time.time;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        if (assembly != null)
        {
            assembly.OnProgressChanged += HandleAssemblyProgress;
            assembly.OnPhaseChanged += HandleAssemblyPhase;
            asmTotal = assembly.TotalCount;
            asmFilled = assembly.FilledCount;
        }
        if (dust != null) dust.OnProgressChanged += HandleDustProgress;
        if (floor != null) floor.OnProgressChanged += HandleFloorProgress;

        dirty = true;
    }

    private void OnDestroy()
    {
        if (restartAction != null)
        {
            restartAction.performed -= OnRestartPerformed;
            restartAction.Disable();
            restartAction.Dispose();
        }

        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
        if (assembly != null)
        {
            assembly.OnProgressChanged -= HandleAssemblyProgress;
            assembly.OnPhaseChanged -= HandleAssemblyPhase;
        }
        if (dust != null) dust.OnProgressChanged -= HandleDustProgress;
        if (floor != null) floor.OnProgressChanged -= HandleFloorProgress;
    }

    private void HandleStateChanged(GameState prev, GameState next) => dirty = true;
    private void HandleAssemblyPhase(AssemblyPhase phase) => dirty = true;

    private void HandleAssemblyProgress(int filled, int total)
    {
        asmFilled = filled;
        asmTotal = total;
        dirty = true;
    }

    private void HandleDustProgress(int collected, int total)
    {
        dustProgress = total == 0 ? 0f : (float)collected / total;
        dirty = true;
    }

    private void HandleFloorProgress(float progress)
    {
        floorProgress = progress;
        dirty = true;
    }

    // 진행률 이벤트가 프레임당 여러 번 와도 텍스트는 프레임당 한 번만 갱신한다.
    private void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        Refresh();
    }

    private void Refresh()
    {
        GameState state = GameManager.Instance != null ? GameManager.Instance.Current : GameState.Assemble;
        bool isResult = state == GameState.Result;

        if (hudRoot != null) hudRoot.SetActive(!isResult);
        if (resultRoot != null) resultRoot.SetActive(isResult);

        if (isResult)
        {
            ShowResult();
            return;
        }

        string step;
        string instruction;
        float progress;

        switch (state)
        {
            case GameState.Vacuum:
                step = "2단계  흡입";
                instruction = "트리거를 누른 채 먼지에 노즐을 가져다 대세요";
                progress = dustProgress;
                break;

            case GameState.Mop:
                step = "3단계  걸레질";
                instruction = "걸레를 잡고 바닥을 문질러 닦으세요";
                progress = floorProgress;
                break;

            default: // Assemble
                if (assembly != null && assembly.Phase == AssemblyPhase.Assemble)
                {
                    step = "1단계  청소기 결합";
                    instruction = $"부품을 제자리에 끼우세요  ({asmFilled}/{asmTotal})";
                    progress = asmTotal == 0 ? 0f : (float)asmFilled / asmTotal;
                }
                else
                {
                    step = "1단계  청소기 분해";
                    instruction = $"청소기 부품을 모두 빼세요  ({asmTotal - asmFilled}/{asmTotal})";
                    progress = asmTotal == 0 ? 0f : (float)(asmTotal - asmFilled) / asmTotal;
                }
                break;
        }

        if (stepText != null) stepText.text = step;
        if (instructionText != null) instructionText.text = instruction;
        if (percentText != null) percentText.text = $"{progress * 100f:F0}%";
        if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(progress);
    }

    private void ShowResult()
    {
        if (resultShown) return;
        resultShown = true;
        resultShownTime = Time.time;

        float elapsed = Time.time - startTime;
        int stars = 3;
        foreach (float limit in starTimeLimits)
        {
            if (elapsed > limit) stars--;
        }
        stars = Mathf.Clamp(stars, 1, 3);
        string starText = new string('★', stars) + new string('☆', 3 - stars);

        int minutes = Mathf.FloorToInt(elapsed / 60f);
        int seconds = Mathf.FloorToInt(elapsed % 60f);
        int collected = dust != null ? dust.Collected : 0;
        int dustTotal = dust != null ? dust.Total : 0;
        float floorPercent = floor != null ? floor.Progress * 100f : 0f;

        if (resultTitleText != null) resultTitleText.text = "청소 완료!";
        if (resultDetailText != null)
        {
            resultDetailText.text =
                $"걸린 시간   {minutes:00}:{seconds:00}\n" +
                $"흡입한 먼지   {collected} / {dustTotal}\n" +
                $"바닥 청소율   {floorPercent:F0}%\n\n" +
                $"평가   {starText}\n\n" +
                "A 버튼을 누르면 다시 시작합니다";
        }

        restartAction.Enable();
    }

    private void OnRestartPerformed(InputAction.CallbackContext ctx)
    {
        if (!resultShown) return;
        if (Time.time - resultShownTime < restartInputDelay) return;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}   
