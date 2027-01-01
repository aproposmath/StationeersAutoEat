using Assets.Scripts;
using Assets.Scripts.Inventory;
using Assets.Scripts.Networking;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Clothing;
using Assets.Scripts.Objects.Entities;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.GridSystem;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace AutoEatMod;

[HarmonyPatch(typeof(InventoryManager), nameof(InventoryManager.ManagerUpdate))]
public static class Patch_InventoryManager_ManagerUpdate
{
    private const float CheckInterval = 2f;

    private static float _nextCheck;
    private static bool _isConsuming;

    [HarmonyPostfix]
    public static void Postfix()
    {
        if (_isConsuming || Time.time < _nextCheck)
            return;
        _nextCheck = Time.time + CheckInterval;

        var human = InventoryManager.ParentHuman;
        if (GameManager.GameState != GameState.Running || !human)
            return;

        var hungry = IsHungry(human);
        var thirsty = IsThirsty(human);
        if (!hungry && !thirsty)
            return;

        var backpack = GetBackpack(human);
        if (!backpack)
            return;

        foreach (var slot in backpack.Slots)
        {
            if (!slot.Contains<Item>(out var item))
                continue;

            var isFood = hungry && item is INutrition food && food.GetFoodQuality() > FoodQuality.Raw;
            var isDrink = thirsty && item is IHydration drink && drink.HydrateAmount(human) > 0f;
            if (isFood || isDrink)
            {
                Consume(human, backpack, slot, item).Forget();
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
        CanConsume(human)
        && human.NutritionRatio * 100f < AutoEatModPlugin.EatBelow.Value
        && human.CanEat();

    private static bool IsThirsty(Human human) =>
        CanConsume(human)
        && human.HydrationRatio * 100f < AutoEatModPlugin.DrinkBelow.Value
        && human.CanDrink();

    private static async UniTaskVoid Consume(Human human, DynamicThing backpack, Slot slot, Item item)
    {
        _isConsuming = true;
        try
        {
            var action = item.OnUseSecondary();
            if (action == null)
                return;
            await UniTask.Delay((int)(action.Duration * 1000f));

            var canConsume = human && item && (item is INutrition ? IsHungry(human) : IsThirsty(human));
            if (!canConsume || GetBackpack(human) != backpack || slot.Get() != item)
                return;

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
            human.PlayNetworkSound(action.ActionCompleteSoundHash);
        }
        finally
        {
            _isConsuming = false;
            _nextCheck = Time.time + CheckInterval;
        }
    }
}

[HarmonyPatch(typeof(Human))]
public static class Patch_Human_ClosedHelmet
{
    // Remote servers do their own check, overriding it on the client would only send rejected requests
    private static bool IgnoreHelmet(Human human) =>
        AutoEatModPlugin.IgnoreClosedHelmet.Value
        && GameManager.RunSimulation
        && human == InventoryManager.ParentHuman;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Human.CanEat))]
    public static void CanEat(Human __instance, ref bool __result) =>
        __result = __result || IgnoreHelmet(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Human.CanDrink))]
    public static void CanDrink(Human __instance, ref bool __result) =>
        __result = __result || IgnoreHelmet(__instance);
}
