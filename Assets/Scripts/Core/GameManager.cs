using System;
using UnityEngine;

public enum GameState
{
    Assemble,
    Vacuum,
    Mop,
    Result
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameState startState = GameState.Assemble;

    public GameState Current { get; private set; }

    /// <summary>(이전 상태, 새 상태)</summary>
    public event Action<GameState, GameState> OnStateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Current = startState;
        OnStateChanged?.Invoke(startState, startState);
    }

    public void SetState(GameState next)
    {
        if (next == Current) return;

        GameState prev = Current;
        Current = next;
        Debug.Log($"[GameState] {prev} -> {next}");
        OnStateChanged?.Invoke(prev, next);
    }

    /// <summary>Assemble → Vacuum → Mop → Result 순서로 다음 단계로 진행.</summary>
    public void NextState()
    {
        if (Current == GameState.Result) return;
        SetState(Current + 1);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
