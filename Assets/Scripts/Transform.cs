using UnityEngine;

// The Transform mod (turn it on in the Mods screen - press O). Then press T
// to turn into a creature, and T again for the next one. Each has a power:
//
//   Zombie:      monsters think you're one of them, and leave you alone
//   Spider:      walk into a wall and you climb right up it
//   Slime:       boing! You bounce everywhere, and jump super high
//   Owl:         fly! Hold Space to go up, let go to glide
//   Iron Golem:  huge and super strong - your punches hit four times as hard
//                (but you're a bit slower)
//   Penguin:     a super fast swimmer
//   Mimic:       stand still and you look just like a block - nothing can see you!
//
//   Skeleton:     with nothing in your hand (or arrows), click to shoot arrows - free!
//   Ghost:        float about, and monsters can't see you
//   Fire Imp:     fire and lava can't hurt you
//   Stone Golem:  smash any block in one go
//   Yeti:         water turns to ice under your feet - walk across the sea!
//   Cat:          always land on your feet - falling never hurts
//   Dog:          fetch! Dropped things come flying to you from far away
//   Cow:          munch, munch - you never get hungry
//   Pig:          a happy pig heals all by itself
//   Sheep:        so fluffy that hits only do half as much
//   Parrot:       fly, extra fast
//   Star Guardian: fly, and glow so you light up the dark
//
// And some you'll never meet anywhere in the world - you can only BE them:
//   Parasite:     punch a monster to infect it - it glows green and fights
//                 on your side! (up to six at once). Infected monsters are
//                 extra tough, can spread the infection to other monsters,
//                 and give you a heart back when they beat one. You climb
//                 walls, and Z calls all your minions back to you.
//   Phoenix:      fly, fire can't hurt you, and if you're knocked out you
//                 rise again from the flames (once a minute)
//   Kraken:       breathe under water, and swim super fast
//   Shadow:       monsters can't see you, and you're extra fast at night
//   Void Walker:  with nothing in your hand, click to teleport to wherever
//                 you're looking
//   Crystal Beast: covered in crystal spikes - any monster that hits you
//                 gets hurt twice as badly
// ...and each of those has a special move on Z (see SecretMoves.cs)
//
// Shift+T goes back to the one before.
// Press V to see yourself (it switches by itself the first time). Keep
// pressing T to go all the way round, back to being you.
public partial class PlayerLook
{
    public enum Form { You, Zombie, Spider, Slime, Owl, IronGolem, Penguin, Mimic,
                       Skeleton, Ghost, FireImp, StoneGolem, Yeti, Cat, Dog, Cow, Pig, Sheep, Parrot, StarGuardian,
                       Parasite, Phoenix, Kraken, Shadow, VoidWalker, CrystalBeast }

    static readonly string[] FormNames = { "yourself", "a Zombie", "a Spider", "a Slime", "an Owl", "an Iron Golem", "a Penguin", "a Mimic",
                                           "a Skeleton", "a Ghost", "a Fire Imp", "the Stone Golem", "the Yeti", "a Cat", "a Dog", "a Cow",
                                           "a Pig", "a Sheep", "a Parrot", "a Star Guardian",
                                           "a PARASITE", "a PHOENIX", "a KRAKEN", "a SHADOW", "a VOID WALKER", "a CRYSTAL BEAST" };
    static readonly string[] FormPowers =
    {
        "",
        "Monsters think you're one of them - they leave you alone!",
        "Walk into a wall to climb straight up it!",
        "Boing! You bounce everywhere, and jump super high.",
        "Hold Space to fly up, let go to glide down.",
        "You're HUGE! Your punches hit four times as hard.",
        "Swim super fast!",
        "Stand still and you look just like a block - nothing can see you!",
        "With nothing in your hand, click to shoot arrows - free!",
        "Float about - and monsters can't see you!",
        "Fire and lava can't hurt you!",
        "SMASH! Any block breaks in one go.",
        "Water turns to ice under your feet - walk across the sea!",
        "You always land on your feet - falling never hurts.",
        "Fetch! Dropped things come flying to you from far away.",
        "Munch munch - you never get hungry.",
        "A happy pig heals all by itself.",
        "So fluffy that hits only do half as much!",
        "Fly - extra fast!",
        "Fly, and glow so you light up the dark!",
        "Punch a monster to infect it - it fights on YOUR side! Climb walls, and press Z to call your minions.",
        "Fly, fire can't hurt you, and you rise again from the flames! Z: FIRE BURST.",
        "Breathe and heal under water, and swim super fast! Z: INK CLOUD.",
        "Monsters can't see you, you see in the dark, and you're fast at night! Z: SHADOW STRIKE.",
        "Click with an empty hand to teleport - and falling never hurts! Z: BLACK HOLE.",
        "Crystal spikes hurt monsters that hit you, and your punches hit 3x as hard! Z: CRYSTAL SHIELD.",
    };

