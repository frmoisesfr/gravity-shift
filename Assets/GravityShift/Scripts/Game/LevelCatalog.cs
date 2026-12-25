using UnityEngine;

namespace GravityShift
{
    /// <summary>Lista de mundos y niveles de la campaña, en orden.</summary>
    [CreateAssetMenu(menuName = "Gravity Shift/Catálogo de niveles")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [System.Serializable]
        public sealed class World
        {
            public WorldTheme theme;
            public Level[] levels;
        }

        public World[] worlds;

        public int LevelCount
        {
            get { int n = 0; foreach (World w in worlds) n += w.levels.Length; return n; }
        }

        public Level Get(int index, out World world, out int worldIndex)
        {
            for (worldIndex = 0; worldIndex < worlds.Length; worldIndex++)
            {
                world = worlds[worldIndex];
                if (index < world.levels.Length) return world.levels[index];
                index -= world.levels.Length;
            }
            world = null;
            return null;
        }

        public int FirstLevelOf(int worldIndex)
        {
            int n = 0;
            for (int i = 0; i < worldIndex; i++) n += worlds[i].levels.Length;
            return n;
        }
    }
}
