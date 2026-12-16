using System.Linq;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Effects;
using Idle.Gameplay.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idle.Gameplay.Tests
{
    public sealed class AbilityStartupTests
    {
        [TestCase(typeof(PlayerState))]
        [TestCase(typeof(NPCCharacter))]
        public void StartingGrantsApplyOncePerOwner(System.Type ownerType)
        {
            var owner = new GameObject("ASC owner");
            try
            {
                var component = owner.AddComponent(ownerType);
                var energy = AssetDatabase.LoadAssetAtPath<GameplayEffect>(
                    "Assets/Project/Data/Gameplay/Effects/GE_InitialEnergy.asset");
                var strike = AssetDatabase.LoadAssetAtPath<GameplayAbility>(
                    "Assets/Project/Data/Gameplay/Abilities/GA_ColdStrike.asset");
                using var data = new SerializedObject(component);
                var effects = data.FindProperty("asc.startingEffects");
                var abilities = data.FindProperty("asc.startingAbilities");
                effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).objectReferenceValue = energy;
                abilities.arraySize = 1;
                abilities.GetArrayElementAtIndex(0).objectReferenceValue = strike;
                data.ApplyModifiedPropertiesWithoutUndo();

                var asc = ((IAbilitySystemInterface)component).GetAbilitySystemComponent();
                asc.Initialize();
                Assert.IsFalse(asc.IsActive);
                var grant = asc.ActivatableAbilities.Single();
                Assert.AreSame(strike, grant.Ability);

                asc.Activate();
                asc.Deactivate();
                asc.Initialize();
                asc.Activate();
                Assert.AreSame(grant, asc.ActivatableAbilities.Single());
                var tag = GameplayTagManager.RequestTag("Attribute.Energy");
                Assert.IsTrue(asc.AttributeSet.TryGetValue(tag, out var current));
                Assert.AreEqual(100f, current);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