    // The ones you can only ever BE (they're not in the world anywhere)
    static bool OnlyYou(Form form) { return form >= Form.Parasite; }

    public static Form Current { get; private set; }
    private static bool standingStill;

    private GameObject disguise;

    // --- What each form can do (used by the player, monsters and punches) ---

    public static bool MonstersIgnoreYou { get { return Current == Form.Zombie || Current == Form.Ghost || Current == Form.Shadow || (Current == Form.Mimic && standingStill); } }
    public static bool FormFlies { get { return QueenFlies || Current == Form.Owl || Current == Form.Ghost || Current == Form.Parrot || Current == Form.StarGuardian || Current == Form.Phoenix; } }
    public static bool FormInfects { get { return Current == Form.Parasite; } }
    public static bool BreathesWater { get { return Current == Form.Kraken; } }
    public static bool FormBlinks { get { return Current == Form.VoidWalker; } }
    public static bool Thorns { get { return Current == Form.CrystalBeast; } }

    // The phoenix: rise again from the flames (once a minute)
    private static float phoenixReadyAt;
    public static bool RiseAgain()
    {
        if (Current != Form.Phoenix || Time.time < phoenixReadyAt) return false;
        phoenixReadyAt = Time.time + 60f;
        if (BlockInteractor.Me != null)
        {
            Vector3 at = BlockInteractor.Me.transform.position;
            Villager.SparkleBurst(at + Vector3.up, 25);
            Sounds.Boom(at);
        }
        PortalTraveller.Announce("The PHOENIX rises again from the flames! (It can do that once a minute.)");
        return true;
    }
    public static bool FormShoots { get { return Current == Form.Skeleton; } }
    public static bool Fireproof { get { return Current == Form.FireImp || Current == Form.Phoenix; } }
    public static bool FormSmashes { get { return Current == Form.StoneGolem; } }
    public static bool SoftLanding { get { return Current == Form.Cat || Current == Form.VoidWalker; } }
    public static bool FormFetches { get { return Current == Form.Dog; } }
    public static bool NeverHungry { get { return Current == Form.Cow; } }
    public static bool SelfHealing { get { return Current == Form.Pig; } }
    public static bool Fluffy { get { return Current == Form.Sheep; } }
    public static bool FormClimbs { get { return Current == Form.Spider || Current == Form.Parasite; } }
    public static bool FormBounces { get { return Current == Form.Slime; } }
    public static float FormJump { get { return Current == Form.Slime ? 1.7f : 1f; } }
    public static float FormSpeed
    {
        get
        {
            switch (Current)
            {
                case Form.IronGolem: case Form.StoneGolem: return 0.8f;
                case Form.Spider: case Form.Cat: case Form.Dog: return 1.25f;
                case Form.Parrot: return 1.6f;
                case Form.Parasite: return ParasiteStage >= 1 ? 1.5f : 1.3f;
                case Form.Shadow: return DayNight.IsNight ? 1.7f : 1.15f;
                default: return 1f;
            }
        }
    }
    public static float FormSwimming { get { return Current == Form.Penguin || Current == Form.Kraken || Mods.SuperSwimmer ? 3f : 1f; } }
    public static int FormPunch { get { return Current == Form.IronGolem ? 4 : Current == Form.CrystalBeast ? 3 : 1; } }

