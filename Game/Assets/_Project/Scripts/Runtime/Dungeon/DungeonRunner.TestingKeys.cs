using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Testing keys

        private void HandleTestingKeys()
        {
            // Only in the editor and development builds, never in a build for playtesters.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Debug.isDebugBuild)
            {
                return;
            }

            if (keyboard.f5Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                // A boss floor, whatever floor this is.
                _forceBoss = true;
                Generate(NewSeed());
                _forceBoss = false;
            }
            else if (keyboard.f5Key.wasPressedThisFrame)
            {
                Generate(NewSeed());
            }
            else if (keyboard.f6Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                // The same floor again with the next dominant faction.
                _forceFaction = ((int)_faction + 1) % 3;
                Generate(Seed);
                _forceFaction = -1;
            }
            else if (keyboard.f6Key.wasPressedThisFrame)
            {
                SetDanger(dangerLevel - 1);
            }
            else if (keyboard.f7Key.wasPressedThisFrame)
            {
                SetDanger(dangerLevel + 1);
            }
            else if (keyboard.f8Key.wasPressedThisFrame)
            {
                RaiseDangerNow();
            }
            else if (keyboard.f9Key.wasPressedThisFrame)
            {
                Descend();
            }
        }

        /// <summary>For testing builds: this very floor, with the boss at its end or without.</summary>
        public void TestFloor(int seed, bool boss, int danger = 1)
        {
            dangerLevel = DungeonPopulation.ClampDanger(danger);
            _forceBoss = boss;
            Generate(seed);
            _forceBoss = false;
        }

        /// <summary>Changes the danger level and rebuilds the same layout with it (testing).</summary>
        public void SetDanger(int danger)
        {
            dangerLevel = DungeonPopulation.ClampDanger(danger);
            Generate(Seed);
        }
    }
}
