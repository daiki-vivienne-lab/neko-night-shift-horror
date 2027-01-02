using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NightPrototypeScene : MonoBehaviour
{
    private const float RearDoorZ = 10f;
    private const float RearDoorX = 3.5f;
    private const float MagicRange = 5.5f;
    private static readonly Vector3 ClerkPosition = new(-3f, 0f, 3f);
    private static readonly Vector3 Front = new(0f, 0f, -1.55f);
    private static readonly Vector3 RegisterQueue = new(-3.1f, 0f, 3.95f);
    private static readonly Vector3 ShelfCustomer = new(-1.85f, 0f, 4.65f);
    private static readonly Vector3 EastAisle = new(1.45f, 0f, 4.7f);
    private static readonly Vector3 EntryPursuitAisle = new(1.9f, 0f, 3.4f);
    private static readonly CustomerKind[] ArrivalOrder = {
        CustomerKind.Normal, CustomerKind.Monster, CustomerKind.Monster, CustomerKind.Monster,
        CustomerKind.Normal, CustomerKind.Monster, CustomerKind.Normal, CustomerKind.Monster
    };

    private sealed class Customer
    {
        internal NightCustomerState State;
        internal Transform Root;
        internal Transform Head;
        internal Transform Parcel;
        internal AudioSource Steps;
        internal float Traveled;
        internal float Hold;
        internal bool Hunting;
        internal bool ApproachingThroughAisle;
        internal float Scare;
    }

    [SerializeField] private CatController cat;
    [SerializeField] private Camera catView;
    [SerializeField] private Texture2D messages;
    [SerializeField] private Material surface;
    [SerializeField] private Material glass;
    [SerializeField] private Material footprints;

    private NightFlowLogic logic;
    private readonly List<Customer> customers = new();
    private readonly List<GameObject> stock = new();
    private readonly List<Material> materials = new();
    private Transform clerk;
    private Transform clerkTool;
    private Collider shelfCover;
    private GameObject frontGate;
    private Light checkoutLamp;
    private Light magicLight;
    private GameObject carryArms;
    private Material customerClothes, customerSkin, customerEyes, contactShadow;
    private AudioClip footstep, neckSound;
    private Transform carrier;
    private Customer carryingCustomer;
    private bool held;
    private float nextArrival = 1f;
    private float feedbackUntil;
    private float currentTime;
    private float lastCatZ;
    private NightMagicOutcome lastMagic;
    private CharacterController body;
    private bool releasePending;

    internal NightFlowState State => logic.State;
    internal Transform Clerk => clerk;
    internal ClerkActivity Activity => logic.ClerkActivity.CurrentActivity;
    internal bool IsCarrying => held;
    internal Transform Carrier => carrier;
    internal int RemainingStock => stock.FindAll(item => item.activeSelf).Count;
    internal bool AutomaticTime { get; set; } = true;
    internal Transform CustomerBody(int id) => customers.Find(customer => customer.State.Id == id)?.Root;
    internal bool HasAudibleSteps(int id) => customers.Find(customer => customer.State.Id == id)?.Steps != null;

    private void Awake()
    {
        BuildStore();
        body = cat.GetComponent<CharacterController>();
        logic = new NightFlowLogic(Environment.TickCount, 75f);
        logic.EnqueueCustomers(ArrivalOrder);
        footstep = MakeSound("Shoe on tile", 0.12f, 116f);
        neckSound = MakeSound("Cloth snap", 0.20f, 68f);
        lastCatZ = cat.transform.position.z;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene("Title");
            return;
        }
        if (AutomaticTime)
            Tick(Time.deltaTime);
        HandleMagicInput(Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(KeyCode.E));
    }

    // Uses the same presentation clock and scene actions in PlayMode as at runtime.
    internal void ConfigureClock(int seed, float seconds)
    {
        if (State.Customers.Count != 0)
            throw new InvalidOperationException("Configure before the first customer arrives.");
        currentTime = 0f;
        logic = new NightFlowLogic(seed, seconds);
        logic.EnqueueCustomers(ArrivalOrder);
    }

    internal void Tick(float dt)
    {
        currentTime += dt;
        if (State.Phase == NightPhase.Running)
        {
            logic.Tick(dt);
            if (State.Phase == NightPhase.Cleared)
            {
                RenderSettings.ambientLight = new Color(0.72f, 0.73f, 0.67f);
                checkoutLamp.color = new Color(1f, 0.9f, 0.71f);
            }
        }

        if (carrier != null)
            CarryCat(dt);
        else if (State.Phase == NightPhase.Running)
            UpdateClerk(dt);

        if (State.Phase == NightPhase.Running)
        {
            if (currentTime >= nextArrival && State.WaitingCustomerCount > 0)
            {
                SpawnCustomer();
                nextArrival += State.Customers.Count == 4 ? 12f : 4f;
            }

            foreach (Customer customer in customers)
                UpdateCustomer(customer, dt);
        }

        if (carrier == null && State.CatLocation != CatLocation.Inside && State.Phase == NightPhase.Running)
        {
            Vector3 player = cat.transform.position;
            if (State.CatLocation == CatLocation.EjectedOutside && player.z > 0.65f)
                logic.BeginReturn();
            if (lastCatZ >= RearDoorZ && player.z < RearDoorZ && Mathf.Abs(player.x - RearDoorX) < 0.82f &&
                logic.CompleteReturn())
                frontGate.SetActive(false);
        }
        lastCatZ = cat.transform.position.z;

        magicLight.intensity = 1.5f * Mathf.Clamp01((feedbackUntil - currentTime) / 0.45f);
    }

    internal NightMagicOutcome HandleMagicInput(bool pressed)
    {
        var miss = new NightMagicOutcome(NightMagicResult.NotReady, ClerkPerception.None, 0f, EjectionReason.None);
        if (!pressed || State.Phase != NightPhase.Running || State.CatLocation != CatLocation.Inside ||
            cat.transform.position.z <= 0f || cat.transform.position.z >= RearDoorZ)
            return miss;
        Physics.SyncTransforms();
        Transform view = catView.transform;
        if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, MagicRange))
            return miss;
        Customer target = customers.Find(customer => customer.Root == hit.transform && customer.State.IsActive);
        if (target == null || target.Root.position.z < 0.4f)
            return miss;

        lastMagic = logic.TryUseMagic(target.State.Id, Perceive(view.position, hit.point, target.Root), 0.65f);
        feedbackUntil = currentTime + 0.45f;
        magicLight.transform.position = hit.point - view.forward * 0.15f;
        if (lastMagic.Result == NightMagicResult.RepelledMonster)
            target.Root.gameObject.SetActive(false);
        if (lastMagic.EjectionReason != EjectionReason.None)
        {
            carryingCustomer = lastMagic.EjectionReason == EjectionReason.AngryCustomer ? target : null;
            carrier = carryingCustomer == null ? clerk : carryingCustomer.Root;
            cat.InputSuppressed = true;
            foreach (Customer customer in customers)
            {
                if (customer.State.IsActive && customer.State.Kind == CustomerKind.Monster &&
                    customer.Root.position.z > 0.65f)
                    StartEjectionPursuit(customer);
            }
        }
        return lastMagic;
    }

    internal ClerkPerception Perceive(Vector3 castingEye, Vector3 impact, Transform target = null)
    {
        if (Activity == ClerkActivity.InBackRoom && clerk.position.z > 8.75f)
            return ClerkPerception.None;
        if (Sees(castingEye, 7f, 0.52f, cat.transform))
            return ClerkPerception.Direct;
        // A small light pulse at the hit is noticeable only if that spot is visible nearby.
        if (Sees(impact, 4f, 0.62f, target))
            return ClerkPerception.Indirect;
        return ClerkPerception.None;
    }

    private bool Sees(Vector3 point, float range, float cosine, Transform allowed)
    {
        Vector3 eye = clerk.position + Vector3.up * 1.36f;
        Vector3 delta = point - eye;
        if (delta.sqrMagnitude > range * range || Vector3.Dot(clerk.forward, delta.normalized) < cosine)
            return false;
        // Stop just before the impact surface; anything earlier obscures it.
        Vector3 end = point - delta.normalized * 0.025f;
        return !Physics.Linecast(eye, end, out RaycastHit hit) || hit.transform == allowed;
    }

    private void UpdateClerk(float dt)
    {
        Vector3 destination;
        Vector3 direction;
        switch (Activity)
        {
            case ClerkActivity.Stocking:
                destination = new Vector3(-0.72f, 0f, 6.38f); direction = Vector3.back; break;
            case ClerkActivity.TidyingShelf:
                destination = new Vector3(-1.5f, 0f, 4.38f); direction = Vector3.forward; break;
            case ClerkActivity.Cleaning:
                destination = new Vector3(2.5f + 0.34f * Mathf.Sin(currentTime), 0f, 3.25f);
                direction = Vector3.right; break;
            case ClerkActivity.InBackRoom:
                destination = new Vector3(3.42f, 0f, 9.41f); direction = Vector3.right; break;
            default:
                destination = ClerkPosition; direction = Vector3.forward; break;
        }
        if (Move(clerk, destination, 2.8f, dt))
            clerk.rotation = Quaternion.LookRotation(direction);
        clerkTool.gameObject.SetActive(Activity != ClerkActivity.AtRegister);
        clerkTool.localRotation = Quaternion.Euler(32f * Mathf.Sin(currentTime * 6f),
            Activity == ClerkActivity.Cleaning ? 45f : 0f, 20f);
    }

    private void SpawnCustomer()
    {
        NightCustomerState state = logic.SpawnNextCustomer();
        if (state == null)
            return;
        var customer = new Customer { State = state };
        customer.Root = Person($"Visitor {state.Id + 1}", Front + Vector3.forward * 0.15f,
            customerClothes, customerSkin, customerEyes, contactShadow, out customer.Head);
        customer.Parcel = Shape(PrimitiveType.Cube, "Basket item", customer.Root,
            new Vector3(0.30f, 0.78f, 0.28f), new Vector3(0.22f, 0.22f, 0.22f), customerClothes);
        customer.Parcel.gameObject.SetActive(false);
        Transform shadow = customer.Root.Find("Contact shadow");
        if (HasTell(state, CustomerTell.WrongShadow))
            shadow.localPosition = Vector3.Scale(shadow.localPosition, new Vector3(-2.4f, 1f, -2.4f));
        if (!HasTell(state, CustomerTell.NoFootsteps | CustomerTell.FootprintsOnly))
        {
            customer.Steps = customer.Root.gameObject.AddComponent<AudioSource>();
            customer.Steps.spatialBlend = 1f;
            customer.Steps.volume = 0.27f;
            customer.Steps.maxDistance = 7f;
        }
        customers.Add(customer);
    }

    private static bool HasTell(NightCustomerState state, CustomerTell tells) => (state.Tells & tells) != 0;

    private static void StartEjectionPursuit(Customer customer)
    {
        if (customer.Hunting)
            return;

        customer.Hunting = true;
        // New arrivals approach from the sales aisle. A straight line from
        // the threshold can intercept the clerk on the way out with the cat.
        customer.ApproachingThroughAisle = customer.Root.position.z < 2.4f;
    }

    private void UpdateCustomer(Customer customer, float dt)
    {
        if (!customer.State.IsActive || customer == carryingCustomer || State.Phase != NightPhase.Running)
            return;
        Vector3 before = customer.Root.position;
        if (customer.Hunting)
        {
            if (Vector3.Distance(customer.Root.position, clerk.position) <= 0.62f)
            {
                logic.MarkMonsterReachedClerk(customer.State.Id);
            }
            else if (customer.ApproachingThroughAisle)
            {
                if (Move(customer.Root, EntryPursuitAisle, 0.30f, dt))
                    customer.ApproachingThroughAisle = false;
            }
            else
            {
                Move(customer.Root, clerk.position, 0.30f, dt, 0.62f);
            }
        }
        else
        {
            Shop(customer, dt);
            if (customer.State.Kind == CustomerKind.Monster && State.CatLocation != CatLocation.Inside &&
                customer.Root.position.z > 0.65f)
                StartEjectionPursuit(customer);
        }
        customer.Traveled += Vector3.Distance(before, customer.Root.position);
        if (customer.Traveled >= 0.62f)
        {
            customer.Traveled -= 0.62f;
            if (customer.Steps != null)
                customer.Steps.PlayOneShot(footstep);
            if (HasTell(customer.State, CustomerTell.FootprintsOnly))
            {
                GameObject print = GameObject.CreatePrimitive(PrimitiveType.Quad);
                print.name = "Damp footprint";
                print.GetComponent<Collider>().enabled = false;
                Place(print, print.name, transform, before + Vector3.up * 0.013f, new Vector3(0.27f, 0.40f, 1f), footprints);
                print.transform.rotation = Quaternion.Euler(90f, customer.Root.eulerAngles.y, 0f);
                Destroy(print, 3f);
            }
        }

        Vector3 eyeToHead = customer.Head.position - catView.transform.position;
        Vector3 fromClerk = clerk.position + Vector3.up * 1.36f;
        bool scare = !cat.InputSuppressed && eyeToHead.sqrMagnitude < 3.2f &&
            Vector3.Dot(catView.transform.forward, eyeToHead.normalized) > 0.72f &&
            Physics.Linecast(fromClerk, catView.transform.position, out RaycastHit cover) && cover.collider == shelfCover &&
            (!Physics.Linecast(catView.transform.position, customer.Head.position, out RaycastHit viewHit) ||
                viewHit.transform == customer.Root);
        if (logic.TryTriggerJumpScare(customer.State.Id, scare))
        {
            customer.Scare = currentTime + 0.56f;
            AudioSource.PlayClipAtPoint(neckSound, customer.Head.position, 0.19f);
        }
        customer.Head.localRotation = currentTime < customer.Scare ? Quaternion.Euler(0f, 170f, 0f) : Quaternion.identity;
    }

    private void Shop(Customer customer, float dt)
    {
        NightCustomerState state = customer.State;
        Transform actor = customer.Root;
        switch (state.Stage)
        {
            case ShoppingStage.Entering:
                if (Move(actor, EastAisle, 2.5f, dt))
                    Advance(customer);
                break;
            case ShoppingStage.BrowsingShelf:
                if (Move(actor, ShelfCustomer, 2f, dt))
                {
                    actor.rotation = Quaternion.LookRotation(Vector3.forward);
                    if ((customer.Hold += dt) >= 1.3f)
                    {
                        if (state.ShelfItemDecreases)
                            stock.Find(item => item.activeSelf)?.SetActive(false);
                        customer.Parcel.gameObject.SetActive(true);
                        Advance(customer);
                    }
                }
                break;
            case ShoppingStage.TakingItem:
                if ((customer.Hold += dt) >= 0.55f)
                    Advance(customer);
                break;
            case ShoppingStage.AtRegister:
                int queueIndex = 0;
                foreach (Customer visitor in customers)
                {
                    if (visitor == customer)
                        break;
                    if (visitor.State.Stage == ShoppingStage.AtRegister && !visitor.Hunting)
                        queueIndex++;
                }
                Vector3 queuePosition = RegisterQueue + Vector3.right * Mathf.Min(queueIndex, 3) * 0.82f;
                if (Move(actor, queuePosition, 2.5f, dt) && queueIndex == 0 &&
                    Vector3.Distance(clerk.position, ClerkPosition) < 0.23f &&
                    (customer.Hold += dt) >= (state.Kind == CustomerKind.Monster ? 7f : 1.55f))
                {
                    if (state.Kind == CustomerKind.Monster)
                        customer.Hunting = true;
                    else
                        Advance(customer);
                }
                break;
            case ShoppingStage.Leaving:
                if (Move(actor, Front, 2.5f, dt))
                {
                    Advance(customer);
                    actor.gameObject.SetActive(false);
                }
                break;
        }
    }

    private void Advance(Customer customer)
    {
        customer.Hold = 0f;
        logic.AdvanceShoppingStage(customer.State.Id);
    }

    private void CarryCat(float dt)
    {
        if (!held)
        {
            Vector3 player = cat.transform.position;
            player.y = 0f;
            if (!Move(carrier, player, 4f, dt, 0.56f))
                return;
            held = true;
            body.enabled = false;
            carryArms = new GameObject("Arms holding the cat");
            carryArms.transform.SetParent(carrier, false);
            Material sleeves = carrier.Find("Coat").GetComponent<Renderer>().sharedMaterial;
            Shape(PrimitiveType.Cube, "Left sleeve", carryArms.transform,
                new Vector3(-0.22f, 0.87f, 0.39f), new Vector3(0.14f, 0.14f, 0.58f), sleeves);
            Shape(PrimitiveType.Cube, "Right sleeve", carryArms.transform,
                new Vector3(0.22f, 0.87f, 0.39f), new Vector3(0.14f, 0.14f, 0.58f), sleeves);
        }

        Vector3 exit = Front + Vector3.back * 0.7f;
        bool arrived = Move(carrier, exit, 3f, dt);
        // Ease into the lifted pose and follow the carrier instead of moving to the exit in one step.
        Vector3 arms = carrier.position + carrier.forward * 0.39f + Vector3.up * 0.83f;
        if (arrived)
            releasePending = true;
        if (releasePending)
            arms.y = 0.02f;
        cat.transform.position = Vector3.MoveTowards(cat.transform.position, arms, 5f * dt);
        cat.PointView(carrier.forward + Vector3.down * 0.16f);
        if (!releasePending || Vector3.Distance(cat.transform.position, arms) > 0.02f)
            return;

        body.enabled = true;
        cat.InputSuppressed = false;
        frontGate.SetActive(true);
        if (carryingCustomer != null)
        {
            while (carryingCustomer.State.IsActive)
                Advance(carryingCustomer);
            carryingCustomer.Root.gameObject.SetActive(false);
        }
        carrier = null;
        carryingCustomer = null;
        Destroy(carryArms);
        held = false;
        releasePending = false;
    }

    // Both dividers have a clear passage on the right/left respectively.
    private bool Move(Transform actor, Vector3 destination, float speed, float dt, float stop = 0.025f)
    {
        Vector3 at = actor.position;
        if (Vector3.Distance(at, destination) <= stop)
            return true;
        Vector3 goal = destination.z < -0.25f && at.z > 0.35f && Mathf.Abs(at.x) > 0.15f
            ? new Vector3(0f, 0f, 0.45f)
            : destination;
        goal = Waypoint(at, goal, -3.35f, -0.25f, 4.95f, 6.05f, 0.18f);
        goal = Waypoint(at, goal, -4.02f, -1.98f, 1.55f, 2.83f, -1.65f);
        goal = Waypoint(at, goal, 1.98f, 5.3f, 8.28f, 8.92f, 1.75f);
        Vector3 direction = goal - at;
        if (direction.sqrMagnitude > 0.0001f)
            actor.rotation = Quaternion.LookRotation(direction);
        actor.position = Vector3.MoveTowards(at, goal, speed * dt);
        return false;
    }

    private static Vector3 Waypoint(Vector3 at, Vector3 to, float left, float right, float near, float far, float bypass)
    {
        if (Mathf.Max(at.z, to.z) <= near || Mathf.Min(at.z, to.z) >= far)
            return to;
        float dz = to.z - at.z;
        float start = Mathf.Abs(dz) < 0.001f ? 0f : Mathf.Clamp01((near - at.z) / dz);
        float end = Mathf.Abs(dz) < 0.001f ? 1f : Mathf.Clamp01((far - at.z) / dz);
        float x0 = Mathf.Lerp(at.x, to.x, start);
        float x1 = Mathf.Lerp(at.x, to.x, end);
        if (Mathf.Max(x0, x1) < left || Mathf.Min(x0, x1) > right)
            return to;
        if (at.z <= near + 0.015f && Mathf.Abs(at.x - bypass) > 0.025f)
            return new Vector3(bypass, 0f, Mathf.Min(at.z, near));
        if (at.z >= far - 0.015f && Mathf.Abs(at.x - bypass) > 0.025f)
            return new Vector3(bypass, 0f, Mathf.Max(at.z, far));
        float edge = to.z <= near ? near - 0.04f : to.z >= far ? far + 0.04f : to.z;
        return new Vector3(bypass, 0f, edge);
    }

    private void OnGUI()
    {
        if (logic == null || messages == null)
            return;
        int row = State.Phase == NightPhase.Cleared ? 4 : State.Phase == NightPhase.Failed ? 5 :
            State.CatLocation != CatLocation.Inside ? (carrier != null ? 3 : 2) : 1;
        float width = Mathf.Min(650f, Screen.width * 0.94f);
        float height = width * 56f / 760f;
        GUI.DrawTextureWithTexCoords(new Rect((Screen.width-width)/2f, Screen.height-height-20f, width, height),
            messages, new Rect(0f, (8-row)/9f, 1f, 1f/9f));
        if (row == 3 && State.LastEjectionReason == EjectionReason.AngryCustomer)
            DrawReaction(8);
        else if (row == 3 && State.LastEjectionReason == EjectionReason.ClerkGaugeFull)
            DrawReaction(6);
        else if (currentTime < feedbackUntil && lastMagic.Perception != ClerkPerception.None)
            DrawReaction(lastMagic.Perception == ClerkPerception.Direct ? 6 : 7);

        int minutes = Mathf.Clamp(Mathf.FloorToInt(State.ElapsedSeconds / State.NightDurationSeconds * 360f), 0, 360);
        GUI.Box(new Rect(18f, 18f, 176f, 63f), $"{minutes / 60:00}:{minutes % 60:00}     XP {State.Experience}");
        GUI.Label(new Rect(26f, 41f, 160f, 22f), $"ALERT  {Mathf.CeilToInt(State.AlertGauge)}%");
        GUI.color = new Color(0.92f, 0.64f, 0.27f);
        GUI.DrawTexture(new Rect(26f, 64f, 160f * State.AlertGauge / NightFlowLogic.AlertGaugeMax, 9f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width/2f-5f, Screen.height/2f-12f, 14f, 24f), "+");
    }

    private void DrawReaction(int row)
    {
        float width = Mathf.Min(330f, Screen.width * 0.8f);
        float height = width * 56f / 760f;
        GUI.DrawTextureWithTexCoords(new Rect((Screen.width-width)/2f, Screen.height*0.20f, width, height),
            messages, new Rect(0f, (8-row)/9f, 1f, 1f/9f));
    }

    private static AudioClip MakeSound(string name, float length, float pitch)
    {
        const int rate = 22050;
        var data = new float[(int)(rate * length)];
        var random = new System.Random(218);
        float filtered = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            filtered = 0.68f * filtered + 0.32f * ((float)random.NextDouble() * 2f - 1f);
            float envelope = Mathf.Min(1f, t / 0.007f) * Mathf.Pow(1f - t / length, 2.8f);
            data[i] = envelope * (0.33f * filtered + 0.23f * Mathf.Sin(2f * Mathf.PI * pitch * t));
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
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
            stock.Add(Box("Shelf carton", new(-2.82f + 0.39f * i, 1.51f, 5.48f), new(0.23f, 0.22f, 0.35f), customer));

        frontGate = new GameObject("Closed front gate");
        frontGate.transform.SetParent(transform);
        Box("Gate stop", new(0f, 0.26f, 0f), new(1.98f, 0.52f, 0.15f), fixture, frontGate.transform);
        Box("Gate rail", new(0f, 1.1f, 0f), new(1.98f, 0.12f, 0.15f), fixture, frontGate.transform);
        frontGate.SetActive(false);

        clerk = Person("Clerk", ClerkPosition, uniform, skin, eyes, shadow, out _);
        customerClothes = customer;
        customerSkin = skin;
        customerEyes = eyes;
        contactShadow = shadow;
        Box("Back room partition", new(3.5f, 1.4f, 8.6f), new(2.6f, 2.8f, 0.20f), wall);
        clerkTool = Shape(PrimitiveType.Cube, "Work tool", clerk, new(0.33f, 0.8f, 0.30f),
            new(0.09f, 0.55f, 0.09f), customer);
        checkoutLamp = AddLamp(new(0f, 2.6f, 2.5f), 10f, 2.0f);
        magicLight = AddLamp(Vector3.zero, 1.7f, 0f);
        magicLight.color = new Color(0.53f, 0.76f, 1f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.43f);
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

    private Light AddLamp(Vector3 position, float range, float intensity)
    {
        var light = new GameObject("Store light").AddComponent<Light>();
        light.transform.SetParent(transform, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.range = range;
        light.intensity = intensity;
        return light;
    }

    private void OnDestroy()
    {
        foreach (Material material in materials)
            Destroy(material);
        if (footstep != null)
            Destroy(footstep);
        if (neckSound != null)
            Destroy(neckSound);
    }
}
