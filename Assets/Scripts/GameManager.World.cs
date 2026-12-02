using System.Collections.Generic;
using NutriRun.Core;
using UnityEngine;

/// <summary>Partie « route » du GameManager : aliments, collisions, microbes, ligne d'arrivée et halo du bouclier.</summary>
public partial class GameManager
{
    const float ItemOffsetY = -0.45f;   // les aliments sont à hauteur des jambes
    const float CatchWindow = 0.6f;
    const float SpawnAhead = 17f;
    const float FirstRow = 20f;

    static readonly Color Gold = new Color(1f, 0.84f, 0.25f);
    static readonly Color HillColor = new Color(1f, 0.75f, 0.35f);
    static readonly Color CrashColor = new Color(1f, 0.42f, 0.42f);
    static readonly Color GoodColor = new Color(0.5f, 0.95f, 0.45f);
    static readonly Color WaterColor = new Color(0.55f, 0.82f, 1f);
    static readonly Color JunkColor = new Color(1f, 0.68f, 0.25f);

    private readonly List<MovingSprites> items = new List<MovingSprites>();
    private SpriteRenderer halo;
    private GameObject finishLine;
    private float runOn;   // distance parcourue après la ligne d'arrivée

    public IReadOnlyList<MovingSprites> Items { get { return items; } }

    /// <summary>Distance affichée à l'écran : celle de la partie, plus la course après l'arrivée.</summary>
    float ScrollDistance { get { return Run.Distance + runOn; } }

    void ClearRoad()
    {
        foreach (MovingSprites item in items) if (item != null) item.Owner.Release(item);
        items.Clear();
        microbes.ReleaseAll();
    }

    void SpawnRows()
    {
        while (nextRow <= Run.Distance + SpawnAhead && nextRow < zone.Length - 4f)
        {
            foreach (PlannedFood planned in planner.NextRow(nextRow, Run.Distance, Run.Time, Run.SlowestSpeedTo(nextRow))) SpawnFood(planned.Food, planned.Lane, nextRow);
            nextRow += Config.RowSpacing;
        }
    }

    /// <summary>Pose un aliment sur la route à la distance donnée.</summary>
    public MovingSprites SpawnFood(FoodInfo food, int lane, float distance)
    {
        bool healthy = food.Kind == FoodKind.Balanced || food.Kind == FoodKind.Water;
        Generator generator = healthy ? goodGenerator : badGenerator;
        Sprite sprite = generator.SpriteFor(food.Id);
        if (sprite == null)
        {
            generator = healthy ? badGenerator : goodGenerator;
            sprite = generator.SpriteFor(food.Id);
        }
        if (sprite == null)
        {
            Debug.LogError("Image manquante pour l'aliment " + food.Id);
            return null;
        }

        Vector3 position = new Vector3(PlayerX + distance - ScrollDistance, player.laneY[lane] + ItemOffsetY, 0f);
        MovingSprites item = generator.Spawn(food, sprite, position, lane, distance);
        items.Add(item);
        return item;
    }

