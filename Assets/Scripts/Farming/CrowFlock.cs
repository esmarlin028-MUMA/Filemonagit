using System.Collections.Generic;
using UnityEngine;
using Phase = CrowRaid.Phase;

[DisallowMultipleComponent]
public sealed class CrowFlock : MonoBehaviour
{
    private const float ScareRadius = 2.25f;

    private sealed class Crow
    {
        internal Vector2Int cell;
        internal int version;
        internal Vector2 perch, departure, exit;
        internal SpriteRenderer bird, shadow;
    }

    private readonly Crow[] flock = { new(), new(), new() };
    private readonly List<Vector2Int> crops = new();
    private readonly CrowRaid raid = new(new System.Random());
    private GardenPlots plots;
    private BoxCollider2D playerFeet;
    private GameManager game;
    private CountrysideMap map;
    private GameObject group;
    private CrowArt art;

    internal void Initialize(GardenPlots plots, BoxCollider2D playerFeet, GameManager game, CountrysideMap map)
    {
        this.plots = plots;
        this.playerFeet = playerFeet;
        this.game = game;
        this.map = map;
    }

    internal bool Occupies(Vector2Int cell)
    {
        if (raid.State != Phase.Stealing && raid.State != Phase.Descending) return false;
        foreach (var crow in flock)
            if (crow.cell == cell) return true;
        return false;
    }

    private void LateUpdate()
    {
        if (!game || !playerFeet || game.HasEnded || game.Clock.IsStopped)
        {
            if (group) ResetEvent();
            return;
        }
        if (CharacterMenu.BlocksGameplay) return;
        // Dentro de la casa sigue pasando el tiempo de la huerta. No mostrar
        // en la habitación una bandada que se haya creado después de entrar.
        if (group && group.activeSelf == map.InsideHouse) group.SetActive(!map.InsideHouse);

        Phase previous = raid.State;
        if (raid.Step(Time.deltaTime, group && Nearby()))
        {
            // La casilla puede haber cambiado durante el vuelo o el picoteo.
            // Cosechar una vez también invalida cualquier objetivo compartido.
            foreach (var crow in flock)
                if (plots.CropVersion(crow.cell) == crow.version)
                    plots.Harvest(crow.cell);
        }

        if (raid.State == Phase.Waiting)
        {
            ClearBirds();
            return;
        }
        if (previous == Phase.Waiting)
        {
            plots.CollectCrops(crops);
            if (crops.Count == 0)
            {
                raid.Clear();
                return;
            }
            Spawn();
            Draw();
            if (!Nearby()) return;
            raid.Step(0, true);
        }
        if (raid.State == Phase.Fleeing && previous != Phase.Fleeing)
            foreach (var crow in flock)
                crow.departure = crow.bird.transform.position;
        Draw();
    }

    private bool Nearby()
    {
        Vector2 player = playerFeet.bounds.center;
        foreach (var crow in flock)
            if ((player - crow.perch).sqrMagnitude <= ScareRadius * ScareRadius ||
                (player - (Vector2)crow.bird.transform.position).sqrMagnitude <= ScareRadius * ScareRadius)
                return true;
        return false;
    }

    private void Spawn()
    {
        // Un cultivo al azar y los dos vecinos más cercanos mantienen unida
        // a la bandada. Con menos de tres plantas se reparten los posaderos.
        Vector2Int center = crops[Random.Range(0, crops.Count)];
        crops.Sort((a, b) => (a - center).sqrMagnitude.CompareTo((b - center).sqrMagnitude));
        group = new GameObject("Bandada de cuervos");
        group.transform.SetParent(transform, false);
        group.SetActive(!map.InsideHouse);
        art ??= new CrowArt();
        for (int i = 0; i < flock.Length; i++)
        {
            Crow crow = flock[i];
            crow.cell = crops[i % crops.Count];
            crow.version = plots.CropVersion(crow.cell);
            crow.perch = (Vector2)crow.cell + new Vector2(.5f, .28f);
            if (crops.Count == 1)
                crow.perch += new Vector2((i - 1) * .55f, i == 1 ? .28f : 0);
            else if (crops.Count == 2 && i != 1)
                crow.perch += Vector2.up * ((i - 1) * .23f);

            float edge = crow.perch.x < CountrysideMap.Width * .5f ? -2f : CountrysideMap.Width + 2f;
            crow.exit = i == 1
                ? new Vector2(crow.perch.x + 3, CountrysideMap.Height + 2f)
                : new Vector2(edge, crow.perch.y + (i - 1) * 8);
            crow.bird = AddRenderer("Cuervo");
            crow.shadow = AddRenderer("Sombra");
            crow.shadow.sprite = art.Shadow;
            crow.shadow.sortingOrder = CountrysideMap.Depth(crow.cell.y) - 1;
        }
    }

    private SpriteRenderer AddRenderer(string label)
    {
        var child = new GameObject(label, typeof(SpriteRenderer));
        child.transform.SetParent(group.transform, false);
        return child.GetComponent<SpriteRenderer>();
    }

    private void Draw()
    {
        float elapsed = (float)raid.Elapsed;
        for (int i = 0; i < flock.Length; i++)
        {
            Crow crow = flock[i];
            bool stealing = raid.State == Phase.Stealing;
            bool leaving = raid.State == Phase.Fleeing;
            var view = crow.bird;
            view.sprite = art.Frame(stealing, elapsed + i * .08f);
            view.sortingOrder = stealing ? CountrysideMap.Depth(crow.cell.y) : 2200 + i;
            crow.shadow.enabled = !leaving;
            if (leaving)
            {
                float t = elapsed / (float)CrowRaid.Flight;
                view.flipX = crow.exit.x < crow.departure.x;
                view.transform.position = Vector2.Lerp(crow.departure, crow.exit, t * t)
                    + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 3f);
            }
            else
            {
                float t = stealing ? 0f : 1f - elapsed / (float)CrowRaid.Descent;
                Vector2 ground = crow.perch + new Vector2(-3.5f - i * .5f, 1.7f) * t;
                crow.shadow.transform.position = ground;
                crow.shadow.transform.localScale = Vector3.one * (1f - .65f * t);
                view.flipX = stealing && i == 2;
                view.transform.position = ground + Vector2.up * (5f * t);
            }
        }
    }

    private void ClearBirds()
    {
        if (!group) return;
        Destroy(group);
        group = null;
        foreach (var crow in flock)
            crow.bird = crow.shadow = null;
    }

    internal void ResetEvent()
    {
        raid.Reset();
        ClearBirds();
    }

    private void OnDisable() => ResetEvent();
    private void OnDestroy() => art?.Dispose();
}
