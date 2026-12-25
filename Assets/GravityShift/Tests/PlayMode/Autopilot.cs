using System.Collections;
using System.Collections.Generic;
using GravityShift.Core;
using UnityEngine;

namespace GravityShift.Tests
{
    /// <summary>Juega un nivel con los mandos reales siguiendo el camino del analizador.</summary>
    public sealed class Autopilot
    {
        readonly GameApp app;
        readonly Level level;
        readonly LevelSpec spec;
        readonly List<SolverStep> path;
        int index;

        public bool Won { get; private set; }
        public bool Failed { get; private set; }
        public string Report { get; private set; } = "";

        public Autopilot(GameApp app)
        {
            this.app = app;
            level = app.Session.Level;
            spec = level.ToSpec();
            path = LevelSolver.Solve(spec, level.energy).Path;
        }

        public IEnumerator Run(float maxSeconds)
        {
            app.Session.Won += OnWon;
            app.Session.Lost += OnLost;
            index = 1;
            var step = new WaitForFixedUpdate();
            while (!Won && !Failed)
            {
                if (app.Session.Running) app.Input.Override = Decide();
                if (app.Session.Elapsed > maxSeconds) { Failed = true; Report = "atascado"; }
                yield return step;
            }
            app.Input.Override = null;
            app.Session.Won -= OnWon;
            app.Session.Lost -= OnLost;
            Vector2 p = app.Robot.Motor.Position;
            SolverStep s = path[Mathf.Min(index, path.Count - 1)];
            Report += $" en ({p.x:0.0},{p.y:0.0}) t={app.Session.Elapsed:0.0}s, paso {index}/{path.Count} {s.Kind}→({s.X},{s.Y})";
        }

        void OnWon() => Won = true;
        void OnLost(bool byTime) { Failed = true; Report = byTime ? "sin tiempo" : "muerto"; }

        float Decide()
        {
            RobotMotor motor = app.Robot.Motor;
            Vector2 p = motor.Position;
            int cy = Mathf.FloorToInt(p.y);
            while (index < path.Count && Done(path[index], p, cy, motor.Grounded)) index++;
            if (index >= path.Count) return Mathf.Sign(level.Exit.transform.position.x - p.x);

            SolverStep s = path[index];
            float dx = s.X + 0.5f - p.x;
            switch (s.Kind)
            {
                case StepKind.Flip:
                    if (app.Robot.Gravity.Sign == s.Gravity) return Center(dx);
                    if (Mathf.Abs(dx) > 0.15f || !motor.Grounded) return Center(dx);
                    app.Robot.Gravity.FlipGravity();
                    return 0;
                case StepKind.Ride:
                    return Center(dx);
                default:
                    return Walk(s, p, dx, motor);
            }
        }

        bool Done(SolverStep s, Vector2 p, int cy, bool grounded)
        {
            float dx = Mathf.Abs(s.X + 0.5f - p.x);
            if (s.Kind == StepKind.Flip) return app.Robot.Gravity.Sign == s.Gravity && grounded && cy == s.Y;
            if (s.Kind == StepKind.Ride) return cy == s.Y;
            bool fell = s.Y != s.EntryY;
            bool last = index + 1 >= path.Count || path[index + 1].Kind != StepKind.Walk;
            if (fell || last) return dx < 0.2f && grounded && cy == s.Y;
            return dx < 0.45f;
        }

        static float Center(float dx) => Mathf.Abs(dx) < 0.06f ? 0 : Mathf.Clamp(dx * 5, -1, 1);

        float Walk(SolverStep s, Vector2 p, float dx, RobotMotor motor)
        {
            float d = Mathf.Sign(dx);
            foreach (LaserBeam l in level.Lasers)
            {
                float ahead = (l.transform.position.x - p.x) * d;
                if (ahead > 0.55f && ahead < 1.5f && (l.Lit || l.TimeToChange(level.Clock) < 0.6f)) return 0;
            }

            int pull = app.Robot.Gravity.EffectiveSign;
            MovingPlatform on = motor.Platform;
            if (on != null && on.travel.y == 0)
            {
                // Sobre la plataforma: se avanza hasta su borde y se espera a tocar tierra.
                float left = on.CurrentX, right = left + on.width;
                if (OverTrack(s.X, s.EntryY + pull))
                {
                    float limit = d > 0 ? right - 0.5f : left + 0.5f;
                    return (limit - p.x) * d > 0.05f ? Center(dx) : 0;
                }
                float gap = d > 0 ? s.X - right : left - (s.X + 1);
                if (gap < 0.45f) return d;
                return Center((d > 0 ? right - 0.5f : left + 0.5f) - p.x);
            }
            if (OverTrack(s.X, s.EntryY + pull) && motor.Grounded)
            {
                MovingPlatform m = Under(s.X + 0.5f, s.EntryY + pull);
                if (m == null) return Center(s.X + 0.5f - d - p.x);
            }
            if (on == null && motor.Grounded)
                foreach (MovingPlatform m in level.Platforms)
                {
                    // Montacargas: se espera en el borde hasta que está a la altura del suelo.
                    bool shaft = m.travel.y != 0 && s.X + 0.5f > m.CurrentX && s.X + 0.5f < m.CurrentX + m.width;
                    if (shaft && Mathf.Abs(m.transform.position.y - (pull < 0 ? s.EntryY : s.EntryY + 1)) > 0.1f) return Center(s.X + 0.5f - d - p.x);
                }
            bool stop = index + 1 >= path.Count ? false : path[index + 1].Kind != StepKind.Walk || s.Y != s.EntryY;
            return stop ? Mathf.Clamp(dx * 5, -1, 1) : d;
        }

        bool OverTrack(int x, int y)
        {
            foreach (MoverSpec m in spec.Movers)
                if (m.Dy == 0 && m.Y == y && x >= m.X + Mathf.Min(0, m.Dx) && x < m.X + m.Width + Mathf.Max(0, m.Dx)) return true;
            return false;
        }

        MovingPlatform Under(float x, int y)
        {
            foreach (MovingPlatform m in level.Platforms)
                if (m.travel.y == 0 && Mathf.Abs(m.transform.position.y - (y + 0.5f)) < 1.1f && x > m.CurrentX + 0.3f && x < m.CurrentX + m.width - 0.3f) return m;
            return null;
        }
    }
}
