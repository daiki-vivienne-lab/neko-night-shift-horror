using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class LampAnomaly : PatrolAnomaly
{
    private const float ResolveRadius = 1.2f;

    private void Awake()
    {
        End();
    }

    public override void Begin()
    {
        SetColor(new Color(1f, 0.15f, 0.1f));
    }

    public override bool CanResolve(Vector3 catPosition)
    {
        return (catPosition - transform.position).sqrMagnitude <= ResolveRadius * ResolveRadius;
    }

    public override void End()
    {
        SetColor(new Color(1f, 0.9f, 0.65f));
    }

    private void SetColor(Color color)
    {
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", color);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }
}
