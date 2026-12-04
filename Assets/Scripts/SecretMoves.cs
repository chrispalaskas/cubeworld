using UnityEngine;

// Special moves for the creatures only you can be (Transform.cs). Press Z!
// (The Parasite's Z calls its minions - see ParasiteEvolution.cs.)
//
//   Phoenix:       FIRE BURST - a ring of flames burns every monster nearby.
//                  Your flames heal you a little in the sunshine.
//   Kraken:        INK CLOUD - squirt ink, and every monster nearby is stuck,
//                  can't see a thing. You heal while you're in the water.
//   Shadow:        SHADOW STRIKE - vanish, and pop up behind the nearest
//                  monster with a huge hit. You can see in the dark.
//   Void Walker:   BLACK HOLE - pulls every monster nearby in and squashes
//                  them. Falling never hurts you.
//   Crystal Beast: CRYSTAL SHIELD - nothing can hurt you for a few seconds.
//                  Your punches hit three times as hard.
public partial class PlayerLook
{
    static readonly float[] MoveWait = { 8f, 10f, 6f, 12f, 20f };   // seconds between goes
    static readonly string[] MoveNames = { "Fire Burst", "Ink Cloud", "Shadow Strike", "Black Hole", "Crystal Shield" };

    private static float moveReadyAt, shieldUntil, krakenHeal;

    // Bonus powers, used elsewhere
    public static bool Shielded { get { return Time.time < shieldUntil; } }
    public static bool SeesInDark { get { return Current == Form.Shadow; } }

    static bool HasMove { get { return Current >= Form.Phoenix; } }
    static int MoveIndex { get { return (int)Current - (int)Form.Phoenix; } }

    public static string MoveStatus
    {
        get
        {
            if (!HasMove) return "";
            float wait = moveReadyAt - Time.time;
            string status = wait > 0f ? "recharging... " + Mathf.CeilToInt(wait) : "READY!";
            if (Shielded) status = "SHIELD UP! " + Mathf.CeilToInt(shieldUntil - Time.time);
            return "Z: " + MoveNames[MoveIndex] + " - " + status;
        }
    }

    // Every frame, while you're one of them
    void SecretMoveKeys()
    {
        if (Current == Form.Kraken) KrakenHealing();
        if (Current == Form.Phoenix && DayNight.Instance != null && !DayNight.IsNight && PlayerHealth.Instance != null)
        {
            krakenHeal -= Time.deltaTime;   // the phoenix's flames heal it in the sunshine
            if (krakenHeal <= 0f) { krakenHeal = 4f; PlayerHealth.Instance.Heal(1); }
        }

        if (!HasMove || !Input.GetKeyDown(KeyCode.Z)) return;
        if (Time.time < moveReadyAt)
        {
            PortalTraveller.Announce(MoveNames[MoveIndex] + " isn't ready yet - " + Mathf.CeilToInt(moveReadyAt - Time.time) + " more seconds.");
            return;
        }
        moveReadyAt = Time.time + MoveWait[MoveIndex];
        Vector3 me = transform.position;

        switch (Current)
        {
            case Form.Phoenix:
            {
                int burnt = 0;
                foreach (Monster m in Nearby(me, 7f)) { m.Hit(5, me); burnt++; }
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    Villager.SparkleBurst(me + new Vector3(Mathf.Cos(a) * 3f, 0.6f, Mathf.Sin(a) * 3f), 3);
                }
                Sounds.Boom(me);
                PortalTraveller.Announce("FIRE BURST!" + (burnt > 0 ? " " + burnt + " monsters got scorched!" : ""));
                break;
            }
            case Form.Kraken:
            {
                int stuck = 0;
                foreach (Monster m in Nearby(me, 9f)) { m.FreezeFor(5f); stuck++; }
                Villager.SparkleBurst(me + Vector3.up, 25);
                Sounds.Monster("slime", me);
                PortalTraveller.Announce("INK CLOUD!" + (stuck > 0 ? " " + stuck + " monsters can't see a thing!" : ""));
                break;
            }
            case Form.Shadow:
            {
                Monster target = null;
                float best = 20f;
                foreach (Monster m in Nearby(me, 20f))
                {
                    float d = Vector3.Distance(m.transform.position, me);
                    if (d < best) { best = d; target = m; }
                }
                if (target == null)
                {
                    moveReadyAt = Time.time;   // no go used up
                    PortalTraveller.Announce("There are no monsters close enough to strike.");
                    return;
                }
                Vector3 behind = target.transform.position - target.transform.forward * 1.5f;
                Villager.SparkleBurst(me + Vector3.up, 10);
                GetComponent<FirstPersonPlayer>().Teleport(new Vector3(behind.x, target.transform.position.y, behind.z));
                transform.rotation = Quaternion.LookRotation(Flat(target.transform.position - transform.position));
                target.Hit(8, transform.position);
                Sounds.Thwack(target.transform.position);
                Sounds.Whoosh(transform.position);
                PortalTraveller.Announce("SHADOW STRIKE! You appeared behind the " + target.name + "!");
                break;
            }
            case Form.VoidWalker:
                gameObject.AddComponent<BlackHole>();
                Sounds.Whoosh(me);
                PortalTraveller.Announce("BLACK HOLE! Everything nearby gets sucked in!");
                break;
            case Form.CrystalBeast:
                shieldUntil = Time.time + 6f;
                Villager.SparkleBurst(me + Vector3.up, 20);
                Sounds.Pop(me);
                PortalTraveller.Announce("CRYSTAL SHIELD! Nothing can hurt you for 6 seconds!");
                break;
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.01f ? Vector3.forward : v; }

