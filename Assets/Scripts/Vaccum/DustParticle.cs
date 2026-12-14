using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DustParticle : MonoBehaviour
{
    public bool IsCollected { get; private set; }

    /// <summary>흡입되었을 때 한 번만 호출된다. 중복 흡입을 막기 위해 이미 수거된 경우 false를 반환.</summary>
    public bool Collect()
    {
        if (IsCollected) return false;
        IsCollected = true;
        Destroy(gameObject);
        return true;
    }
}