    void MoveItems()
    {
        float scroll = ScrollDistance;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            MovingSprites item = items[i];
            float ahead = item.Distance - scroll;
            Vector3 p = item.transform.position;
            p.x = PlayerX + ahead;
            item.transform.position = p;

            bool caught = !ended && item.Lane == player.Lane && Mathf.Abs(ahead) <= CatchWindow;
            if (caught) Eat(item.Food);
            if (caught || ahead < -8f)
            {
                item.Owner.Release(item);
                items.RemoveAt(i);
            }
        }
    }

    public void Eat(FoodInfo food)
    {
        if (ended) return;
        bool streak = Run.Eat(food);
        FactTopic fact = Run.NewFact;
        FloatFor(food);

        if (streak)
        {
            hud.Say(DrLila.Streak, 3.5f, 2);
            hud.Announce("Série réussie !", Gold);
            sfx.Play(Sfx.Streak);
        }
        else if (food.Kind == FoodKind.Balanced) sfx.Play(Sfx.Good);
        else if (food.Kind == FoodKind.Water) sfx.Play(Sfx.Water);
        else sfx.Play(Sfx.Junk);
        if (food.Kind == FoodKind.Trap) hud.Say(DrLila.Trap);
        if (fact != FactTopic.None) hud.SayLater("Le saviez-vous ? " + FoodFacts.Text(fact), 5f);
        hud.Refresh(Run);
    }

    // texte flottant « +8 » à l'impact : vert (équilibré), bleu (eau), orange (malbouffe)
    void FloatFor(FoodInfo food)
    {
        Color color = food.Kind == FoodKind.Balanced ? GoodColor : food.Kind == FoodKind.Water ? WaterColor : JunkColor;
        hud.FloatText("+" + Mathf.RoundToInt(food.Immediate), color, NoaHead());
    }

    Vector3 NoaHead()
    {
        return player.transform.position + new Vector3(0.6f, 1.1f, 0f);
    }

    void SpawnWave()
    {
        MicrobeWave wave = microbes.Spawn(player.laneY[0]);
        if (wave == null) return;
        hud.Announce("Vague de microbes !", new Color(1f, 0.5f, 0.55f), 1.6f);
        sfx.Play(Sfx.Wave);
    }

    /// <summary>Appelé par la vague quand elle atteint Noa ; renvoie true si le bouclier la repousse.</summary>
    public bool OnWaveReached()
    {
        if (ended) return false;
        bool blocked = Run.ResolveWave();
        if (blocked)
        {
            hud.Announce("Bouclier : vague repoussée", new Color(0.55f, 0.8f, 1f), 1.8f);
            sfx.Play(Sfx.Shield);
        }
        else
        {
            hud.Flash(new Color(1f, 0.1f, 0.1f, 0.4f));
            hud.FloatText("−" + Mathf.RoundToInt(Config.WaveDamage), CrashColor, NoaHead());
            hud.Say(DrLila.WaveHit);
        }
        hud.Refresh(Run);
        if (Run.State != RunState.Playing) Finish();
        return blocked;
    }

    // --- halo du bouclier, autour de Noa ---

    void BuildShieldHalo()
    {
        var go = new GameObject("HaloBouclier");
        go.transform.SetParent(player.transform, false);
        go.transform.localScale = Vector3.one * 2.8f;
        halo = go.AddComponent<SpriteRenderer>();
        halo.sprite = glowSprite;
        halo.color = new Color(0.4f, 0.7f, 1f, 0.28f);
        halo.sortingOrder = 14;
        halo.enabled = false;
    }

    void UpdateHalo()
    {
        bool shielded = Run.Shielded;
        if (halo.enabled != shielded) halo.enabled = shielded;
    }

    // --- ligne d'arrivée : un drapeau par voie, à la distance de fin de zone ---

    void BuildFinishLine()
    {
        finishLine = new GameObject("LigneArrivee");
        for (int lane = 0; lane < player.laneY.Length; lane++)
        {
            var flag = new GameObject("Drapeau" + lane);
            flag.transform.SetParent(finishLine.transform, false);
            flag.transform.localPosition = new Vector3(0f, player.laneY[lane] + 0.3f, 0f);
            flag.transform.localScale = Vector3.one * 1.6f;
            SpriteRenderer renderer = flag.AddComponent<SpriteRenderer>();
            renderer.sprite = finishFlagSprite;
            renderer.sortingOrder = 5;
        }
        finishLine.SetActive(false);
    }

    void MoveFinishLine()
    {
        float ahead = zone.Length - ScrollDistance;
        bool visible = ahead < 14f && ahead > -14f;
        if (finishLine.activeSelf != visible) finishLine.SetActive(visible);
        if (visible) finishLine.transform.position = new Vector3(PlayerX + ahead, 0f, 0f);
    }

    // après l'arrivée, Noa continue de courir jusqu'à l'écran de fin
    void RunOn(float dt)
    {
        runOn += Config.BaseSpeed * dt;
        MoveItems();
        MoveFinishLine();
        if (Time.unscaledTime >= endScreenAt) ShowEndScreen();
    }
}
