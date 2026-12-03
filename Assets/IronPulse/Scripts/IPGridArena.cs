using UnityEngine;

namespace IronPulse
{
    public sealed class IPGridArena : MonoBehaviour
    {
        public GameObject[] Decks;
        public Camera Overview;
        public Transform SpawnSignal;
        public int Index { get; private set; }
        public IPGridLayout Layout => IPGridLayout.All[Index];
        public Vector3 Entry => Layout.Point(IPGridLayout.EntryCell) + Vector3.up * .12f;
        readonly int[] nextCell = new int[IPGridLayout.CellCount];
        readonly int[] flood = new int[IPGridLayout.CellCount];
        int routedTo = -1;

        public void Show(int index)
        {
            Index = index;
            for (int i = 0; i < Decks.Length; i++) Decks[i].SetActive(i == index);
            routedTo = -1;
            SetSignal(Vector3.zero, 0f);
            Physics.SyncTransforms();
        }

        public void SetSignal(Vector3 feet, float progress)
        {
            SpawnSignal.gameObject.SetActive(progress > 0);
            if (progress <= 0) return;
            SpawnSignal.position = feet + Vector3.up * .035f;
            SpawnSignal.localScale = Vector3.one * Mathf.Lerp(1.7f, .8f, progress);
        }

        public Vector3 ChooseSpawn(Vector3 player, int previous)
        {
            int chosen = -1, candidates = 0;
            float farthest = -1f;
            int fallback = 0;
            for (int i = 0; i < IPGridLayout.CellCount; i++)
            {
                if (!Layout.IsPad(i) || i == previous) continue;
                Vector3 point = Layout.Point(i);
                float distance = (point - player).sqrMagnitude;
                if (distance > farthest) { fallback = i; farthest = distance; }
                if (distance < 9f * 9f) continue;
                bool occupied = false;
                foreach (var enemy in IPEnemy.Active)
                    if (enemy && !enemy.IsDead && (enemy.transform.position - point).sqrMagnitude < 2.5f * 2.5f)
                    { occupied = true; break; }
                if (!occupied && Random.Range(0, ++candidates) == 0) chosen = i;
            }
            return Layout.Point(chosen >= 0 ? chosen : fallback) + Vector3.up * .07f;
        }

        // All pursuing enemies share the same reverse breadth-first search. A cell border
        // can only be crossed where the two ramp/terrace heights meet.
        public Vector3 PursuitDirection(Vector3 from, Vector3 target, Vector3 direct)
        {
            int goal = IPGridLayout.CellAt(target), start = IPGridLayout.CellAt(from);
            if (start == goal) return direct;
            if (goal != routedTo) BuildRoutes(goal);
            int step = nextCell[start];
            if (step < 0 || step == start) return direct;
            Vector3 destination = step == goal ? target : Layout.Point(step);
            return Vector3.ProjectOnPlane(destination - from, Vector3.up).normalized;
        }

        void BuildRoutes(int goal)
        {
            routedTo = goal;
            System.Array.Fill(nextCell, -1);
            // A player can land on a tower using a double jump. Approach its base.
            if (!Layout.Walkable(goal))
                foreach (var delta in IPGridLayout.Directions)
                {
                    int adjacent = IPGridLayout.Neighbor(goal, delta);
                    if (Layout.Walkable(adjacent)) { goal = adjacent; break; }
                }
            int read = 0, write = 1;
            flood[0] = goal;
            nextCell[goal] = goal;
            while (read < write)
            {
                int current = flood[read++];
                foreach (var delta in IPGridLayout.Directions)
                {
                    int neighbor = IPGridLayout.Neighbor(current, delta);
                    if (neighbor < 0 || nextCell[neighbor] >= 0 || !Layout.CanCross(current, neighbor, delta)) continue;
                    nextCell[neighbor] = current;
                    flood[write++] = neighbor;
                }
            }
        }
    }
}