    // The monsters near you (not friends, not your minions, not your own disguise)
    static System.Collections.Generic.List<Monster> Nearby(Vector3 at, float range)
    {
        var found = new System.Collections.Generic.List<Monster>();
        foreach (Monster m in Monster.All)
            if (m != null && m.enabled && m.Hostile && !m.Infected && Vector3.Distance(m.transform.position, at) < range) found.Add(m);
        return found;
    }

    // The kraken heals in the water
    void KrakenHealing()
    {
        if (PlayerHealth.Instance == null || BlockWorld.Instance == null) return;
        Vector3Int cell = Vector3Int.RoundToInt(transform.position + Vector3.up * 0.5f);
        if (BlockWorld.Instance.GetBlock(cell.x, cell.y, cell.z) != BlockWorld.Water) return;
        krakenHeal -= Time.deltaTime;
        if (krakenHeal > 0f) return;
        krakenHeal = 2f;
        PlayerHealth.Instance.Heal(1);
    }
}

// The Void Walker's black hole: for a few seconds, monsters nearby get pulled
// in to where you are, and squashed
public class BlackHole : MonoBehaviour
{
    private float ends, nextSquash;
    private GameObject ball;

    void Start()
    {
        ends = Time.time + 3f;
        ball = new GameObject("Black Hole");
        ball.transform.position = transform.position + transform.forward * 3f + Vector3.up;
        ball.AddComponent<MeshFilter>().sharedMesh = BlockWorld.Instance.CubeMesh;
        ball.AddComponent<MeshRenderer>().sharedMaterial = BlockWorld.MakeMaterial(new Color(0.08f, 0f, 0.15f));
        Light glow = ball.AddComponent<Light>();
        glow.color = new Color(0.6f, 0.2f, 1f);
        glow.range = 8f;
        glow.intensity = 2f;
    }

    void Update()
    {
        if (ball == null) { Destroy(this); return; }
        Vector3 centre = ball.transform.position;
        ball.transform.Rotate(200f * Time.deltaTime, 300f * Time.deltaTime, 0f);
        ball.transform.localScale = Vector3.one * (0.8f + Mathf.Sin(Time.time * 10f) * 0.2f);

        bool squash = Time.time > nextSquash;
        if (squash) nextSquash = Time.time + 0.5f;
        foreach (Monster m in Monster.All.ToArray())   // (a copy - squashed slimes split into more)
        {
            if (m == null || !m.enabled || !m.Hostile || m.Infected) continue;
            Vector3 to = centre - m.transform.position;
            if (to.magnitude > 10f) continue;
            m.transform.position += new Vector3(to.x, 0f, to.z) * Mathf.Min(1f, 3f * Time.deltaTime);
            if (squash && to.magnitude < 2.5f) m.Hit(2, centre);
        }
        if (squash) Villager.SparkleBurst(centre, 4);

        if (Time.time > ends)
        {
            Villager.SparkleBurst(centre, 15);
            Sounds.Boom(centre);
            Destroy(ball);
            Destroy(this);
        }
    }

    void OnDestroy()
    {
        if (ball != null) Destroy(ball);
    }
}
