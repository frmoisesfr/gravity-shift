using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Una partida en curso: reloj, cristales, vórtice, muerte, reinicio y victoria.</summary>
    public sealed class LevelSession : MonoBehaviour
    {
        [SerializeField] GameSettings settings;
        [SerializeField] Robot robot;
        [SerializeField] GameInput input;

        LevelSpec spec;
        float vortexLeft;
        int lastTick;
        bool checkStuck;

        public Level Level { get; private set; }
        public int Crystals { get; private set; }
        public float Elapsed { get; private set; }
        public float VortexLeft => vortexLeft;
        public bool Running { get; private set; }
        public float TimeLeft => Mathf.Max(0, Level.timeLimit - Elapsed);

        public event Action Changed, Restarted, Won;
        /// <summary>true si se acabó el tiempo.</summary>
        public event Action<bool> Lost;
        public event Action<string> Message;
        /// <summary>El analizador confirma que ya no se puede ganar.</summary>
        public event Action Stuck;

        void Awake()
        {
            robot.Died += OnDied;
            robot.Collected += OnCollected;
            robot.ReachedExit += OnExit;
            robot.Gravity.Flipped += () => { WorldFx.SetGravity(robot.Gravity.Sign); checkStuck = true; };
            robot.Gravity.Denied += OnDenied;
            input.Flip += robot.Gravity.FlipGravity;
        }

        public void Load(Level level)
        {
            Level = level;
            spec = level.ToSpec();
            Prepare();
        }

        public void Unload()
        {
            Running = false;
            StopAllCoroutines();
            EndVortex();
            Level = null;
            robot.gameObject.SetActive(false);
            Decor.Watched = null;
        }

        void Prepare()
        {
            StopAllCoroutines();
            EndVortex();
            Crystals = 0;
            Elapsed = 0;
            lastTick = 0;
            checkStuck = false;
            Level.ResetLevel();
            robot.gameObject.SetActive(true);
            robot.Controllable = false;
            robot.Spawn(Level.Spawn.transform.position, Level.energy, -1);
            Decor.Watched = robot.View.transform;
            WorldFx.SetGravity(-1);
            Changed?.Invoke();
        }

        public void Begin()
        {
            Running = true;
            robot.Controllable = true;
        }

        public void Restart()
        {
            if (Level == null) return;
            Prepare();
            Begin();
            Restarted?.Invoke();
        }

        void FixedUpdate()
        {
            if (Level == null || !Running) return;
            float dt = Time.fixedDeltaTime;
            Level.Tick(dt);
            robot.Tick(dt, input.Move);
            if (!Running || !robot.Alive) return;

            Elapsed += dt;
            if (vortexLeft > 0)
            {
                vortexLeft -= dt;
                if (vortexLeft <= 0) EndVortex();
            }
            if (Level.timeLimit > 0) Countdown();
            if (checkStuck && robot.Motor.Grounded && robot.Gravity.Energy == 0 && vortexLeft <= 0) CheckStuck();
        }

        void Countdown()
        {
            int second = Mathf.CeilToInt(TimeLeft);
            if (second != lastTick && second <= 5 && second > 0) Sfx.Play(Sound.Tick, second <= 3 ? 1.4f : 1);
            lastTick = second;
            if (TimeLeft > 0) return;
            Running = false;
            timeout = true;
            robot.Kill();
        }

        bool timeout;

        void OnDied()
        {
            Running = false;
            EndVortex();
            WorldFx.Punch(1);
            WorldFx.Slow(0.18f, 0.15f);
            bool byTime = timeout;
            timeout = false;
            StartCoroutine(After(0.75f, () => Lost?.Invoke(byTime)));
        }

        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        void OnCollected(Pickup pickup)
        {
            switch (pickup.kind)
            {
                case PickupKind.Crystal:
                    Crystals++;
                    Sfx.Play(Sound.Crystal, 1 + Crystals * 0.06f);
                    robot.View.SetMood(Mood.Happy, 0.7f);
                    if (Crystals >= Level.CrystalCount)
                    {
                        Level.Exit.Unlock();
                        WorldFx.Punch(0.5f);
                        Message?.Invoke("¡Salida abierta!");
                    }
                    break;
                case PickupKind.Cell:
                    robot.Gravity.AddEnergy(1);
                    Sfx.Play(Sound.Cell);
                    Message?.Invoke("+1 cambio");
                    break;
                case PickupKind.Vortex:
                    StartVortex();
                    break;
            }
            Changed?.Invoke();
        }

        void StartVortex()
        {
            vortexLeft = settings.vortexSeconds;
            robot.Gravity.FreeFlips = true;
            robot.View.SetMood(Mood.Happy, 2);
            WorldFx.SetVortex(true);
            WorldFx.Punch(1);
            WorldFx.Wave(robot.Motor.Position);
            Sfx.Play(Sound.Vortex);
            Sfx.SetMusicPitch(1.18f);
            Message?.Invoke("¡VÓRTICE! Cambios gratis");
        }

        void EndVortex()
        {
            vortexLeft = 0;
            robot.Gravity.FreeFlips = false;
            WorldFx.SetVortex(false);
            Sfx.SetMusicPitch(1);
        }

        void OnExit(ExitDoor door)
        {
            if (!door.Open)
            {
                Message?.Invoke($"Te faltan {Level.CrystalCount - Crystals} cristales");
                Sfx.Play(Sound.Denied);
                return;
            }
            Running = false;
            robot.Leave(door.PortalCenter);
            EndVortex();
            Sfx.Play(Sound.Win);
            Vfx.Play(VfxKind.Win, door.PortalCenter);
            WorldFx.Punch(0.8f);
            StartCoroutine(After(1.05f, () => Won?.Invoke()));
        }

        void OnDenied(bool noEnergy)
        {
            Sfx.Play(Sound.Denied);
            Message?.Invoke(noEnergy ? "Sin energía para cambiar" : "Aquí la gravedad está bloqueada");
        }

        void CheckStuck()
        {
            checkStuck = false;
            var taken = new HashSet<(int, int)>();
            foreach (Pickup p in Level.Pickups)
                if (p.Taken) taken.Add((Mathf.FloorToInt(p.transform.position.x), Mathf.FloorToInt(p.transform.position.y)));
                else if (p.kind == PickupKind.Vortex) return; // todavía puede conseguir cambios gratis
            Vector2 at = robot.Motor.Position;
            SolverResult result = LevelSolver.Solve(spec, 0, Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), robot.Gravity.Sign, taken);
            if (!result.Solved) Stuck?.Invoke();
        }
    }
}
