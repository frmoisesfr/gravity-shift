using System.Collections.Generic;

namespace GravityShift.Core
{
    public enum ZoneKind { Inverse, Low, High, Locked }

    /// <summary>Zona rectangular (en celdas) que altera la gravedad.</summary>
    public struct ZoneSpec
    {
        public ZoneKind Kind;
        public int X, Y, Width, Height;
        public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
    }

    /// <summary>Plataforma móvil: posición inicial de su celda izquierda y desplazamiento.</summary>
    public struct MoverSpec
    {
        public int X, Y, Width, Dx, Dy;
        public float Speed;
    }

    /// <summary>Láser vertical intermitente.</summary>
    public struct LaserSpec
    {
        public int X, Y0, Y1;
        public float On, Off, Phase;
    }

    /// <summary>
    /// Descripción de un nivel independiente de Unity. La usan el conversor de texto,
    /// el generador procedural y el analizador que comprueba que tiene solución.
    /// </summary>
    public sealed class LevelSpec
    {
        public const int RoomHeight = 11;

        // Símbolos del mapa
        public const char Empty = '.', Solid = '#', SpikeUp = '^', SpikeDown = 'v', Body = 'r';
        public const char FloorSpikes = 'w', CeilingSpikes = 'm', Crystal = '*', Cell = '+';
        public const char Vortex = 'O', Spawn = 'S', ExitFloor = 'E', ExitCeiling = 'X';

        public string Name = "Nivel";
        public string Hint = "";
        public int Energy;
        public int ParFlips;
        public float ParTime;
        /// <summary>Segundos disponibles; 0 si el nivel no es contrarreloj.</summary>
        public float TimeLimit;

        public readonly int Width;
        public readonly int Height;
        public readonly char[,] Map;
        public readonly List<ZoneSpec> Zones = new List<ZoneSpec>();
        public readonly List<MoverSpec> Movers = new List<MoverSpec>();
        public readonly List<LaserSpec> Lasers = new List<LaserSpec>();

        public LevelSpec(int width, int height = RoomHeight)
        {
            Width = width;
            Height = height;
            Map = new char[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    Map[x, y] = x == 0 || x == width - 1 || y <= 1 || y >= height - 2 ? Solid : Empty;
        }

        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public char At(int x, int y) => Inside(x, y) ? Map[x, y] : Solid;

        public bool Find(char symbol, out int fx, out int fy)
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (Map[x, y] == symbol) { fx = x; fy = y; return true; }
            fx = fy = -1;
            return false;
        }

        public int Count(char symbol)
        {
            int n = 0;
            foreach (char c in Map) if (c == symbol) n++;
            return n;
        }
    }
}
