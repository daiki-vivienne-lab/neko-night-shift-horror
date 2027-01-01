using System;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Neko.PlayModeTests")]

[RequireComponent(typeof(CharacterController))]
public sealed class CatController : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private PatrolClock clock;
    [SerializeField] private bool suppressPunch;

    private const float EyeHeight = 0.30f;
    private const float WalkSpeed = 2.5f;
    private const float MouseSensitivity = 2f;
    private const float BobHeight = 0.012f;
    private const float PunchRange = 1.1f;
    private CharacterController body;
    private CatPunchFeedback punchFeedback;
    private float pitch;
    private float verticalSpeed;
    private float stepPhase;

    internal bool InputSuppressed { get; set; }

    internal void PointView(Vector3 direction)
    {
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(flat);
        pitch = Mathf.Clamp(-Mathf.Atan2(direction.y, flat.magnitude) * Mathf.Rad2Deg, -80f, 80f);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        punchFeedback = gameObject.AddComponent<CatPunchFeedback>();
    }

    private void Start()
    {
        SetCursorLocked(true);
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
        punchFeedback?.Clear();
    }

    private void Update()
    {
        bool wasLocked = Cursor.lockState == CursorLockMode.Locked;
        if (Input.GetKeyDown(KeyCode.Escape))
            SetCursorLocked(false);
        else if (Input.GetMouseButtonDown(0))
            SetCursorLocked(true);

        if (InputSuppressed)
            return;

        Vector2 look = Cursor.lockState == CursorLockMode.Locked
            ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"))
            : Vector2.zero;

        Step(ReadMovement(Input.GetKey), look, Time.deltaTime);
        if (wasLocked && Cursor.lockState == CursorLockMode.Locked)
        {
            HandleRepairInput(Input.GetMouseButtonDown(1));
            HandlePunchInput(Input.GetButtonDown("Fire1"));
        }
    }

    internal bool HandlePunchInput(bool pressed)
    {
        if (!pressed || suppressPunch)
            return false;

        bool hit = TryRepelMonster();
        punchFeedback.Play(hit);
        return hit;
    }

    internal bool HandleRepairInput(bool pressed)
    {
        if (!pressed || clock == null || !clock.TryRepairFridge())
            return false;

        punchFeedback.PlayRepair();
        return true;
    }

    private bool TryRepelMonster()
    {
        Physics.SyncTransforms();
        if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit,
                PunchRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return false;

        var monster = hit.collider.GetComponent<MonsterApproach>();
        return monster != null && monster.TryRepel();
    }

    internal static Vector2 ReadMovement(Func<KeyCode, bool> pressed)
    {
        float x = (pressed(KeyCode.D) ? 1f : 0f) - (pressed(KeyCode.A) ? 1f : 0f);
        float z = (pressed(KeyCode.W) ? 1f : 0f) - (pressed(KeyCode.S) ? 1f : 0f);
        return new Vector2(x, z);
    }

    internal void Step(Vector2 movement, Vector2 look, float deltaTime)
    {
        if (InputSuppressed)
            return;

        transform.Rotate(0f, look.x * MouseSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - look.y * MouseSensitivity, -80f, 80f);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 input = Vector2.ClampMagnitude(movement, 1f);
        Vector3 planarVelocity = transform.right * input.x + transform.forward * input.y;
        verticalSpeed = body.isGrounded ? -1f : verticalSpeed - 9.81f * deltaTime;

        Vector3 before = transform.position;
        body.Move((planarVelocity * WalkSpeed + verticalSpeed * Vector3.up) * deltaTime);
        Vector3 displacement = transform.position - before;
        displacement.y = 0f;

        float bob = 0f;
        if (body.isGrounded && input.sqrMagnitude > 0f && displacement.sqrMagnitude > 0.000001f)
        {
            stepPhase += displacement.magnitude * 12f;
            bob = Mathf.Sin(stepPhase) * BobHeight;
        }
        else
        {
            stepPhase = 0f;
        }
        view.localPosition = new Vector3(0f, EyeHeight + bob, 0f);
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
