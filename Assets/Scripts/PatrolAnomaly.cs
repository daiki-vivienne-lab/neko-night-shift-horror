using UnityEngine;

public abstract class PatrolAnomaly : MonoBehaviour
{
    public abstract void Begin();
    public abstract bool CanResolve(Vector3 catPosition);
    public abstract void End();
}
