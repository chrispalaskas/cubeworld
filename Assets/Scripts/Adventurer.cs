using System.Collections.Generic;
using UnityEngine;

// Other people! Adventurers wander about the home world, just like you.
//
// They carry a pickaxe and a sword. When there are no monsters about they go
// mining: they dig into rock they can see and look for iron, gold and diamonds
// (they keep away from buildings - only stone, ore and trees out in the wild,
// and never near the village). When a monster comes close they draw
// their sword and fight it - so they're good to have around at night!
//
// Right-click one (with anything in your hand) to say hello - they'll give you
// everything they've mined so far.
//
// A few are always around somewhere near you (see AdventurerCamp below).
public class Adventurer : Monster
{
    static readonly string[] Names = { "Sam", "Alex", "Robin", "Jo", "Max", "Kit", "Riley", "Ash", "Charlie", "Jamie",
                                       "Sky", "Rowan", "Finn", "Zara", "Leo", "Mia", "Theo", "Ivy", "Noah", "Ruby" };
    static readonly Color[] Shirts = { new Color(0.25f, 0.5f, 0.95f), new Color(0.9f, 0.2f, 0.2f), new Color(0.25f, 0.75f, 0.3f),
                                       new Color(1f, 0.8f, 0.2f), new Color(0.6f, 0.3f, 0.85f), new Color(0.95f, 0.5f, 0.15f) };
    static readonly Color[] Skins = { new Color(1f, 0.86f, 0.72f), new Color(0.87f, 0.68f, 0.5f), new Color(0.6f, 0.42f, 0.28f), new Color(0.4f, 0.27f, 0.18f) };
    static readonly Color[] Hairs = { new Color(0.15f, 0.1f, 0.05f), new Color(0.55f, 0.35f, 0.15f), new Color(0.95f, 0.8f, 0.4f), new Color(0.75f, 0.25f, 0.1f), new Color(0.1f, 0.1f, 0.1f) };

    public string Person { get; private set; }

    private Transform leftArm, rightArm, leftLeg, rightLeg, pick, sword;
    private Monster foe;
    private Vector3Int? digging;
    private float digTimer, swingTimer, swing, lookTimer, hurtTimer, chatTimer;
    private readonly Dictionary<byte, int> bag = new Dictionary<byte, int>();
    private int beaten;
    private float giveUpAt;

    protected override string Called { get { return Person ?? "adventurer"; } }
    protected override int MostHealth { get { return 40; } }
    protected override float WalkSpeed { get { return 1.6f; } }
    protected override float ChaseSpeed { get { return 3.4f; } }
    protected override bool FearsStar { get { return false; } }
    public override bool Hostile { get { return false; } }   // on your side
    public override float AimHeight { get { return 1f; } }

    // --- Where to go: a monster to fight, or a block to dig ---

    protected override bool AnimalGoal(ref Vector3 goal, ref float speed)
    {
        if (foe != null) { goal = foe.transform.position; speed = ChaseSpeed; return true; }
        if (digging.HasValue)
        {
            Vector3 at = digging.Value;
            if (FlatDistance(at) < 2.2f) { goal = transform.position; speed = 0f; return true; }   // close enough - stand and dig
            goal = at;
            speed = WalkSpeed;
            return true;
        }
        return false;   // just wander about
    }

    float FlatDistance(Vector3 at) { return new Vector2(at.x - transform.position.x, at.z - transform.position.z).magnitude; }

    protected override void Think()
    {
        swingTimer -= Time.deltaTime;
        lookTimer -= Time.deltaTime;
        chatTimer -= Time.deltaTime;

        if (foe != null && (!foe.Hostile || foe.Infected || Vector3.Distance(foe.transform.position, transform.position) > 18f)) foe = null;
        if (foe == null && lookTimer <= 0f) LookForMonster();

        if (foe != null)
        {
            digging = null;
            Fight();
            return;
        }

        if (!digging.HasValue && lookTimer <= 0f) LookForBlock();
        if (lookTimer <= 0f) lookTimer = 1.5f;
        if (digging.HasValue) Dig();
    }

    void LookForMonster()
    {
        float best = 13f;
        foreach (Monster m in All)
        {
            if (m == null || !m.enabled || !m.Hostile || m.Infected) continue;
            float d = Vector3.Distance(m.transform.position, transform.position);
            if (d < best) { best = d; foe = m; }
        }
        if (foe != null) Say("A " + foe.name + "! I'll get it!");
    }

    void Fight()
    {
        Vector3 to = foe.transform.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 10f * Time.deltaTime);

