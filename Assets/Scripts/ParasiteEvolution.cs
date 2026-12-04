using UnityEngine;

// The Parasite evolves! (Transform.cs)
//
// Every monster you infect gives you evolution points, and so does every
// monster your minions beat. Get enough and you grow into something bigger
// and scarier:
//
//   1. Parasite Larva    (start)  a little slug - climbs walls, 6 minions
//   2. Parasite Stalker  (10)     grows legs and spikes - faster, infects
//                                 from further away, 8 minions
//   3. Brood Mother      (30)     big, with glowing egg sacs - minions hit
//                                 harder, the infection spreads twice as
//                                 often, 10 minions
//   4. HIVE QUEEN        (60)     huge, with wings and a crown - she flies,
//                                 and one punch infects EVERY monster
//                                 nearby. 12 minions
//
// Your evolution is remembered, even after you turn back into yourself.
public partial class PlayerLook
{
    static readonly string[] StageNames = { "Parasite Larva", "Parasite Stalker", "Brood Mother", "HIVE QUEEN" };
    static readonly int[] StageNeeds = { 0, 10, 30, 60 };
    static readonly string[] StagePowers =
    {
        "",
        "You grew legs and spikes! Faster, and you can infect monsters from further away. 8 minions now!",
        "You're a BROOD MOTHER! Your minions hit harder, and the infection spreads twice as often. 10 minions now!",
        "You're the HIVE QUEEN! Hold Space to fly, and one punch infects EVERY monster nearby. 12 minions now!",
    };
    const string PointsKey = "parasite-evolution";

    private static bool evolvePending;

    public static int EvolvePoints { get { return PlayerPrefs.GetInt(PointsKey, 0); } }

    public static int ParasiteStage
    {
        get
        {
            int points = EvolvePoints, stage = 0;
            for (int i = 0; i < StageNeeds.Length; i++) if (points >= StageNeeds[i]) stage = i;
            return stage;
        }
    }

    public static string StageName { get { return StageNames[ParasiteStage]; } }

    public static string EvolveProgress
    {
        get
        {
            int stage = ParasiteStage;
            if (stage >= StageNeeds.Length - 1) return "Fully evolved!  (" + EvolvePoints + " evolution points)";
            return "Evolves into " + StageNames[stage + 1] + ": " + EvolvePoints + " / " + StageNeeds[stage + 1] + " points  (infect monsters, and let your minions win fights)";
        }
    }

    // --- What each stage can do ---

    public static int MostMinions { get { return 6 + ParasiteStage * 2; } }
    public static float InfectReach { get { return ParasiteStage >= 1 ? 6f : 3.5f; } }
    public static int MinionPower { get { return ParasiteStage >= 2 ? 3 : 2; } }
    public static float SpreadChance { get { return ParasiteStage >= 2 ? 0.5f : 0.25f; } }
    static bool QueenFlies { get { return Current == Form.Parasite && ParasiteStage >= 3; } }

    public static void GainEvolution(int points)
    {
        if (points <= 0) return;
        int before = ParasiteStage;
        PlayerPrefs.SetInt(PointsKey, EvolvePoints + points);
        if (ParasiteStage > before) evolvePending = true;
    }

    // The Hive Queen's punch: every monster near the one you hit gets infected too
    public static int InfectionWave(Vector3 at)
    {
        if (ParasiteStage < 3) return 0;
        int took = 0;
        foreach (Monster m in Monster.All.ToArray())
        {
            if (Monster.Minions >= MostMinions) break;
            if (m == null || !m.Infectable || Vector3.Distance(m.transform.position, at) > 6f) continue;
            m.Infect();
            took++;
        }
        return took;
    }

    // Grow into the next stage, right in front of everyone
    void Evolve()
    {
        evolvePending = false;
        if (disguise != null) Destroy(disguise);
        disguise = BuildSecretBody(Form.Parasite);
        disguise.transform.SetParent(transform, false);
        ShowModel(thirdPerson);

        Villager.SparkleBurst(transform.position + Vector3.up, 30);
        Sounds.Boom(transform.position);
        Sounds.Monster("slime", transform.position);
        PortalTraveller.Announce("YOU EVOLVED into the " + StageName + "! " + StagePowers[ParasiteStage]);
    }