    void TransformKeys()
    {
        // The mod's been switched off? Back to being you
        if (!Mods.Transform && Current != Form.You) Become(Form.You);

        if (evolvePending && FormInfects) Evolve();

        // Parasite: Z calls all your minions back to you
        if (FormInfects && Input.GetKeyDown(KeyCode.Z))
        {
            int came = Monster.CallMinions(transform.position);
            Sounds.Monster("slime", transform.position);
            PortalTraveller.Announce(came > 0 ? "Come here, minions! (" + came + " came running)" : "You haven't got any minions yet - punch a monster to infect it!");
        }

        SecretMoveKeys();   // the special moves (SecretMoves.cs)

        if (!Input.GetKeyDown(KeyCode.T)) return;
        if (!Mods.Transform)
        {
            PortalTraveller.Announce("Turn on the Transform mod first - press O for the Mods screen.");
            return;
        }
        bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        Become((Form)(((int)Current + (back ? FormNames.Length - 1 : 1)) % FormNames.Length));
    }

    void Become(Form form)
    {
        Current = form;
        if (disguise != null) Destroy(disguise);
        disguise = null;

        BlockWorld world = BlockWorld.Instance;
        if (OnlyYou(form) && world != null)
        {
            disguise = BuildSecretBody(form);
            disguise.transform.SetParent(transform, false);
        }
        else if (form != Form.You && world != null)
        {
            Monster body;
            switch (form)
            {
                case Form.Zombie:    body = Monster.Spawn<Zombie>(world, transform.position); break;
                case Form.Spider:    body = Monster.Spawn<Spider>(world, transform.position); break;
                case Form.Slime:     body = Slime.Make(world, transform.position, 2); break;
                case Form.Owl:       body = Monster.Spawn<Owl>(world, transform.position); break;
                case Form.IronGolem: body = Monster.Spawn<IronGolem>(world, transform.position); break;
                case Form.Penguin:   body = Monster.Spawn<Penguin>(world, transform.position); break;
                case Form.Skeleton:  body = Monster.Spawn<Skeleton>(world, transform.position); break;
                case Form.Ghost:     body = Monster.Spawn<Ghost>(world, transform.position); break;
                case Form.FireImp:   body = Monster.Spawn<FireImp>(world, transform.position); break;
                case Form.StoneGolem: body = Monster.Spawn<Golem>(world, transform.position); break;
                case Form.Yeti:      body = Monster.Spawn<Yeti>(world, transform.position); break;
                case Form.Cat:       body = Monster.Spawn<Cat>(world, transform.position); break;
                case Form.Dog:       body = Monster.Spawn<Dog>(world, transform.position); break;
                case Form.Cow:       body = Monster.Spawn<Cow>(world, transform.position); break;
                case Form.Pig:       body = Monster.Spawn<Pig>(world, transform.position); break;
                case Form.Sheep:     body = Monster.Spawn<Sheep>(world, transform.position); break;
                case Form.Parrot:    body = Monster.Spawn<Parrot>(world, transform.position); break;
                case Form.StarGuardian: body = Monster.Spawn<StarGuardian>(world, transform.position); break;
                default:             body = Monster.Spawn<Mimic>(world, transform.position); break;
            }
            // Just the body - no brain! It goes wherever you go.
            body.enabled = false;
            disguise = body.gameObject;
            disguise.name = "You (in disguise)";
            disguise.transform.SetParent(transform, false);
            disguise.transform.localPosition = Vector3.zero;
            disguise.transform.localRotation = Quaternion.identity;

            // A Star Guardian glows
            if (form == Form.StarGuardian)
            {
                Light glow = disguise.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(0.8f, 0.92f, 1f);
                glow.range = 14f;
                glow.intensity = 2f;
            }
        }

        Villager.SparkleBurst(transform.position + Vector3.up, 12);
        Sounds.Whoosh(transform.position);
        if (form == Form.You) PortalTraveller.Announce("You're back to being yourself!");
        else
        {
            PortalTraveller.Announce("You turned into " + FormNames[(int)form] + "! " + FormPowers[(int)form] + "  (T for the next one)");
            if (!thirdPerson) SwitchView();   // so you can see what you look like
        }
        ShowModel(thirdPerson);
    }

