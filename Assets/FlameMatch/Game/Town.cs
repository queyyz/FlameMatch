using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>
    /// Put this in a scene with real places to practise there instead of in the generated hall. It only says where
    /// things are; the game itself does not change. Without it the game builds its own hall.
    /// </summary>
    public sealed class Town : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Spot
        {
            public FireClass kind;
            public string place;
            public Vector3 fire;
            /// <summary>Width and depth of the burning surface.</summary>
            public Vector2 size = Vector2.one;
            public Vector3 start;
            public Vector3 rack;
            /// <summary>Direction in which someone looks at the rack.</summary>
            public float rackYaw;
        }

        public Spot[] spots = new Spot[0];
        [Tooltip("One model for each extinguisher, in the order of ExtinguisherRules.AllTypes. Empty: a generated model.")]
        public GameObject[] extinguishers = new GameObject[0];
        [Tooltip("The colour of each model, so that the labels on the screen match. Empty: the generated colours.")]
        public Color[] colours = new Color[0];

        /// <summary>True when every kind of fire has its place.</summary>
        public bool Complete => System.Array.TrueForAll((FireClass[])System.Enum.GetValues(typeof(FireClass)), kind => Find(kind) != null);

        public Spot Find(FireClass kind) => System.Array.Find(spots, s => s != null && s.kind == kind);
    }
}
