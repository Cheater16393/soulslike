using System.Reflection;
using NUnit.Framework;
using Souls.Combat;
using Souls.Core;
using Souls.Data;
using Souls.Items;
using UnityEngine;
using UnityEngine.TestTools;

namespace Souls.Tests
{
    /// <summary>
    /// The container layer has exactly one job: never report an item the player does not have, and never let
    /// a consumable be used without paying for it. These run in play mode because Awake has to have wired the
    /// health reference the way a real scene does.
    /// </summary>
    public class InventoryTests
    {
        GameObject player;
        Inventory inventory;
        HealthComponent health;
        ItemDef sword;
        ItemDef shield;
        ItemDef elixir;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("InventoryPlayer");
            player.AddComponent<CharacterController>();
            player.AddComponent<CombatCharacter>();
            health = player.AddComponent<HealthComponent>();
            Set(health, "maxHealth", 100f);
            health.Revive();
            inventory = player.AddComponent<Inventory>();

            sword = MakeItem("Test_Sword", "Longsword", ItemKind.Weapon);
            shield = MakeItem("Test_Shield", "Heater Shield", ItemKind.Shield);
            elixir = MakeItem("Test_Elixir", "Small Elixir", ItemKind.Consumable);
            Set(elixir, "healAmount", 40f);

            Object.DontDestroyOnLoad(player);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(sword);
            Object.DestroyImmediate(shield);
            Object.DestroyImmediate(elixir);
        }

        [Test]
        public void Consumables_StackIntoOneSlot()
        {
            Assert.That(inventory.Add(elixir, 3), Is.True);
            Assert.That(inventory.Add(elixir, 2), Is.True);

            QuickSlot slot = inventory.Slot(0);
            Assert.That(slot.item, Is.SameAs(elixir));
            Assert.That(slot.count, Is.EqualTo(5));
            Assert.That(inventory.Slot(1).IsEmpty, Is.True);
        }

        [Test]
        public void Equipment_DoesNotStack()
        {
            Assert.That(inventory.Add(sword, 3), Is.True);
            Assert.That(inventory.Slot(0).count, Is.EqualTo(1));
        }

        [Test]
        public void Selection_ClampsAndCycles()
        {
            Assert.That(inventory.Select(99), Is.True);
            Assert.That(inventory.Selected, Is.EqualTo(Inventory.SlotCount - 1));

            inventory.Select(0);
            inventory.Cycle(-1);
            Assert.That(inventory.Selected, Is.EqualTo(Inventory.SlotCount - 1),
                "stepping back from slot one must wrap, not dead-end");
        }

        [Test]
        public void UsingAnElixir_HealsAndIsConsumed()
        {
            health.TakeDamage(new DamageInfo { Amount = 60f, Attacker = null });
            Assert.That(health.Current, Is.EqualTo(40f).Within(0.01f));

            inventory.Add(elixir, 2);
            Assert.That(inventory.UseSelected(), Is.True);

            Assert.That(health.Current, Is.EqualTo(80f).Within(0.01f));
            Assert.That(inventory.Slot(0).count, Is.EqualTo(1));
        }

        [Test]
        public void UsingAnElixir_AtFullHealth_WastesNothing()
        {
            inventory.Add(elixir, 1);

            Assert.That(inventory.UseSelected(), Is.False, "healing at full health should not consume the item");
            Assert.That(inventory.Slot(0).count, Is.EqualTo(1));
        }

        [Test]
        public void WeaponCombo_ComesFromTheEquippedRightHand()
        {
            Assert.That(inventory.WeaponCombo, Is.Null, "nothing equipped yet");

            Assert.That(inventory.EquipRightHand(shield), Is.False,
                "a shield cannot occupy the weapon slot — that is how the attack set would silently vanish");
            Assert.That(inventory.EquipRightHand(sword), Is.True);

            Assert.That(inventory.WeaponCombo, Is.Null, "the test sword has no attacks authored");
        }

        static ItemDef MakeItem(string id, string displayName, ItemKind kind)
        {
            ItemDef item = ScriptableObject.CreateInstance<ItemDef>();
            Set(item, "id", id);
            Set(item, "displayName", displayName);
            Set(item, "kind", kind);
            return item;
        }

        static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, target.GetType().Name + " lost its '" + field + "' field");
            info.SetValue(target, value);
        }
    }
}