    void ShowDisguise(bool show)
    {
        if (disguise == null) return;
        foreach (Renderer part in disguise.GetComponentsInChildren<Renderer>()) part.enabled = show;
    }

    // Every frame: a little waddle, and noticing if you're standing still
    void MoveDisguise(float speed)
    {
        standingStill = speed < 0.2f;
        if (Current == Form.Yeti || Mods.IceWalker) FreezeUnderfoot();
        if (Current == Form.Pig) PigHealing();
        if (disguise == null || disguise.transform.childCount == 0) return;
        Transform body = disguise.transform.GetChild(0);
        if (Current == Form.Mimic)
        {
            // A mimic sits square on the ground, like a block
            disguise.transform.rotation = Quaternion.identity;
            body.localRotation = Quaternion.Euler(0f, 0f, speed > 0.2f ? Mathf.Sin(Time.time * 18f) * 6f : 0f);
            return;
        }
        disguise.transform.localRotation = Quaternion.identity;
        float waddle = speed > 0.3f ? Mathf.Sin(Time.time * 12f) : 0f;
        body.localRotation = Quaternion.Euler(0f, 0f, waddle * 6f);
        body.localPosition = new Vector3(0f, Mathf.Abs(waddle) * 0.06f, 0f);
    }

    // --- The bodies of the creatures that only you can be ---

    GameObject BuildSecretBody(Form form)
    {
        GameObject root = new GameObject("You (in disguise)");
        Transform body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);

