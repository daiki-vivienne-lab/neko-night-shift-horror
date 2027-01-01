using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CustomerEncounterScene : MonoBehaviour
{
    private const float MagicRange = 5.5f;
    private const float RearDoorZ = 10f;
    private const float RearDoorX = 3.5f;
    private const string TitleScene = "Title";
    private static readonly Vector3 ClerkPosition = new(-3f, 0f, 3f);
    private static readonly Vector3 NormalStop = new(-3.8f, 0f, 7f);
    private static readonly Vector3 MonsterStop = new(-2f, 0f, 7.65f);
    private static readonly Vector3 NormalAisle = new(-3.85f, 0f, 4.9f);
    private static readonly Vector3 MonsterAisle = new(0.65f, 0f, 6.5f);
    private static readonly Vector3 Outside = new(0f, 0.02f, -1.25f);
    private static readonly Vector3[] ApproachRoute = {
        new(-3.75f, 0f, 6.2f), new(-3.75f, 0f, 4.75f), new(-3.42f, 0f, 3.42f)
    };

    internal enum Cue { Watch, Cast, WrongTarget, Return, Success, Failure }

    [SerializeField] private CatController cat;
    [SerializeField] private Camera catView;
    [SerializeField] private Texture2D messages;
    [SerializeField] private Material surface;
    [SerializeField] private Material glass;

    private readonly CustomerEncounterLogic logic = new();
    private readonly List<Material> materials = new();
    private Transform clerk;
    private Transform monsterHead;
    private Transform monsterRoot;
    private Transform normalRoot;
    private Collider shelfCover;
    private GameObject frontGate;
    private float scareUntil;
    private float wrongTargetUntil;
    private float magicFlashUntil;
    private bool threatStarted;
    private bool normalEnteredAisle;
    private bool monsterEnteredAisle;
    private int approachPoint;
    private Vector3 previousCatPosition;

    internal CustomerEncounterState State => logic.State;
    internal Transform Monster => monsterRoot;
    internal Transform NormalCustomer => normalRoot;
    internal Transform Clerk => clerk;
    internal Transform MonsterHead => monsterHead;
    internal Transform NormalShadow => normalRoot.Find("Contact shadow");
    internal Transform MonsterShadow => monsterRoot.Find("Contact shadow");
    internal Cue CurrentCue => State.Phase switch
    {
        EncounterPhase.Arriving => Cue.Watch,
        EncounterPhase.CaughtOutside or EncounterPhase.Returning => Cue.Return,
        EncounterPhase.Repelled => Cue.Success,
        EncounterPhase.Failed => Cue.Failure,
        _ => Time.time < wrongTargetUntil ? Cue.WrongTarget : Cue.Cast
    };

    private void Awake()
    {
        BuildStore();
        previousCatPosition = cat.transform.position;
        logic.StartEncounter(CustomerKind.Monster);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene(TitleScene);
            return;
        }

        if (State.Phase == EncounterPhase.Arriving)
        {
            WalkCustomer(normalRoot, normalEnteredAisle ? NormalStop : NormalAisle, 2.8f);
            WalkCustomer(monsterRoot, monsterEnteredAisle ? MonsterStop : MonsterAisle, 2.8f);
            normalEnteredAisle |= normalRoot.position == NormalAisle;
            monsterEnteredAisle |= monsterRoot.position == MonsterAisle;
            if (normalRoot.position == NormalStop && monsterRoot.position == MonsterStop)
            {
                normalRoot.rotation = Quaternion.LookRotation(Vector3.right);
                monsterRoot.rotation = Quaternion.LookRotation(Vector3.forward);
                logic.BeginObserving();
            }
        }

        Vector3 player = cat.transform.position;
        if (State.Phase == EncounterPhase.CaughtOutside && player.z > 0.65f)
            logic.BeginReturn();

        // The front entrance is gated after discovery. Recovery needs a real
        // crossing of the rear doorway from the outside, in the inward direction.
        if (State.Phase == EncounterPhase.Returning && previousCatPosition.z >= RearDoorZ &&
            player.z < RearDoorZ && Mathf.Abs(player.x - RearDoorX) < 0.8f)
        {
            logic.CompleteReturn();
            frontGate.SetActive(false);
        }
        previousCatPosition = player;

        if (threatStarted && State.Phase is (EncounterPhase.CaughtOutside or EncounterPhase.Returning or EncounterPhase.Observing))
            AdvanceThreat();

        if (State.Phase == EncounterPhase.Observing)
            CheckShelfScare();

        if (monsterRoot.gameObject.activeSelf && Time.time < scareUntil)
        {
            Vector3 look = catView.transform.position - monsterHead.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(look, Vector3.up);
            if (horizontal.sqrMagnitude > 0.001f)
                monsterHead.rotation = Quaternion.LookRotation(horizontal);
        }
        else
        {
            monsterHead.localRotation = Quaternion.identity;
        }

        HandleMagicInput(Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(KeyCode.E));
    }

    internal MagicResult HandleMagicInput(bool pressed)
    {
        if (!pressed || State.Phase != EncounterPhase.Observing)
            return MagicResult.NotReady;

        Physics.SyncTransforms();
        Ray ray = new(catView.transform.position, catView.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, MagicRange) ||
            (hit.transform != monsterRoot && hit.transform != normalRoot))
            return MagicResult.NotReady;

        var result = logic.TryUseMagic(hit.transform == monsterRoot, IsSeenByClerk());
        magicFlashUntil = Time.time + 0.28f;
        switch (result)
        {
            case MagicResult.SpottedByClerk:
                threatStarted = true;
                frontGate.SetActive(true);
                EjectCat();
                break;
            case MagicResult.RepelledMonster:
                monsterRoot.gameObject.SetActive(false);
                break;
            case MagicResult.WrongTarget:
                wrongTargetUntil = Time.time + 1.8f;
                break;
        }

        return result;
    }

    internal bool IsSeenByClerk()
    {
        Vector3 eye = clerk.position + Vector3.up * 1.35f;
        Vector3 toCat = catView.transform.position - eye;
        if (toCat.sqrMagnitude > 64f || Vector3.Dot(clerk.forward, toCat.normalized) < 0.45f)
            return false;

        return !Physics.Linecast(eye, catView.transform.position, out RaycastHit hit) ||
            hit.transform == cat.transform;
    }

    private void CheckShelfScare()
    {
        Vector3 toMonster = monsterRoot.position - cat.transform.position;
        toMonster.y = 0f;
        if (toMonster.sqrMagnitude > 1.35f * 1.35f ||
            Vector3.Dot(catView.transform.forward, toMonster.normalized) < 0.55f)
            return;

        Vector3 clerkEye = clerk.position + Vector3.up * 1.35f;
        bool behindShelf = Physics.Linecast(clerkEye, catView.transform.position, out RaycastHit cover)
            && cover.collider == shelfCover;
        bool canSeeHead = !Physics.Linecast(catView.transform.position, monsterHead.position, out RaycastHit hit)
            || hit.transform == monsterRoot;
        if (logic.TryTriggerJumpScare(behindShelf && canSeeHead))
            scareUntil = Time.time + 0.55f;
    }

    private void EjectCat()
    {
        CharacterController body = cat.GetComponent<CharacterController>();
        body.enabled = false;
        cat.transform.position = Outside;
        cat.PointView(Vector3.forward);
        body.enabled = true;
        previousCatPosition = Outside;
    }

    private void AdvanceThreat()
    {
        Vector3 destination = ApproachRoute[approachPoint];
        WalkCustomer(monsterRoot, destination, 0.24f);
        if (monsterRoot.position != destination)
            return;

        if (approachPoint < ApproachRoute.Length - 1)
            approachPoint++;
        else
            logic.MarkFailed();
    }

    private static void WalkCustomer(Transform customer, Vector3 destination, float speed)
    {
        Vector3 direction = destination - customer.position;
        if (direction.sqrMagnitude > 0.0001f)
            customer.rotation = Quaternion.LookRotation(direction);
        customer.position = Vector3.MoveTowards(customer.position, destination, speed * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (State == null || messages == null)
            return;

        float width = Mathf.Min(650f, Screen.width * 0.94f);
        float height = width * 56f / 760f;
        int row = (int)CurrentCue + 1;
        GUI.DrawTextureWithTexCoords(new Rect((Screen.width - width) / 2f, Screen.height - height - 22f, width, height),
            messages, new Rect(0f, (6 - row) / 7f, 1f, 1f / 7f));

        Color previous = GUI.color;
        GUI.color = Time.time < magicFlashUntil ? new Color(0.55f, 0.85f, 1f) : Color.white;
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        GUI.DrawTexture(new Rect(center.x - 4f, center.y - 1f, 8f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(center.x - 1f, center.y - 4f, 2f, 8f), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void BuildStore()
    {
        Material night = Paint(new Color(0.16f, 0.2f, 0.26f));
        Material floor = Paint(new Color(0.66f, 0.68f, 0.62f));
        Material wall = Paint(new Color(0.56f, 0.63f, 0.64f));
        Material fixture = Paint(new Color(0.21f, 0.33f, 0.35f));
        Material door = Paint(new Color(0.26f, 0.64f, 0.40f));
        Material customer = Paint(new Color(0.54f, 0.37f, 0.27f));
        Material uniform = Paint(new Color(0.20f, 0.48f, 0.42f));
        Material skin = Paint(new Color(0.75f, 0.61f, 0.49f));
        Material eyes = Paint(new Color(0.12f, 0.09f, 0.08f));
        Material shadow = Paint(new Color(0.21f, 0.24f, 0.22f));

        Box("Outside walkway", new(0f, -0.15f, 5f), new(17f, 0.3f, 17f), night);
        Box("Front curb", new(0f, 0.17f, -3.4f), new(17f, 0.34f, 0.2f), fixture);
        Box("Rear curb", new(0f, 0.17f, 13.4f), new(17f, 0.34f, 0.2f), fixture);
        Box("West curb", new(-8.4f, 0.17f, 5f), new(0.2f, 0.34f, 17f), fixture);
        Box("East curb", new(8.4f, 0.17f, 5f), new(0.2f, 0.34f, 17f), fixture);
        Box("Sales floor", new(0f, -0.08f, 5f), new(10f, 0.18f, 10f), floor);
        Box("Ceiling", new(0f, 2.9f, 5f), new(10f, 0.2f, 10f), wall);
        Box("West wall", new(-5f, 1.4f, 5f), new(0.2f, 2.8f, 10f), wall);
        Box("East wall", new(5f, 1.4f, 5f), new(0.2f, 2.8f, 10f), wall);
        Box("Front left", new(-3f, 1.4f, 0f), new(4f, 2.8f, 0.2f), wall);
        Box("Front right", new(3f, 1.4f, 0f), new(4f, 2.8f, 0.2f), wall);
        Box("Rear west corner", new(-4.75f, 1.4f, RearDoorZ), new(0.5f, 2.8f, 0.2f), wall);
        Box("Rear wall", new(-0.22f, 1.4f, RearDoorZ), new(5.64f, 2.8f, 0.2f), wall);
        Box("Rear window lintel", new(-3.8f, 2.45f, RearDoorZ), new(1.4f, 0.7f, 0.2f), wall);
        Box("Rear window sill", new(-3.8f, 0.075f, RearDoorZ), new(1.4f, 0.15f, 0.2f), fixture);
        Box("Rear window", new(-3.8f, 1.125f, RearDoorZ), new(1.4f, 1.95f, 0.05f), glass);
        Box("Rear corner", new(4.7f, 1.4f, RearDoorZ), new(0.6f, 2.8f, 0.2f), wall);
        Box("Green rear doorway", new(RearDoorX, 2.3f, RearDoorZ), new(1.8f, 0.7f, 0.28f), door);
        Box("Rear threshold", new(RearDoorX, 0.017f, RearDoorZ), new(1.7f, 0.018f, 0.46f), door);
        Box("Checkout", new(-3f, 0.48f, 2.2f), new(1.6f, 0.96f, 0.72f), fixture);
        Box("Register", new(-3f, 1.08f, 2.25f), new(0.44f, 0.23f, 0.26f), night);
        shelfCover = Box("Shelf cover", new(-1.8f, 0.7f, 5.5f), new(2.4f, 1.4f, 0.66f), fixture)
            .GetComponent<Collider>();
        for (int i = 0; i < 6; i++)
            Box("Shelf carton", new(-2.82f + 0.39f * i, 1.51f, 5.48f), new(0.23f, 0.22f, 0.35f), customer);

        frontGate = new GameObject("Closed front gate");
        frontGate.transform.SetParent(transform);
        Box("Gate stop", new(0f, 0.26f, 0f), new(1.98f, 0.52f, 0.15f), fixture, frontGate.transform);
        Box("Gate rail", new(0f, 1.1f, 0f), new(1.98f, 0.12f, 0.15f), fixture, frontGate.transform);
        frontGate.SetActive(false);

        clerk = Person("Clerk", ClerkPosition, uniform, skin, eyes, shadow, out _);
        normalRoot = Person("Customer 1", new(-0.62f, 0f, -0.7f), customer, skin, eyes, shadow, out _);
        monsterRoot = Person("Customer 2", new(0.64f, 0f, -1.2f), customer, skin, eyes, null, out monsterHead);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.43f);
        AddLamp(new(0f, 2.6f, 2.5f), 10f, 2.0f);
        AddLamp(new(0f, 2.6f, 7.8f), 9f, 2.0f);
        AddLamp(new(6.2f, 2.25f, 5.4f), 11f, 1.15f);
        AddLamp(new(RearDoorX, 2.5f, 11.2f), 5f, 1.1f);
    }

    private Transform Person(string label, Vector3 position, Material clothes, Material skin, Material eyes,
        Material shadow, out Transform head)
    {
        var root = new GameObject(label).transform;
        root.SetParent(transform);
        root.position = position;
        var body = root.gameObject.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * 0.82f;
        body.height = 1.64f;
        body.radius = 0.27f;

        Shape(PrimitiveType.Capsule, "Coat", root, new(0f, 0.84f, 0f), new(0.54f, 0.48f, 0.36f), clothes);
        Shape(PrimitiveType.Cube, "Left leg", root, new(-0.14f, 0.28f, 0f), new(0.16f, 0.56f, 0.18f), clothes);
        Shape(PrimitiveType.Cube, "Right leg", root, new(0.14f, 0.28f, 0f), new(0.16f, 0.56f, 0.18f), clothes);
        head = Shape(PrimitiveType.Sphere, "Head", root, new(0f, 1.48f, 0f), new(0.36f, 0.43f, 0.36f), skin);
        Shape(PrimitiveType.Sphere, "Left eye", head, new(-0.19f, 0.05f, 0.44f), new(0.12f, 0.13f, 0.10f), eyes);
        Shape(PrimitiveType.Sphere, "Right eye", head, new(0.19f, 0.05f, 0.44f), new(0.12f, 0.13f, 0.10f), eyes);
        if (shadow != null)
            Shape(PrimitiveType.Cylinder, "Contact shadow", root, new(0.22f, 0.023f, -0.14f),
                new(0.89f, 0.006f, 0.69f), shadow);
        return root;
    }

    private GameObject Box(string label, Vector3 position, Vector3 scale, Material material, Transform parent = null)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Place(box, label, parent == null ? transform : parent, position, scale, material);
        return box;
    }

    private static Transform Shape(PrimitiveType type, string label, Transform parent, Vector3 position,
        Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.GetComponent<Collider>().enabled = false;
        Place(part, label, parent, position, scale, material);
        var renderer = part.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (label == "Contact shadow")
            renderer.receiveShadows = false;
        return part.transform;
    }

    private static void Place(GameObject obj, string label, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        obj.name = label;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private Material Paint(Color color)
    {
        // Copy the scene's serialized material so its shader is present in players.
        var material = new Material(surface);
        material.SetColor(ColorProperty, color);
        materials.Add(material);
        return material;
    }

    private void AddLamp(Vector3 position, float range, float intensity)
    {
        var light = new GameObject("Store light").AddComponent<Light>();
        light.transform.SetParent(transform, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.range = range;
        light.intensity = intensity;
    }

    private void OnDestroy()
    {
        foreach (Material material in materials)
            Destroy(material);
    }
}
