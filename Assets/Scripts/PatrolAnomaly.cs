using UnityEngine;

public abstract class PatrolAnomaly : MonoBehaviour
{
    internal virtual bool RequiresInteraction => true;
    internal virtual void Tick(Vector3 catPosition, float deltaTime) { }

    public abstract void Begin();
    public abstract bool CanResolve(Vector3 catPosition);
    public abstract void End();
}
