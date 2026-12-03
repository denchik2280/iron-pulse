using System.Collections.Generic;
using UnityEngine;

namespace IronPulse
{
    internal sealed class IPGridRun
    {
        const string RecordKey = "IronPulse.Grid.WavesCleared";
        const float BreakSeconds = 3.2f, WarningSeconds = .72f;
        readonly IPGame game;
        readonly IPGridArena arena;
        readonly List<int> layouts = new List<int>();
        readonly Queue<IPEnemyKind> reinforcements = new Queue<IPEnemyKind>();
        readonly HashSet<IPEnemy> alive = new HashSet<IPEnemy>();
        float spawnClock, warningClock;
        int previousPad, startingLayout;
        Vector3 incoming;
        public int Cleared { get; private set; }
        public int Best { get; private set; }
        public int Remaining => alive.Count + reinforcements.Count;
        public float BreakRemaining { get; private set; }
        public bool BetweenWaves => BreakRemaining > 0;
        public float Reveal { get; private set; }

        public IPGridRun(IPGame game, IPGridArena arena)
        {
            this.game = game;
            this.arena = arena;
            Best = PlayerPrefs.GetInt(RecordKey, 0);
        }

        public void Start(int layout)
        {
            Clear();
            startingLayout = layout;
            arena.Show(layout);
            RefillLayouts();
            OpenWave();
        }

        public void Retry() => Start(startingLayout);

        public void Clear()
        {
            foreach (var enemy in alive)
                if (enemy) Remove(enemy.gameObject);
            alive.Clear();
            reinforcements.Clear(); layouts.Clear();
            ClearEffects();
            arena.SetSignal(Vector3.zero, 0);
            game.Wave = Cleared = 0;
            BreakRemaining = Reveal = warningClock = 0;
            previousPad = -1;
        }

        static void Remove(GameObject obj)
        {
            obj.SetActive(false);
            Object.Destroy(obj);
        }

        void ClearEffects()
        {
            RemoveInScene<IPProjectile>();
            RemoveInScene<IPMechanicalDebris>();
            RemoveInScene<IPMechanicalParticle>();
            RemoveInScene<IPFragment>();
        }

        void RemoveInScene<T>() where T : Component
        {
            foreach (var effect in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
                if (effect.gameObject.scene == arena.gameObject.scene) Remove(effect.gameObject);
        }

        void RefillLayouts()
        {
            for (int i = 0; i < IPGridLayout.All.Length; i++)
                if (i != arena.Index) layouts.Add(i);
            for (int i = layouts.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0,i + 1);
                (layouts[i],layouts[j]) = (layouts[j],layouts[i]);
            }
        }

        void OpenWave()
        {
            game.Wave++;
            var player = game.Player;
            player.transform.rotation = Quaternion.identity;
            player.ResetAt(arena.Entry, preserveRun: game.Wave > 1);
            previousPad = -1;
            BuildRoster(game.Wave);
            spawnClock = .45f; warningClock = 0; Reveal = 1;
            IPGame.Label("ВОЛНА " + game.Wave.ToString("00") + "   /   " + arena.Layout.Name.ToUpperInvariant(), arena.Layout.Accent);
            IPGame.Audio("wave", player.transform.position, .6f);
        }

        void BuildRoster(int wave)
        {
            int budget = 4 + 3 * (wave - 1) + (wave - 1) / 3;
            // Guarantee each new archetype when introduced. Later slots share a growing budget.
            if (wave >= 3) { reinforcements.Enqueue(IPEnemyKind.Ranged); budget -= 4; }
            if (wave >= 2) { reinforcements.Enqueue(IPEnemyKind.Melee); budget -= 2; }
            while (budget > 0)
            {
                float roll = Random.value;
                if (wave >= 3 && budget >= 4 && roll < .25f)
                { reinforcements.Enqueue(IPEnemyKind.Ranged); budget -= 4; }
                else if (wave >= 2 && budget >= 2 && roll < .62f)
                { reinforcements.Enqueue(IPEnemyKind.Melee); budget -= 2; }
                else { reinforcements.Enqueue(IPEnemyKind.Creep); budget--; }
            }
        }

        public bool Retire(IPEnemy enemy) => alive.Remove(enemy);

        public void Tick(float dt)
        {
            Reveal = Mathf.Max(0, Reveal - dt * 3);
            if (BetweenWaves)
            {
                BreakRemaining = Mathf.Max(0, BreakRemaining - dt);
                if (!BetweenWaves)
                {
                    if (layouts.Count == 0) RefillLayouts();
                    int last = layouts.Count - 1;
                    arena.Show(layouts[last]); layouts.RemoveAt(last);
                    ClearEffects();
                    OpenWave();
                }
                return;
            }
            alive.RemoveWhere(enemy => !enemy || enemy.IsDead);
            if (Remaining == 0)
            {
                Cleared = game.Wave;
                if (Cleared > Best)
                { Best = Cleared; PlayerPrefs.SetInt(RecordKey, Best); PlayerPrefs.Save(); }
                BreakRemaining = BreakSeconds;
                return;
            }
            if (reinforcements.Count == 0 || alive.Count >= Mathf.Min(3 + game.Wave, 10)) return;
            if (warningClock <= 0)
            {
                spawnClock -= dt;
                if (spawnClock > 0) return;
                incoming = arena.ChooseSpawn(game.Player.transform.position, previousPad);
                previousPad = IPGridLayout.CellAt(incoming);
                warningClock = WarningSeconds;
            }
            warningClock -= dt;
            arena.SetSignal(incoming, Mathf.Clamp(1f - warningClock / WarningSeconds, .01f, 1f));
            if (warningClock > 0) return;
            arena.SetSignal(incoming,0);
            var kind = reinforcements.Dequeue();
            var enemy = new GameObject().AddComponent<IPEnemy>();
            enemy.Initialize(kind,incoming,game.Player,game.Wave);
            alive.Add(enemy);
            spawnClock = Mathf.Max(.12f,.45f - game.Wave * .025f);
        }
    }
}
