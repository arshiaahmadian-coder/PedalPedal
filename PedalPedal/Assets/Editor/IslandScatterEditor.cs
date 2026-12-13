using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using Group = ArshiaGames.LevelDesign.IslandScatter.Group;

namespace ArshiaGames.LevelDesign
{
    [CustomEditor(typeof(IslandScatter))]
    public sealed class IslandScatterEditor : Editor
    {
        struct Item
        {
            public Vector2 point;
            public float radius;
            public GameObject prefab;
            public Group group;
        }

        string message;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var island = (IslandScatter)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generated", island.generated.FindAll(o => Owned(island, o)).Count.ToString());
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode ||
                   EditorUtility.IsPersistent(island) || !island.gameObject.scene.IsValid()))
            {
                if (GUILayout.Button("Generate / Refresh", GUILayout.Height(30))) Run(island, false, false);
                if (GUILayout.Button("Shuffle Seed + Generate")) Run(island, true, false);
                if (GUILayout.Button("Clear Generated")) Run(island, false, true);
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
        }

        static bool Owned(IslandScatter island, GameObject obj)
        {
            if (!obj) return false;
            var parent = obj.transform.parent;
            return parent == island.transform || (island.placementRoot &&
                parent == island.placementRoot && parent.IsChildOf(island.transform));
        }

        static Transform AddNode(IslandScatter island, Transform parent, string label, string action)
        {
            var node = new GameObject(label);
            if (node.scene != island.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(node, island.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(node, action);
            Undo.SetTransformParent(node.transform, parent, action);
            Undo.RecordObject(node.transform, action);
            node.transform.localPosition = Vector3.zero;
            node.transform.localRotation = Quaternion.identity;
            node.transform.localScale = Vector3.one;
            return node.transform;
        }

        // Cancel each ancestor's linear transform in reverse order. A single
        // lossyScale division cannot undo a rotated non-uniform hierarchy.
        static Transform NeutralParent(IslandScatter island, string action)
        {
            Transform parent = island.transform;
            parent = AddNode(island, parent, "Island Props", action);
            for (Transform a = island.transform; a != null; a = a.parent)
            {
                Vector3 v = a.localScale;
                if (Mathf.Min(Mathf.Abs(v.x), Mathf.Min(Mathf.Abs(v.y), Mathf.Abs(v.z))) < 1e-7f)
                    throw new InvalidOperationException("Island hierarchy contains a zero scale axis.");
                parent.localScale = Vector3.Scale(parent.localScale, new Vector3(1f / v.x, 1f / v.y, 1f / v.z));
                if (a.localRotation != Quaternion.identity)
                {
                    parent = AddNode(island, parent, "Props Orientation", action);
                    parent.localRotation = Quaternion.Inverse(a.localRotation);
                }
            }
            return parent;
        }

        static void RemoveEmptyNodes(IslandScatter island)
        {
            Transform node = island.placementRoot;
            while (node && node != island.transform && node.IsChildOf(island.transform)
                && node.childCount == 0 && node.GetComponents<Component>().Length == 1
                && (node.name == "Island Props" || node.name == "Props Orientation"))
            {
                Transform next = node.parent;
                Undo.DestroyObjectImmediate(node.gameObject);
                node = next;
            }
        }

        void Run(IslandScatter island, bool shuffle, bool clear)
        {
            Undo.IncrementCurrentGroup();
            int id = Undo.GetCurrentGroup();
            const string action = "Edit Island Decorations";
            Undo.SetCurrentGroupName(action);
            try
            {
                int seed = shuffle ? Guid.NewGuid().GetHashCode() & int.MaxValue : island.seed;
                int goal = 0;
                var plan = clear ? new List<Item>() : Plan(island, seed, out goal);
                if (!clear && plan.Count == 0)
                    throw new InvalidOperationException("No valid placement. Check density, footprint, shore margin and exclusions. Existing objects kept.");

                Transform root = clear ? null : NeutralParent(island, action);
                var created = new List<GameObject>();
                foreach (var item in plan)
                {
                    var obj = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab, island.gameObject.scene);
                    Undo.RegisterCreatedObjectUndo(obj, action);
                    Transform t = obj.transform;
                    Undo.SetTransformParent(t, root, action);
                    Undo.RecordObject(t, action);
                    Transform source = item.prefab.transform;
                    t.position = new Vector3(item.point.x, item.point.y, island.transform.position.z);
                    t.localRotation = source.localRotation;
                    t.localScale = source.localScale;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    created.Add(obj);
                }
                Undo.RegisterCompleteObjectUndo(island, action);
                foreach (var old in island.generated)
                    if (Owned(island, old))
                        Undo.DestroyObjectImmediate(old);
                RemoveEmptyNodes(island);
                island.placementRoot = root;
                island.generated = created;
                island.seed = seed;
                if (PrefabUtility.IsPartOfPrefabInstance(island))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(island);
                EditorUtility.SetDirty(island);
                Undo.CollapseUndoOperations(id);
                message = clear ? "Generated objects cleared." :
                    $"Placed {created.Count}/{goal}   |   Seed {seed}\n" +
                    $"Trees {plan.FindAll(x => x.group == island.trees).Count}   " +
                    $"Rocks {plan.FindAll(x => x.group == island.rocks).Count}   " +
                    $"Bushes {plan.FindAll(x => x.group == island.bushes).Count}";
                SceneView.RepaintAll();
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(id);
                message = ex.Message;
                Debug.LogWarning(message, island);
            }
        }

        static List<Item> Plan(IslandScatter s, int seed, out int goal)
        {
            var groups = new List<Group>();
            foreach (var g in new[] { s.trees, s.rocks, s.bushes })
            {
                if (g.weight <= 0 || g.prefabs.Length == 0) continue;
                foreach (var p in g.prefabs)
                    if (!p || !PrefabUtility.IsPartOfPrefabAsset(p) || p.transform.parent || !p.activeSelf)
                        throw new InvalidOperationException("Assign active prefab roots from Project and remove empty slots.");
                groups.Add(g);
            }
            if (groups.Count == 0) throw new InvalidOperationException("Add at least one prefab with positive weight.");
            foreach (var c in s.keepClear)
                if (!c || !c.isActiveAndEnabled || c.transform == s.transform)
                    throw new InvalidOperationException("Use active exclusion colliders separate from the island.");
            Physics2D.SyncTransforms();
            var poly = Outline(s);
            Vector2 min = poly[0], max = poly[0];
            double area2 = 0;
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Count];
                min = Vector2.Min(min, a); max = Vector2.Max(max, a);
                area2 += (double)a.x * b.y - (double)b.x * a.y;
            }
            goal = Mathf.RoundToInt(Mathf.Min(s.maxProps, (float)Math.Abs(area2) * .5f * s.propsPerUnitArea));
            var layout = new Layout(s, seed, min, max, poly);
            return layout.Generate(goal);
        }

        // All distances are in world XY. Only positions are sampled.
        sealed class Layout
        {
            readonly IslandScatter s;
            readonly System.Random random;
            readonly Vector2 min, max;
            readonly List<Vector2> poly;
            readonly List<Item> result = new List<Item>();
            readonly Vector2[] trial = new Vector2[3];
            readonly Vector2[] best = new Vector2[3];

            public Layout(IslandScatter island, int seed, Vector2 lower, Vector2 upper, List<Vector2> outline)
            {
                s = island;
                random = new System.Random(seed);
                min = lower;
                max = upper;
                poly = outline;
            }

            float Roll() => (float)random.NextDouble();
            Vector2 Sample() => new Vector2(Mathf.Lerp(min.x, max.x, Roll()), Mathf.Lerp(min.y, max.y, Roll()));
            float Radius(Group g) => Mathf.Max(.001f, g.radius * s.footprintFactor);
            static float Weight(Group g) => g.prefabs.Length == 0 ? 0f : Mathf.Max(0f, g.weight);

            void Add(Group g, Vector2 p)
            {
                result.Add(new Item { point = p, group = g, radius = Radius(g),
                    prefab = g.prefabs[random.Next(g.prefabs.Length)] });
            }

            public List<Item> Generate(int goal)
            {
                float trees = Weight(s.trees);
                float rocks = Weight(s.rocks);
                float bushes = Weight(s.bushes) * s.bushPriority;
                float sum = trees + rocks + bushes;
                if (goal < 1 || sum <= 0) return result;
                int treeTarget = Mathf.RoundToInt(goal * trees / sum);
                if (trees > 0 && treeTarget == 1 && goal >= 2) treeTarget = 2;
                int rockTarget = Mathf.Min(goal - treeTarget, Mathf.RoundToInt(goal * rocks / sum));

                GrovePass(treeTarget);
                if (rocks > 0) RockPass(bushes > 0 ? rockTarget : goal - result.Count);
                if (bushes > 0) BushPass(goal - result.Count);
                return result;
            }

            void GrovePass(int target)
            {
                while (result.Count < target)
                {
                    int left = target - result.Count;
                    int count = Roll() < s.singleTreeChance ? 1 :
                        (Roll() < s.tripleChance ? 3 : 2);
                    // Do not turn leftover slots or failed groups into accidental singles.
                    if (count > 1 && left == 1) break;
                    count = Mathf.Min(count, left);
                    if (count == 3 && left == 4) count = 2;
                    if (TryGrove(count)) continue;
                    if (count == 3 && TryGrove(2)) continue;
                    break;
                }
            }

            bool TryGrove(int count)
            {
                float r = Radius(s.trees);
                float step = 2 * r + s.spacing + s.treeExtraSpacing;
                float separation = step * Mathf.Max(1.3f, s.groveSeparation);
                float score = -1;
                int valid = 0;
                for (int attempt = 0; attempt < 400 && valid < 7; attempt++)
                {
                    Vector2 center = Sample();
                    float angle = Roll() * Mathf.PI * 2;
                    float side = step * (1.01f + .15f * Roll());
                    float orbit = count == 1 ? 0 : (count == 2 ? .5f : .57735027f) * side;
                    bool fits = true;
                    float nearest = float.MaxValue;
                    for (int i = 0; i < count && fits; i++)
                    {
                        float a = angle + i * (2 * Mathf.PI / count);
                        Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * orbit;
                        trial[i] = p;
                        if (!OnLand(p, r, s, poly)) { fits = false; break; }
                        // During this pass the existing items are all from other groves.
                        foreach (var other in result)
                        {
                            float d2 = (p - other.point).sqrMagnitude;
                            if (d2 < separation * separation) { fits = false; break; }
                            nearest = Mathf.Min(nearest, d2);
                        }
                    }
                    if (!fits) continue;
                    valid++;
                    if (nearest <= score) continue;
                    score = nearest;
                    Array.Copy(trial, best, count);
                    if (result.Count == 0) break;
                }
                if (score < 0) return false;
                for (int i = 0; i < count; i++) Add(s.trees, best[i]);
                return true;
            }

            void RockPass(int count)
            {
                float r = Radius(s.rocks);
                int misses = 0;
                while (count > 0 && misses++ < 700)
                {
                    Vector2 p = Sample();
                    if (!OnLand(p, r, s, poly) || Clearance(p, r) < 1) continue;
                    Add(s.rocks, p);
                    misses = 0;
                    count--;
                }
            }

            // Minimum squared distance divided by required squared spacing.
            float Clearance(Vector2 p, float radius)
            {
                float nearest = float.MaxValue;
                foreach (var item in result)
                {
                    float d = radius + item.radius + s.spacing;
                    float ratio = (p - item.point).sqrMagnitude / (d * d);
                    if (ratio < 1) return 0;
                    nearest = Mathf.Min(nearest, ratio);
                }
                return nearest;
            }

            void BushPass(int count)
            {
                if (count <= 0) return;
                float r = Radius(s.bushes);
                int capacity = Mathf.Max(128, count * 16);
                var points = new Vector2[capacity];
                var scores = new float[capacity];
                int n = 0, index = -1;
                for (int tries = 0; tries < capacity * 6 && n < capacity; tries++)
                {
                    Vector2 p = Sample();
                    if (!OnLand(p, r, s, poly)) continue;
                    float score = Clearance(p, r);
                    if (score < 1) continue;
                    points[n] = p;
                    scores[n] = score;
                    if (index < 0 || score > scores[index]) index = n;
                    n++;
                }

                // Re-score only against the latest bush. Discard occupied points.
                float spacing = 2 * r + s.spacing;
                float spacing2 = spacing * spacing;
                while (index >= 0 && count-- > 0)
                {
                    Vector2 chosen = points[index];
                    Add(s.bushes, chosen);
                    index = -1;
                    int kept = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float d2 = (chosen - points[i]).sqrMagnitude;
                        if (d2 < spacing2) continue;
                        points[kept] = points[i];
                        scores[kept] = Mathf.Min(scores[i], d2 / spacing2);
                        if (index < 0 || scores[kept] > scores[index]) index = kept;
                        kept++;
                    }
                    n = kept;
                }
            }
        }

        static bool OnLand(Vector2 p, float r, IslandScatter s, List<Vector2> poly)
        {
            foreach (var c in s.keepClear)
                if ((c.ClosestPoint(p) - p).sqrMagnitude <= r * r) return false;
            float margin = r + s.edgeInset + .01f;
            bool inside = false;
            Vector2 a = poly[poly.Count - 1];
            foreach (var b in poly)
            {
                if ((a.y > p.y) != (b.y > p.y) &&
                    p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y)) inside = !inside;
                if (DistanceSquared(p, a, b) < margin * margin) return false;
                a = b;
            }
            return inside;
        }

        static float DistanceSquared(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-12f));
            return (p - (a + d * t)).sqrMagnitude;
        }

        static List<Vector2> Outline(IslandScatter s)
        {
            var spline = s.GetComponent<SpriteShapeController>().spline;
            int n = spline.GetPointCount();
            if (spline.isOpenEnded || n < 3)
                throw new InvalidOperationException("Close the Sprite Shape spline and add at least three points.");
            var poly = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                var a = spline.GetPosition(i); var b = spline.GetPosition(j);
                var t = s.transform;
                Flatten(poly, t.TransformPoint(a), t.TransformPoint(a + spline.GetRightTangent(i)),
                    t.TransformPoint(b + spline.GetLeftTangent(j)), t.TransformPoint(b), 0);
            }
            return poly;
        }

        // Adaptive subdivision of the cubic Bezier contour in world XY.
        static void Flatten(List<Vector2> poly, Vector2 a, Vector2 b, Vector2 c, Vector2 d, int depth)
        {
            if (DistanceSquared(b, a, d) <= .0001f && DistanceSquared(c, a, d) <= .0001f)
            {
                poly.Add(a);
                return;
            }
            if (depth >= 14) throw new InvalidOperationException("Spline is too large to sample safely.");
            var ab = (a + b) / 2; var bc = (b + c) / 2; var cd = (c + d) / 2;
            var left = (ab + bc) / 2; var right = (bc + cd) / 2;
            var mid = (left + right) / 2;
            Flatten(poly, a, ab, left, mid, depth + 1);
            Flatten(poly, mid, right, cd, d, depth + 1);
        }
    }
}
