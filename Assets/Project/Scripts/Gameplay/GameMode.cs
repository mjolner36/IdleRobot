using System;
using Idle.Gameplay.Characters;
using UnityEngine;

namespace Idle.Gameplay
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    [DisallowMultipleComponent]
    public sealed partial class GameMode : MonoBehaviour
    {
        [SerializeField] private PlayerState playerStatePrefab;
        [SerializeField] private PlayerCharacter playerCharacterPrefab;
        [SerializeField] private Transform playerStart;

        public static GameMode Instance { get; private set; }
        public PlayerState PlayerState { get; private set; }
        public PlayerCharacter PlayerCharacter { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (!playerStatePrefab || !playerCharacterPrefab || !playerStart)
                throw new UnassignedReferenceException("GameMode requires both player prefabs and a PlayerStart.");

            PlayerState = Instantiate(playerStatePrefab);
            PlayerState.name = playerStatePrefab.name;
            SpawnPlayerCharacter();
        }

        public PlayerCharacter SpawnPlayerCharacter()
        {
            if (!PlayerState)
                throw new InvalidOperationException("Initialize the player state before spawning a character.");

            if (!PlayerState.Equipment.CanDisplayOn(playerCharacterPrefab.Model))
                throw new InvalidOperationException("The player prefab cannot display the current equipment.");

            if (PlayerCharacter)
            {
                PlayerCharacter.gameObject.SetActive(false);
                Destroy(PlayerCharacter.gameObject);
            }

            PlayerCharacter = Instantiate(playerCharacterPrefab, playerStart.position, playerStart.rotation);
            PlayerCharacter.name = playerCharacterPrefab.name;
            PlayerCharacter.Initialize(PlayerState);
            return PlayerCharacter;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
