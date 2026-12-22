using System.Collections.Generic;
using Godot;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Godot copies an array the moment it is set as a Polygon2D's Polygon or a Line2D's Points, so the same array can be reused once
    // it is set: Take(n) hands out one of 8 arrays of that length in turn (enough for a shape and its shrunken core to be built in
    // the same frame). Never keep a Take array beyond the frame it was set in.
    public static class VegetaShapePool
    {
        private const int Ring = 8;
        private static readonly Dictionary<int, Vector2[][]> s_sets = new Dictionary<int, Vector2[][]>();
        private static readonly Dictionary<int, int> s_next = new Dictionary<int, int>();

        public static Vector2[] Take(int n)
        {
            if (n <= 0) { return new Vector2[0]; }
            Vector2[][] set;
            if (!s_sets.TryGetValue(n, out set))
            {
                set = new Vector2[Ring][];
                for (int i = 0; i < Ring; i++) { set[i] = new Vector2[n]; }
                s_sets[n] = set;
                s_next[n] = 0;
            }
            int k = s_next[n];
            s_next[n] = (k + 1) % Ring;
            return set[k];
        }

        public static Vector2[] Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2[] q = Take(4);
            q[0] = a; q[1] = b; q[2] = c; q[3] = d;
            return q;
        }
    }
}