        switch (form)
        {
            case Form.Parasite: ParasiteBody(root, body); break;   // (ParasiteEvolution.cs)
            case Form.Phoenix:
            {
                // A blazing bird of fire, with long wings and a flaming tail
                Material flame = Glowy(new Color(1f, 0.45f, 0.1f), 1.5f), gold = Glowy(new Color(1f, 0.85f, 0.2f), 1.2f), red = Glowy(new Color(0.9f, 0.15f, 0.1f), 1f);
                Piece(body, new Vector3(0f, 1.1f, 0f), new Vector3(0.35f, 0.4f, 0.55f), flame);
                Piece(body, new Vector3(0f, 1.45f, 0.3f), new Vector3(0.25f, 0.25f, 0.25f), gold);
                Piece(body, new Vector3(0f, 1.42f, 0.47f), new Vector3(0.08f, 0.06f, 0.12f), red);   // beak
                Piece(body, new Vector3(0f, 1.62f, 0.22f), new Vector3(0.05f, 0.18f, 0.05f), red);   // crest
                Piece(body, new Vector3(-0.7f, 1.2f, 0f), new Vector3(1.1f, 0.06f, 0.4f), red);      // wings
                Piece(body, new Vector3(0.7f, 1.2f, 0f), new Vector3(1.1f, 0.06f, 0.4f), red);
                Piece(body, new Vector3(-1.1f, 1.22f, -0.05f), new Vector3(0.4f, 0.05f, 0.3f), gold);
                Piece(body, new Vector3(1.1f, 1.22f, -0.05f), new Vector3(0.4f, 0.05f, 0.3f), gold);
                for (int i = 0; i < 3; i++) Piece(body, new Vector3((i - 1) * 0.12f, 1f - i * 0.05f, -0.55f - i * 0.1f), new Vector3(0.08f, 0.04f, 0.6f), i == 1 ? gold : flame);   // tail
                Glow(root, new Color(1f, 0.6f, 0.2f), 10f);
                break;
            }
            case Form.Kraken:
            {
                // A big purple octopus, with eight wiggly arms
                Material skin = Plain(new Color(0.55f, 0.25f, 0.7f)), spots = Plain(new Color(0.8f, 0.5f, 0.9f)), eye = Glowy(new Color(1f, 0.9f, 0.2f), 1f);
                Piece(body, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 0.8f, 0.8f), skin);
                Piece(body, new Vector3(0f, 1.6f, -0.05f), new Vector3(0.6f, 0.2f, 0.6f), skin);
                Piece(body, new Vector3(0.2f, 1.35f, 0.15f), new Vector3(0.12f, 0.12f, 0.6f), spots);
                Piece(body, new Vector3(-0.2f, 1.2f, 0.401f), new Vector3(0.18f, 0.12f, 0.02f), eye);
                Piece(body, new Vector3(0.2f, 1.2f, 0.401f), new Vector3(0.18f, 0.12f, 0.02f), eye);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    Piece(body, new Vector3(Mathf.Cos(a) * 0.45f, 0.45f, Mathf.Sin(a) * 0.45f), new Vector3(0.14f, 0.9f, 0.14f), i % 2 == 0 ? skin : spots);
                }
                break;
            }
            case Form.Shadow:
            {
                // A dark, smoky shape - only its glowing eyes really show
                Material smoke = BlockWorld.MakeSeeThrough(new Color(0.05f, 0.03f, 0.1f, 0.75f)), eye = Glowy(new Color(0.7f, 0.3f, 1f), 2f);
                Piece(body, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 1.3f, 0.4f), smoke);
                Piece(body, new Vector3(0f, 1.75f, 0f), new Vector3(0.4f, 0.4f, 0.4f), smoke);
                Piece(body, new Vector3(0f, 0.25f, 0f), new Vector3(0.75f, 0.4f, 0.6f), smoke);
                Piece(body, new Vector3(-0.09f, 1.78f, 0.201f), new Vector3(0.08f, 0.04f, 0.01f), eye);
                Piece(body, new Vector3(0.09f, 1.78f, 0.201f), new Vector3(0.08f, 0.04f, 0.01f), eye);
                break;
            }
            case Form.VoidWalker:
            {
                // Very tall and thin, black and purple, with long arms
                Material black = Plain(new Color(0.06f, 0.04f, 0.1f)), purple = Glowy(new Color(0.6f, 0.2f, 1f), 1.2f);
                Piece(body, new Vector3(0f, 1.6f, 0f), new Vector3(0.36f, 0.8f, 0.22f), black);
                Piece(body, new Vector3(-0.12f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f), black);
                Piece(body, new Vector3(0.12f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f), black);
                Piece(body, new Vector3(-0.26f, 1.3f, 0f), new Vector3(0.1f, 1.2f, 0.1f), black);
                Piece(body, new Vector3(0.26f, 1.3f, 0f), new Vector3(0.1f, 1.2f, 0.1f), black);
                Piece(body, new Vector3(0f, 2.2f, 0f), new Vector3(0.36f, 0.36f, 0.36f), black);
                Piece(body, new Vector3(0f, 2.2f, 0.181f), new Vector3(0.28f, 0.06f, 0.01f), purple);   // a glowing visor
                Piece(body, new Vector3(0f, 1.65f, 0.111f), new Vector3(0.12f, 0.12f, 0.01f), purple);
                Glow(root, new Color(0.6f, 0.2f, 1f), 4f);
                break;
            }
            default:
            {
                // The Crystal Beast: a chunky four-legged creature covered in crystal spikes
                Material stone = Plain(new Color(0.35f, 0.38f, 0.45f)), crystal = Glowy(new Color(0.45f, 0.95f, 1f), 1f), pink = Glowy(new Color(1f, 0.5f, 0.9f), 1f);
                Piece(body, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.6f, 1.2f), stone);
                Piece(body, new Vector3(0f, 0.95f, 0.75f), new Vector3(0.5f, 0.45f, 0.45f), stone);
                Piece(body, new Vector3(-0.12f, 1.02f, 0.98f), new Vector3(0.08f, 0.06f, 0.02f), pink);
                Piece(body, new Vector3(0.12f, 1.02f, 0.98f), new Vector3(0.08f, 0.06f, 0.02f), pink);
                foreach (Vector2 leg in new[] { new Vector2(-0.3f, 0.45f), new Vector2(0.3f, 0.45f), new Vector2(-0.3f, -0.45f), new Vector2(0.3f, -0.45f) })
                    Piece(body, new Vector3(leg.x, 0.25f, leg.y), new Vector3(0.22f, 0.5f, 0.22f), stone);
                for (int i = 0; i < 7; i++)   // spikes along its back
                    Piece(body, new Vector3((i % 2 == 0 ? -0.15f : 0.15f), 1.15f + (i % 3) * 0.05f, 0.5f - i * 0.16f), new Vector3(0.14f, 0.35f + (i % 3) * 0.08f, 0.14f), i % 3 == 1 ? pink : crystal);
                Glow(root, new Color(0.5f, 0.9f, 1f), 4f);
                break;
            }
        }
        return root;
    }

    static void Piece(Transform parent, Vector3 at, Vector3 size, Material look)
    {
        GameObject part = new GameObject("Part");
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        part.AddComponent<MeshFilter>().sharedMesh = BlockWorld.Instance.CubeMesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = look;
    }

    static Material Plain(Color colour) { return BlockWorld.MakeMaterial(colour); }

    static Material Glowy(Color colour, float glow)
    {
        Material look = BlockWorld.MakeMaterial(colour);
        look.EnableKeyword("_EMISSION");
        look.SetColor("_EmissionColor", colour * glow);
        return look;
    }

    static void Glow(GameObject on, Color colour, float range)
    {
        Light light = on.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = colour;
        light.range = range;
        light.intensity = 1.5f;
    }

    // The Void Walker: whoosh - you're wherever you were looking
    public static bool VoidBlink(Transform me, Camera eyes)
    {
        BlockWorld world = BlockWorld.Instance;
        if (world == null || eyes == null) return false;
        Vector3 from = eyes.transform.position, way = eyes.transform.forward;
        for (float d = 1f; d < 30f; d += 0.25f)
        {
            Vector3Int cell = Vector3Int.RoundToInt(from + way * d);
            byte type = world.GetBlock(cell.x, cell.y, cell.z);
            if (type == BlockWorld.Air || type == BlockWorld.Water || BlockWorld.IsFlower(type)) continue;

            // Stand on top of whatever we hit (if there's room)
            Vector3Int spot = cell + Vector3Int.up;
            for (int up = 0; up < 4 && world.GetBlock(spot.x, spot.y, spot.z) != BlockWorld.Air; up++) spot += Vector3Int.up;
            if (world.GetBlock(spot.x, spot.y + 1, spot.z) != BlockWorld.Air) return false;
            Villager.SparkleBurst(me.position + Vector3.up, 12);
            me.GetComponent<FirstPersonPlayer>().Teleport(new Vector3(spot.x, spot.y - 0.5f, spot.z));
            Villager.SparkleBurst(me.position + Vector3.up, 12);
            Sounds.Whoosh(me.position);
            return true;
        }
        PortalTraveller.Announce("Look at the ground or a wall to teleport there.");
        return false;
    }

    // The Yeti: the water all round your feet freezes solid
    void FreezeUnderfoot()
    {
        BlockWorld world = BlockWorld.Instance;
        if (world == null) return;
        Vector3 feet = transform.position;
        int y = Mathf.RoundToInt(feet.y - 0.6f);
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int x = Mathf.RoundToInt(feet.x) + dx, z = Mathf.RoundToInt(feet.z) + dz;
                if (world.GetBlock(x, y, z) == BlockWorld.Water && world.GetBlock(x, y + 1, z) == BlockWorld.Air)
                    world.SetBlock(x, y, z, BlockWorld.Ice);
            }
    }

    // A happy pig heals a heart every few seconds
    private float pigHeal;
    void PigHealing()
    {
        if (PlayerHealth.Instance == null || BlockInteractor.InventoryOpen) return;
        pigHeal -= Time.deltaTime;
        if (pigHeal > 0f) return;
        pigHeal = 3f;
        PlayerHealth.Instance.Heal(1);
    }

    void OnDisable()
    {
        Current = Form.You;
        standingStill = false;
    }
}
