namespace GravityShift.Core
{
    /// <summary>Estrellas: llegar a la salida, ahorrar energía y ser rápido.</summary>
    public static class ScoreRules
    {
        public static int Stars(int flips, float seconds, int parFlips, float parTime, out bool saver, out bool fast)
        {
            saver = flips <= parFlips;
            fast = seconds <= parTime;
            return 1 + (saver ? 1 : 0) + (fast ? 1 : 0);
        }

        /// <summary>Puntos de una sala generada: base por profundidad más bonificación por estrellas.</summary>
        public static int EndlessPoints(int depth, int stars) => 50 + depth * 10 + stars * 25;
    }
}
