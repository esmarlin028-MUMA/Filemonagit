using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Month = TimeManager.Month;

public sealed class CountrysideLoopTests
{
    // La prueba usa el mapa de producción sin escribir en la ranura del jugador.
    [UnityTest]
    public IEnumerator AprilAndJulyUseTheSameKitchenAndClock()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Filemonasave");
        yield return null;
        var game = Object.FindFirstObjectByType<GameManager>();
        var bag = Object.FindFirstObjectByType<PlayerInventory>();
        Assert.IsNotNull(game);
        Assert.AreEqual(1, Object.FindObjectsByType<EndingManager>(FindObjectsSortMode.None).Length);
        Assert.Greater(bag.ItemCount, CropData.ItemCount);
        Assert.IsTrue(bag.CanRestore(bag.Capture()));
        Assert.AreEqual(Month.Abril, game.Clock.CurrentMonth);
        Buy(bag, 0);
        var kitchen = bag.Kitchen;
        Assert.True(kitchen.TryStart(0));
        Assert.True(kitchen.FinishWashing());
        Finish(kitchen);
        Assert.AreEqual(50, game.Score(Month.Abril));
        Assert.IsTrue(game.Passed(Month.Abril));
        game.Clock.SendMessage("Advance", 3d * 4 * 360);
        Assert.AreEqual(Month.Julio, game.Clock.CurrentMonth);
        Buy(bag, 0);
        Buy(bag, 2);
        Assert.IsTrue(kitchen.TryStart(2));
        Assert.IsTrue(kitchen.FinishWashing());
        var snapshot = JsonUtility.FromJson<PlayerInventory.SaveData>(JsonUtility.ToJson(bag.Capture()));
        Assert.IsTrue(bag.CanRestore(snapshot));
        Assert.IsTrue(kitchen.TryDiscardBatch());
        bag.Restore(snapshot);
        Assert.AreEqual(HouseKitchen.Phase.Cut, kitchen.CurrentPhase);
        Finish(kitchen);
        Assert.IsTrue(game.Passed(Month.Julio));
        Assert.IsEmpty(kitchen.FinishServing());
        game.Clock.SendMessage("Advance", 2d * 360);
        Assert.IsTrue(game.NeedsCleaning);
        game.SendMessage("FlushWell");
        game.Clock.SendMessage("Advance", 2d * 360);
        Assert.AreEqual(Month.Agosto, game.Clock.CurrentMonth);
        Assert.False(game.HasEnded);
        yield return new ExitPlayMode();
    }

    private static void Buy(PlayerInventory bag, int item)
    {
        int before = bag.Quantity(item);
        typeof(PlayerInventory).GetMethod("Buy", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(bag, new object[] { item, 1 });
        Assert.AreEqual(before + 1, bag.Quantity(item));
    }

    private static void Finish(HouseKitchen kitchen)
    {
        Assert.True(kitchen.FinishCutting());
        Assert.True(kitchen.FinishBaking());
        Assert.IsNotEmpty(kitchen.FinishServing());
    }
}