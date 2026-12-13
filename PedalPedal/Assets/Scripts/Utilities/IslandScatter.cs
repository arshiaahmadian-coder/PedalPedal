using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace ArshiaGames.LevelDesign
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteShapeController))]
    [AddComponentMenu("Level Design/Island Scatter")]
    public sealed class IslandScatter : MonoBehaviour
    {
#if UNITY_EDITOR
        [System.Serializable]
        public class Group
        {
            public GameObject[] prefabs = new GameObject[0];
            [Min(0)] public float weight;
            [Tooltip("Ground footprint around the prefab pivot in world units at original prefab size.")]
            [Min(.01f)] public float radius;
            public Group() {}
            public Group(float w, float r)
            {
                weight = w; radius = r;
            }
        }

        public int seed = 42;
        [Tooltip("Target objects per square world unit before spacing checks.")]
        [Min(0)] public float propsPerUnitArea = 3f;
        [Range(1, 1500)] public int maxProps = 500;
        [Min(0)] public float edgeInset = .15f;
        [Min(0)] public float spacing = .035f;
        [Header("Tree groups")]
        [Tooltip("Chance per group. Remaining groups are pairs or triples.")]
        [Range(0, 1)] public float singleTreeChance = .05f;
        [Tooltip("Chance of a triple when the group is not a single.")]
        [Range(0, 1)] public float tripleChance = .55f;
        [Tooltip("Extra world distance between trees in the same group.")]
        [Min(0)] public float treeExtraSpacing = .06f;
        [Tooltip("Minimum distance across groups as a multiple of the tree spacing.")]
        [Range(1.3f, 4f)] public float groveSeparation = 1.8f;
        [Header("Gap filling")]
        [Tooltip("Multiplier for the bush weight. Unused tree and rock slots also go to bushes.")]
        [Range(1f, 6f)] public float bushPriority = 2.5f;
        [Header("Footprints and prefabs")]
        [Tooltip("Only changes the spacing test. Does not resize the artwork.")]
        [Range(.1f, 2f)] public float footprintFactor = .6f;
        [HideInInspector] public Transform placementRoot;
        public Group trees = new Group(4, .45f);
        public Group rocks = new Group(2, .28f);
        public Group bushes = new Group(4, .23f);
        [Tooltip("Active, filled 2D colliders to keep clear. Do not assign the island itself.")]
        public Collider2D[] keepClear = new Collider2D[0];
        [HideInInspector] public List<GameObject> generated = new List<GameObject>();
#endif
    }
}
