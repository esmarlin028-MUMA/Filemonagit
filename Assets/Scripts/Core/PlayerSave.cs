using System;
using System.IO;
using UnityEngine;

// Una ranura por escena. El prototipo de cocina y la campiña tienen mapas distintos.
public static class PlayerSave
{
    private const int Version = 2;

    [Serializable]
    private sealed class Data
    {
        public int version;
        public string scene;
        public Vector2 position;
        public TimeManager.Month month;
        public int day, hour;
        public double elapsed;
        public int money, debt, health, energy, sanity, anxiety, frustration, suspicion;
        public bool forbiddenActions;
        public int lastHighDebtChapter;
        public GameManager.Progress progress;
        public PlayerInventory.SaveData inventory;
        public FarmKitchenSlice.SaveData slice;

        public bool IsValid(PlayerController2D player, PlayerInventory bag,
            CountrysideMap map, FarmKitchenSlice kitchen)
        {
            int chapter = (int)month;
            return (version == 1 || version == Version) && scene == player.gameObject.scene.name &&
                   Enum.IsDefined(typeof(TimeManager.Month), month) &&
                   day >= 1 && day <= TimeManager.DaysPerMonth &&
                   hour >= TimeManager.StartHour && hour < TimeManager.EndHour &&
                   elapsed >= 0 && elapsed < TimeManager.SecondsPerHour &&
                   money >= 0 && debt >= 0 && lastHighDebtChapter >= 0 && lastHighDebtChapter < chapter &&
                   health > 0 && health <= 100 && energy >= 0 && energy <= 100 &&
                   sanity > 0 && sanity <= 100 && anxiety >= 0 && anxiety <= 100 &&
                   frustration >= 0 && frustration <= 100 && suspicion >= 0 && suspicion < 100 &&
                   (version == 1 || (progress != null && progress.IsValid(chapter, day, health) &&
                       (!progress.sacrificed || forbiddenActions))) &&
                   bag.CanRestore(inventory) &&
                   (map != null ? kitchen == null && map.ContainsPlayer(position) :
                       kitchen != null && kitchen.CanRestore(slice, chapter, position));
        }
    }

    private static string Slot(PlayerController2D player) =>
        Path.Combine(Application.persistentDataPath, $"Filomena-{player.gameObject.scene.name}.json");

    public static bool HasSave(PlayerController2D player) => File.Exists(Slot(player));

    public static bool TrySave(PlayerController2D player, GameManager game, PlayerInventory inventory,
        out string message)
    {
        if (game.HasEnded || game.Clock.IsStopped)
        {
            message = "La historia terminó. Puedes cargar tu partida anterior.";
            return false;
        }

        var stats = game.Stats;
        var clock = game.Clock;
        var endings = game.GetComponent<EndingManager>();
        var slice = UnityEngine.Object.FindFirstObjectByType<FarmKitchenSlice>();
        var map = UnityEngine.Object.FindFirstObjectByType<CountrysideMap>();
        var data = new Data
        {
            version = Version, scene = player.gameObject.scene.name,
            position = player.GetComponent<Rigidbody2D>().position,
            month = clock.CurrentMonth, day = clock.Day, hour = clock.Hour, elapsed = clock.SecondsIntoHour,
            money = game.Money, debt = game.Debt, health = stats.Health, energy = stats.Energy,
            sanity = stats.Sanity, anxiety = stats.Anxiety, frustration = stats.Frustration,
            suspicion = stats.Suspicion, forbiddenActions = endings != null && endings.HasUsedForbiddenActions,
            lastHighDebtChapter = endings != null ? endings.LastHighDebtChapter : 0,
            progress = game.Capture(), inventory = inventory.Capture(), slice = slice != null ? slice.Capture() : null
        };
        if (!data.IsValid(player, inventory, map, slice))
        {
            message = "No se puede guardar aquí.";
            return false;
        }

        try
        {
            // Reemplazar sólo después de terminar la escritura conserva el guardado anterior
            // si el disco se llena o la aplicación se cierra durante la operación.
            string path = Slot(player);
            string temp = path + ".tmp";
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            message = "Partida guardada.";
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                   ex is NotSupportedException || ex is ArgumentException)
        {
            Debug.LogWarning($"No se pudo guardar la partida: {ex.Message}");
            message = "No se pudo guardar. Revisa el espacio y los permisos.";
            return false;
        }
    }

    public static bool TryLoad(PlayerController2D player, GameManager game, PlayerInventory inventory,
        out string message)
    {
        if (!HasSave(player))
        {
            message = "Aún no has guardado una partida.";
            return false;
        }

        Data data;
        try
        {
            data = JsonUtility.FromJson<Data>(File.ReadAllText(Slot(player)));
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            Debug.LogWarning($"No se pudo leer la partida: {ex.Message}");
            message = "No se pudo leer la partida.";
            return false;
        }

        var map = UnityEngine.Object.FindFirstObjectByType<CountrysideMap>();
        var slice = UnityEngine.Object.FindFirstObjectByType<FarmKitchenSlice>();
        if (data == null || !data.IsValid(player, inventory, map, slice))
        {
            message = "La partida está dañada o es de otra versión.";
            return false;
        }

        var stats = game.Stats;
        game.Restore(data.version == 1 ? null : data.progress);
        stats.ModifyHealth(data.health - stats.Health);
        stats.ModifyEnergy(data.energy - stats.Energy);
        stats.ModifySanity(data.sanity - stats.Sanity);
        stats.ModifyAnxiety(data.anxiety - stats.Anxiety);
        stats.ModifyFrustration(data.frustration - stats.Frustration);
        stats.ModifySuspicion(data.suspicion - stats.Suspicion);
        if (game.TryGetComponent(out EndingManager endings))
            endings.Restore(data.forbiddenActions, data.lastHighDebtChapter);
        game.Clock.Restore(data.month, data.day, data.hour, data.elapsed);
        game.RestoreFinances(data.money, data.debt);
        inventory.Restore(data.inventory);

        var body = player.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = data.position;
        player.transform.position = new Vector3(data.position.x, data.position.y, player.transform.position.z);
        if (map != null) map.SnapCamera();
        if (slice != null) slice.Restore(data.slice);
        message = "Partida cargada.";
        return true;
    }
}
