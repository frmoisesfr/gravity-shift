using System;
using UnityEngine;

namespace GravityShift
{
    /// <summary>Ciclo de vida del robot: aparece, muere y sale del nivel.</summary>
    public sealed class Robot : MonoBehaviour
    {
        [SerializeField] GravityController gravity;
        [SerializeField] RobotMotor motor;
        [SerializeField] RobotView view;

        public GravityController Gravity => gravity;
        public RobotMotor Motor => motor;
        public RobotView View => view;
        public bool Alive { get; private set; }
        public bool Controllable { get; set; }

        public event Action Died;
        public event Action<Pickup> Collected;
        public event Action<ExitDoor> ReachedExit;

        void Awake()
        {
            motor.Crushed += Kill;
            motor.Landed += OnLanded;
            gravity.Flipped += OnFlipped;
        }

        public void Spawn(Vector2 position, int energy, int sign)
        {
            gravity.ResetTo(energy, sign);
            gravity.Active = true;
            motor.Teleport(position);
            Alive = true;
            view.OnSpawn();
        }

        public void Tick(float dt, float input)
        {
            if (!Alive) return;
            motor.Tick(dt, Controllable ? input : 0);
            if (Alive) motor.Touch(this);
        }

        public void Kill()
        {
            if (!Alive) return;
            Alive = false;
            gravity.Active = false;
            view.OnDeath();
            Vfx.Play(VfxKind.Death, motor.Position);
            Sfx.Play(Sound.Death);
            Died?.Invoke();
        }

        public void Collect(Pickup pickup) => Collected?.Invoke(pickup);

        public void Reach(ExitDoor door)
        {
            if (Alive) ReachedExit?.Invoke(door);
        }

        /// <summary>Detiene al robot y lo absorbe el portal.</summary>
        public void Leave(Vector2 portal)
        {
            Alive = false;
            gravity.Active = false;
            view.OnExit(portal);
        }

        void OnFlipped()
        {
            motor.Kick();
            view.OnFlip();
            Vfx.Play(gravity.Sign > 0 ? VfxKind.FlipUp : VfxKind.FlipDown, motor.Position);
            Sfx.Play(gravity.Sign > 0 ? Sound.FlipUp : Sound.FlipDown);
            WorldFx.Wave(motor.Position);
        }

        void OnLanded(float speed)
        {
            view.OnLand(speed);
            if (speed < 5) return;
            Vector2 feet = motor.Position + new Vector2(0, gravity.EffectiveSign * motor.HalfSize.y);
            Vfx.Play(VfxKind.Land, feet, gravity.EffectiveSign > 0 ? 180 : 0);
            Sfx.Play(Sound.Land, UnityEngine.Random.Range(0.9f, 1.1f), Mathf.InverseLerp(3, 15, speed));
        }
    }
}