    // The parasite's body, bigger and scarier at every stage
    void ParasiteBody(GameObject root, Transform body)
    {
        int stage = ParasiteStage;
        Color green = stage >= 3 ? new Color(0.55f, 0.95f, 0.3f) : new Color(0.45f, 0.85f, 0.25f);
        Material skin = Glowy(green, 0.3f + stage * 0.15f), dark = Plain(new Color(0.15f, 0.3f, 0.1f)),
                 eye = Glowy(new Color(1f, 0.2f, 0.2f), 1.5f), bone = Plain(new Color(0.85f, 0.85f, 0.7f));

        // The wriggly slug body (the larva is just this)
        for (int i = 0; i < 4; i++)
            Piece(body, new Vector3(0f, 0.15f + (i == 0 ? 0.04f : 0f), 0.3f - i * 0.22f), new Vector3(0.34f - i * 0.05f, 0.26f - i * 0.03f, 0.24f), i % 2 == 0 ? skin : dark);
        int eyes = 3 + stage * 2;
        for (int i = 0; i < eyes; i++) Piece(body, new Vector3((i - (eyes - 1) / 2f) * 0.05f, 0.3f + (i % 2) * 0.04f, 0.42f), new Vector3(0.04f, 0.04f, 0.02f), eye);
        Piece(body, new Vector3(-0.1f, 0.42f, 0.38f), new Vector3(0.03f, 0.22f, 0.03f), skin);   // feelers
        Piece(body, new Vector3(0.1f, 0.42f, 0.38f), new Vector3(0.03f, 0.22f, 0.03f), skin);
        Piece(body, new Vector3(-0.1f, 0.54f, 0.38f), new Vector3(0.06f, 0.06f, 0.06f), eye);
        Piece(body, new Vector3(0.1f, 0.54f, 0.38f), new Vector3(0.06f, 0.06f, 0.06f), eye);

        // Stalker: little legs and spikes down its back
        if (stage >= 1)
        {
            for (int i = 0; i < 3; i++)
                for (int side = -1; side <= 1; side += 2)
                    Piece(body, new Vector3(side * 0.22f, 0.05f, 0.25f - i * 0.22f), new Vector3(0.12f, 0.04f, 0.04f), dark);
            for (int i = 0; i < 4; i++)
                Piece(body, new Vector3(0f, 0.32f - i * 0.02f, 0.25f - i * 0.22f), new Vector3(0.04f, 0.12f, 0.04f), bone);
        }

        // Brood Mother: glowing egg sacs on her back, and pincers
        if (stage >= 2)
        {
            Material egg = Glowy(new Color(0.85f, 1f, 0.4f), 1.2f);
            Piece(body, new Vector3(-0.1f, 0.34f, -0.25f), new Vector3(0.12f, 0.12f, 0.12f), egg);
            Piece(body, new Vector3(0.1f, 0.36f, -0.35f), new Vector3(0.12f, 0.12f, 0.12f), egg);
            Piece(body, new Vector3(0f, 0.33f, -0.45f), new Vector3(0.1f, 0.1f, 0.1f), egg);
            Piece(body, new Vector3(-0.12f, 0.15f, 0.5f), new Vector3(0.04f, 0.04f, 0.16f), bone);
            Piece(body, new Vector3(0.12f, 0.15f, 0.5f), new Vector3(0.04f, 0.04f, 0.16f), bone);
        }

        // Hive Queen: buzzing wings and a crown
        if (stage >= 3)
        {
            Material wing = Glowy(new Color(0.6f, 1f, 0.8f), 0.8f), crown = Glowy(new Color(1f, 0.85f, 0.2f), 1.2f);
            Piece(body, new Vector3(-0.35f, 0.4f, 0f), new Vector3(0.45f, 0.02f, 0.25f), wing);
            Piece(body, new Vector3(0.35f, 0.4f, 0f), new Vector3(0.45f, 0.02f, 0.25f), wing);
            Piece(body, new Vector3(-0.3f, 0.38f, -0.25f), new Vector3(0.35f, 0.02f, 0.18f), wing);
            Piece(body, new Vector3(0.3f, 0.38f, -0.25f), new Vector3(0.35f, 0.02f, 0.18f), wing);
            Piece(body, new Vector3(0f, 0.45f, 0.32f), new Vector3(0.2f, 0.04f, 0.12f), crown);
            for (int i = -1; i <= 1; i++) Piece(body, new Vector3(i * 0.07f, 0.5f, 0.32f), new Vector3(0.03f, 0.07f, 0.03f), crown);
        }

        // Bigger at every stage
        body.localScale = Vector3.one * (1f + stage * 0.35f);
        Glow(root, green, 4f + stage * 2f);
    }
}