        if (to.magnitude < 1.9f && swingTimer <= 0f)
        {
            swingTimer = 0.8f;
            swing = 1f;
            Monster target = foe;
            target.Hit(5, transform.position);
            Sounds.Thwack(transform.position);
            if (target.Beaten)
            {
                beaten++;
                if (Random.value < 0.4f) Say(Cheers[Random.Range(0, Cheers.Length)]);
                foe = null;
            }
        }

        // Monsters don't like being fought - they bite back a bit
        hurtTimer -= Time.deltaTime;
        if (foe != null && to.magnitude < 1.5f && hurtTimer <= 0f)
        {
            hurtTimer = 1.5f;
            Hit(2, foe.transform.position);
        }
    }

    static readonly string[] Cheers = { "Got it!", "Take that!", "One less monster!", "Ha! Too easy.", "Phew!", "Did you see that?" };

    // Somewhere to dig: ore first, then trees, then plain stone - only out in the wild
    void LookForBlock()
    {
        if (world == null) return;
        Vector3 me = transform.position;
        Vector3 village;
        if (Structures.Spot("village", out village) && Vector3.Distance(new Vector3(me.x, village.y, me.z), village) < 30f) return;
        if (PlayerNear(me, 3f)) return;   // (don't dig right next to you)

        int bx = Mathf.RoundToInt(me.x), by = Mathf.RoundToInt(me.y), bz = Mathf.RoundToInt(me.z);
        int bestScore = 0;
        Vector3Int best = Vector3Int.zero;
        for (int dx = -6; dx <= 6; dx++)
            for (int dz = -6; dz <= 6; dz++)
                for (int dy = -1; dy <= 2; dy++)
                {
                    int x = bx + dx, y = by + dy, z = bz + dz;
                    if (dy == -1 && dx == 0 && dz == 0) continue;   // not the block under its feet
                    int score = Worth(world.GetBlock(x, y, z), x, y, z);
                    if (score == 0 || !OutInTheOpen(x, y, z)) continue;
                    if (world.GetBlock(x, y, z) != BlockWorld.Wood && !InTheRock(x, y, z)) continue;
                    score = score * 10 - Mathf.Abs(dx) - Mathf.Abs(dz) + Random.Range(0, 4);
                    if (score > bestScore) { bestScore = score; best = new Vector3Int(x, y, z); }
                }
        if (bestScore > 0 && !BuildingNearby(best)) { digging = best; digTimer = 1.6f; giveUpAt = Time.time + 12f; }
    }

    // Planks, glass, bricks, lamps... anything that isn't natural means somebody's built here
    bool BuildingNearby(Vector3Int at)
    {
        for (int dx = -8; dx <= 8; dx++)
            for (int dz = -8; dz <= 8; dz++)
                for (int dy = -5; dy <= 8; dy++)
                {
                    byte type = world.GetBlock(at.x + dx, at.y + dy, at.z + dz);
                    if (type != BlockWorld.Air && type != BlockWorld.Water && type != BlockWorld.Lava && Worth(type, at.x + dx, at.y + dy, at.z + dz) == 0 &&
                        !Structures.IsNaturalBlock(type)) return true;
                }
        return false;
    }

    // Set into the ground or a hillside, with rock or earth on nearly every side (a wall has two bare sides)
    bool InTheRock(int x, int y, int z)
    {
        int bare = 0;
        foreach (Vector3Int side in Sides)
            if (world.GetBlock(x + side.x, y + side.y, z + side.z) == BlockWorld.Air) bare++;
        return bare <= 1;
    }
    static readonly Vector3Int[] Sides = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

    int Worth(byte type, int x, int y, int z)
    {
        if (type == BlockWorld.Diamond) return 6;
        if (type == BlockWorld.Gold) return 5;
        if (type == BlockWorld.Crystal) return 5;
        if (type == BlockWorld.Iron) return 4;
        if (type == BlockWorld.Wood && LeavesAbove(x, y, z)) return 2;   // a tree, not a house
        if (type == BlockWorld.Stone) return 1;
        return 0;
    }

    bool LeavesAbove(int x, int y, int z)
    {
        for (int up = 1; up < 10; up++)
        {
            byte above = world.GetBlock(x, y + up, z);
            if (above == BlockWorld.Leaves) return true;
            if (above != BlockWorld.Wood) return false;
        }
        return false;
    }

    // Only blocks it can actually see - with air next to them
    bool OutInTheOpen(int x, int y, int z)
    {
        return world.GetBlock(x + 1, y, z) == BlockWorld.Air || world.GetBlock(x - 1, y, z) == BlockWorld.Air ||
               world.GetBlock(x, y + 1, z) == BlockWorld.Air || world.GetBlock(x, y, z + 1) == BlockWorld.Air ||
               world.GetBlock(x, y, z - 1) == BlockWorld.Air;
    }

    static bool PlayerNear(Vector3 at, float range)
    {
        return BlockInteractor.Me != null && Vector3.Distance(BlockInteractor.Me.transform.position, at) < range;
    }

    void Dig()
    {
        Vector3Int at = digging.Value;
        byte type = world.GetBlock(at.x, at.y, at.z);
        if (Worth(type, at.x, at.y, at.z) == 0 || FlatDistance(at) > 9f || Time.time > giveUpAt) { digging = null; return; }   // (gone, or can't get to it)
        if (FlatDistance(at) > 2.4f) return;   // still walking there

        Vector3 to = (Vector3)at - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 8f * Time.deltaTime);
        if (swingTimer <= 0f) { swingTimer = 0.45f; swing = 1f; Sounds.Thwack((Vector3)at); }

        digTimer -= Time.deltaTime;
        if (digTimer > 0f) return;

        world.SetBlock(at.x, at.y, at.z, BlockWorld.Air);
        Villager.SparkleBurst((Vector3)at, 4);
        byte item = type == BlockWorld.Stone ? BlockWorld.Cobblestone : type;
        int had;
        bag.TryGetValue(item, out had);
        bag[item] = had + 1;
        if (type == BlockWorld.Diamond) Say("DIAMONDS! Wow!");
        else if (type == BlockWorld.Gold && Random.value < 0.5f) Say("Ooh, gold!");
        digging = null;
        lookTimer = 0f;
    }

    void Say(string words)
    {
        if (chatTimer > 0f || !PlayerNear(transform.position, 16f)) return;
        chatTimer = 6f;
        PortalTraveller.Announce(Person + ": \"" + words + "\"");
    }

    // --- Saying hello: they hand over what they've mined ---

    public override bool Interact(byte holding)
    {
        if (bag.Count == 0)
        {
            PortalTraveller.Announce(Person + ": \"Hi! I haven't found anything yet - I'll keep digging!\"" + (beaten > 0 ? " (beaten " + beaten + " monsters)" : ""));
            return true;
        }
        int total = 0;
        foreach (var thing in bag)
        {
            ItemDrop.Spawn(thing.Key, thing.Value, transform.position + Vector3.up + transform.forward * 0.6f);
            total += thing.Value;
        }
        bag.Clear();
        Sounds.Pop(transform.position);
        PortalTraveller.Announce(Person + ": \"Here, have what I found - " + total + " things!\"" + (beaten > 0 ? " (beaten " + beaten + " monsters)" : ""));
        return true;
    }

    protected override void OnHit()
    {
        if (PlayerNear(transform.position, 4f) && foe == null) { chatTimer = 0f; Say("Ow! Hey, I'm on your side!"); }
    }

    protected override void DropLoot()
    {
        foreach (var thing in bag) Drop(thing.Key, thing.Value);
    }

    // --- How they look: a person, with a pickaxe or a sword ---

    protected override void BuildBody()
    {
        Person = Names[Random.Range(0, Names.Length)];
        name = Person;
        Material shirt = BlockWorld.MakeMaterial(Shirts[Random.Range(0, Shirts.Length)]);
        Material skin = BlockWorld.MakeMaterial(Skins[Random.Range(0, Skins.Length)]);
        Material hair = BlockWorld.MakeMaterial(Hairs[Random.Range(0, Hairs.Length)]);
        Material legs = BlockWorld.MakeMaterial(new Color(0.2f, 0.25f, 0.45f));
        Material eye = BlockWorld.MakeMaterial(new Color(0.1f, 0.1f, 0.15f));
        Material stick = BlockWorld.MakeMaterial(new Color(0.5f, 0.35f, 0.2f));
        Material steel = BlockWorld.MakeMaterial(new Color(0.75f, 0.78f, 0.82f));
        Material bagLook = BlockWorld.MakeMaterial(new Color(0.55f, 0.4f, 0.25f));

        Transform model = Model(1f);
        AddPart(model, new Vector3(0f, 1.05f, 0f), new Vector3(0.5f, 0.6f, 0.26f), shirt);
        AddPart(model, new Vector3(0f, 1.05f, -0.19f), new Vector3(0.36f, 0.4f, 0.12f), bagLook);   // a backpack for the loot

        leftLeg = Pivot(model, new Vector3(-0.12f, 0.75f, 0f));
        rightLeg = Pivot(model, new Vector3(0.12f, 0.75f, 0f));
        foreach (Transform leg in new[] { leftLeg, rightLeg })
            AddPart(leg, new Vector3(0f, -0.375f, 0f), new Vector3(0.24f, 0.75f, 0.24f), legs);

        leftArm = Pivot(model, new Vector3(-0.36f, 1.32f, 0f));
        rightArm = Pivot(model, new Vector3(0.36f, 1.32f, 0f));
        foreach (Transform arm in new[] { leftArm, rightArm })
        {
            AddPart(arm, new Vector3(0f, -0.2f, 0f), new Vector3(0.2f, 0.4f, 0.24f), shirt);
            AddPart(arm, new Vector3(0f, -0.5f, 0f), new Vector3(0.18f, 0.2f, 0.2f), skin);
        }

        // A pickaxe for digging, and a sword for fighting (only one shows at a time)
        pick = Pivot(rightArm, new Vector3(0f, -0.58f, 0.05f));
        AddPart(pick, new Vector3(0f, 0f, 0.25f), new Vector3(0.05f, 0.05f, 0.5f), stick);
        AddPart(pick, new Vector3(0f, 0f, 0.5f), new Vector3(0.45f, 0.06f, 0.06f), steel);
        sword = Pivot(rightArm, new Vector3(0f, -0.58f, 0.05f));
        AddPart(sword, new Vector3(0f, 0f, 0.1f), new Vector3(0.06f, 0.06f, 0.2f), stick);
        AddPart(sword, new Vector3(0f, 0f, 0.22f), new Vector3(0.2f, 0.05f, 0.05f), stick);
        AddPart(sword, new Vector3(0f, 0f, 0.55f), new Vector3(0.07f, 0.03f, 0.6f), steel);

        Transform head = Pivot(model, new Vector3(0f, 1.35f, 0f));
        AddPart(head, new Vector3(0f, 0.24f, 0f), new Vector3(0.44f, 0.44f, 0.44f), skin);
        AddPart(head, new Vector3(0f, 0.47f, 0f), new Vector3(0.46f, 0.08f, 0.46f), hair);
        AddPart(head, new Vector3(0f, 0.32f, -0.2f), new Vector3(0.46f, 0.3f, 0.08f), hair);
        AddPart(head, new Vector3(-0.1f, 0.26f, 0.222f), new Vector3(0.07f, 0.07f, 0.01f), eye);
        AddPart(head, new Vector3(0.1f, 0.26f, 0.222f), new Vector3(0.07f, 0.07f, 0.01f), eye);
    }

    protected override void Animate(bool walking)
    {
        walkCycle += walking ? Time.deltaTime * 7f : 0f;
        float step = walking ? Mathf.Sin(walkCycle) * 30f : 0f;
        leftLeg.localRotation = Quaternion.Euler(step, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-step, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-step, 0f, 0f);

        swing = Mathf.Max(0f, swing - Time.deltaTime * 4f);
        rightArm.localRotation = Quaternion.Euler(step - 40f - Mathf.Sin(swing * Mathf.PI) * 80f, 0f, 0f);

        bool fighting = foe != null;
        pick.gameObject.SetActive(!fighting);
        sword.gameObject.SetActive(fighting);
    }
}

