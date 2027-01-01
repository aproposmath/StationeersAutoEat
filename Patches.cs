using Assets.Scripts;
using Assets.Scripts.GridSystem;
using Assets.Scripts.Inventory;
using Assets.Scripts.Networking;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Clothing;
using Assets.Scripts.Objects.Entities;
using Assets.Scripts.Objects.Items;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace AutoEatMod;

[HarmonyPatch(typeof(InventoryManager), nameof(InventoryManager.ManagerUpdate))]
public static class Patch_InventoryManager_ManagerUpdate
{
    private const float CheckInterval = 2f;
    private const float RejectedInterval = 10f;

    private static float _nextEat;
    private static float _nextDrink;
    private static bool _isConsuming;

    [HarmonyPostfix]
    public static void Postfix()
    {
        if (_isConsuming || GameManager.GameState != GameState.Running)
            return;

        var human = InventoryManager.ParentHuman;
        if (!human)
            return;

        var hungry = Time.time >= _nextEat && IsHungry(human);
        var thirsty = Time.time >= _nextDrink && IsThirsty(human);
        if (!hungry && !thirsty)
            return;

        var backpack = GetBackpack(human);
        if (!backpack)
            return;

        foreach (var slot in backpack.Slots)
        {
            if (!slot.Contains<Item>(out var item))
                continue;

            if (hungry && item is INutrition food && food.GetFoodQuality() > FoodQuality.Raw)
            {
                Consume(human, backpack, slot, item, true, food.EatTime(food.EatAmount(human))).Forget();
                return;
            }

            if (thirsty && item is IHydration drink && drink.HydrateAmount(human) > 0f)
            {
                Consume(human, backpack, slot, item, false, drink.HydrateTime(drink.HydrateAmount(human))).Forget();
                return;
            }
        }
    }

    private static DynamicThing GetBackpack(Human human)
    {
        var backSlot = human.SuitSlot.Contains<SuitBase>(out var suit)
            ? suit.BackSlot
            : human.BackpackSlot;
        return backSlot?.Get();
    }

    private static bool CanConsume(Human human) =>
        human.State == EntityState.Alive && !human.IsArtificial;

    private static bool IsHungry(Human human) =>
        CanConsume(human) && human.NutritionRatio * 100f < AutoEatModPlugin.EatBelow.Value;

    private static bool IsThirsty(Human human) =>
        CanConsume(human) && human.HydrationRatio * 100f < AutoEatModPlugin.DrinkBelow.Value;

    private static async UniTaskVoid Consume(
        Human human, DynamicThing backpack, Slot slot, Item item, bool isFood, float duration)
    {
        _isConsuming = true;
        var interval = CheckInterval;
        try
        {
            await UniTask.Delay((int)(duration * 1000f));

            if (!human || !item || !(isFood ? IsHungry(human) : IsThirsty(human))
                || GetBackpack(human) != backpack || slot.Get() != item)
                return;

            var before = isFood ? human.Nutrition : human.Hydration;

            // Same request as a right click, but with the backpack instead of the player as parent
            if (GameManager.RunSimulation)
                OnServer.UseItemSecondary(backpack, slot.SlotIndex, 1f);
            else
                NetworkClient.SendToServer(
                    new RequestUseItemToServer
                    {
                        ParentReferenceId = backpack.ReferenceId,
                        ActiveHandSlotId = (byte)slot.SlotIndex,
                        CompletedRation = 1f,
                    }
                );

            // Servers without this mod ignore the request if the helmet is closed (depending on difficulty)
            for (var i = 0; i < 30 && human; i++)
            {
                if ((isFood ? human.Nutrition : human.Hydration) > before)
                {
                    human.PlayNetworkSound(isFood ? Item.EatingFinishedHash : Item.DrinkingFinishedHash);
                    return;
                }
                await UniTask.Delay(100);
            }
            interval = RejectedInterval;
        }
        finally
        {
            _isConsuming = false;
            if (isFood)
                _nextEat = Time.time + interval;
            else
                _nextDrink = Time.time + interval;
        }
    }
}

// Like easy difficulty, applies to all players if installed on the server
[HarmonyPatch(typeof(Human))]
public static class Patch_Human_ClosedHelmet
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Human.CanEat))]
    public static void CanEat(ref bool __result) => __result |= GameManager.RunSimulation;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Human.CanDrink))]
    public static void CanDrink(ref bool __result) => __result |= GameManager.RunSimulation;
}
