using System;
using System.Collections;
using UnityEngine;

public enum AssemblyPhase
{
    Disassemble,
    Assemble,
    Done
}

/// <summary>
/// 청소기 분해 → 결합 단계를 관리한다.
/// 모든 소켓이 비면 결합 단계로, 모든 소켓이 차면 완료로 넘어간다.
/// 완료 시 GameManager를 다음 상태(Vacuum)로 진행시킨다.
/// </summary>
public class AssemblyManager : MonoBehaviour
{
    [SerializeField] private PartSocket[] sockets;
    [Tooltip("true: 먼저 분해해야 결합 단계로 넘어간다. false: 바로 결합 단계에서 시작.")]
    [SerializeField] private bool requireDisassemblyFirst = true;
    [Tooltip("조립이 완료되면 부품을 손으로 뺄 수 없게 잠근다.")]
    [SerializeField] private bool lockPartsOnComplete = true;

    public AssemblyPhase Phase { get; private set; }
    public int FilledCount { get; private set; }
    public int TotalCount => sockets.Length;

    public event Action<AssemblyPhase> OnPhaseChanged;
    public event Action<int, int> OnProgressChanged; // (꽂힌 수, 전체 수)
    public event Action OnAssemblyCompleted;

    private bool ready;

    private IEnumerator Start()
    {
        foreach (PartSocket socket in sockets)
        {
            socket.FilledChanged += HandleFilledChanged;
        }

        // 소켓의 startingSelectedInteractable 선택이 처리될 때까지 대기
        yield return null;
        yield return null;

        ready = true;
        RecountFilled();

        SetPhase(requireDisassemblyFirst ? AssemblyPhase.Disassemble : AssemblyPhase.Assemble);
        Evaluate();
    }

    private void OnDestroy()
    {
        if (sockets == null) return;
        foreach (PartSocket socket in sockets)
        {
            if (socket != null) socket.FilledChanged -= HandleFilledChanged;
        }
    }

    private void HandleFilledChanged(PartSocket socket, bool filled)
    {
        if (!ready) return;
        RecountFilled();
        Evaluate();
    }

    private void RecountFilled()
    {
        int count = 0;
        foreach (PartSocket socket in sockets)
        {
            if (socket.IsFilled) count++;
        }
        FilledCount = count;
        OnProgressChanged?.Invoke(FilledCount, TotalCount);
    }

    private void Evaluate()
    {
        switch (Phase)
        {
            case AssemblyPhase.Disassemble:
                if (FilledCount == 0) SetPhase(AssemblyPhase.Assemble);
                break;

            case AssemblyPhase.Assemble:
                if (FilledCount == TotalCount) Complete();
                break;
        }
    }

    private void SetPhase(AssemblyPhase next)
    {
        Phase = next;
        Debug.Log($"[Assembly] Phase: {next}");
        OnPhaseChanged?.Invoke(next);
    }

    private void Complete()
    {
        if (lockPartsOnComplete)
        {
            foreach (PartSocket socket in sockets)
            {
                socket.LockPart();
            }
        }

        SetPhase(AssemblyPhase.Done);
        OnAssemblyCompleted?.Invoke();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.NextState();
        }
    }
}