// Keeps a few adventurers out and about near you, in the home world
public class AdventurerCamp : MonoBehaviour
{
    const int HowMany = 3;
    const float TooFar = 70f;

    private BlockWorld world;
    private float timer = 8f;

    public static void Begin(BlockWorld world)
    {
        new GameObject("Adventurers").AddComponent<AdventurerCamp>().world = world;
    }

    void Update()
    {
        if (BlockInteractor.Me == null || world == null || BlockInteractor.InventoryOpen) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 10f;

        Vector3 me = BlockInteractor.Me.transform.position;
        int near = 0;
        foreach (Monster m in Monster.All.ToArray())
        {
            if (!(m is Adventurer) || !m.enabled) continue;
            if (Vector3.Distance(m.transform.position, me) > TooFar) Destroy(m.gameObject);
            else near++;
        }
        if (near >= HowMany) return;

        // Walking in from somewhere 20 to 35 blocks away
        for (int tries = 0; tries < 15; tries++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f), far = Random.Range(20f, 35f);
            int x = Mathf.RoundToInt(me.x + Mathf.Cos(angle) * far), z = Mathf.RoundToInt(me.z + Mathf.Sin(angle) * far);
            if (x < 2 || z < 2 || x >= BlockWorld.SizeX - 2 || z >= BlockWorld.SizeZ - 2) continue;
            int top = world.GetSurfaceHeight(x, z);
            if (top <= 0) continue;
            byte ground = world.GetBlock(x, top, z);
            if (ground == BlockWorld.Water || ground == BlockWorld.Lava || ground == BlockWorld.Leaves) continue;
            Monster.Spawn<Adventurer>(world, new Vector3(x, top + 0.5f, z));
            return;
        }
    }
}
