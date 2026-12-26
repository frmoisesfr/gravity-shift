using System;
using UnityEngine;

namespace GravityShift
{
    /// <summary>
    /// Movimiento del cuerpo en 3D. Calcula una pose completa cada fotograma (carrera, frenada, caída,
    /// voltereta, aterrizaje, celebración y gestos en reposo) y la mezcla con la anterior. Codos y
    /// rodillas se doblan solos para llegar a donde van manos y pies.
    /// El modelo mira hacia -Z (la cámara). Los pies pisan en y = <see cref="groundY"/>.
    /// </summary>
    public sealed class RobotBody : MonoBehaviour
    {
        [Serializable]
        public sealed class Limb
        {
            public Transform upper, lower, end;
            [Tooltip("Largo del tramo de arriba y del de abajo")] public float a = 0.115f, b = 0.115f;
        }

        /// <summary>Lo que hace el robot en este fotograma.</summary>
        public struct Motion
        {
            /// <summary>Velocidad en pantalla; positiva hacia la derecha.</summary>
            public float speed;
            /// <summary>1 de pie en el suelo, -1 en el techo.</summary>
            public float upright;
            /// <summary>Velocidad de caída a favor de la gravedad.</summary>
            public float fall;
            public bool grounded, cheer;
        }

        [Header("Piezas")]
        [SerializeField] Transform turn;
        [SerializeField] Transform chest;
        [SerializeField] Transform head;
        [Tooltip("Izquierdo y derecho, vistos de frente")] [SerializeField] Limb[] arms, legs;

        [Header("Medidas")]
        [SerializeField] float groundY = -0.43f;
        [SerializeField] float ankle = 0.09f;
        [SerializeField] float hipHeight = 0.27f;
        [SerializeField] float hipWidth = 0.075f;
        [SerializeField] float chestLift = 0.1f;
        [SerializeField] Vector3 shoulder = new Vector3(0.165f, 0.06f, 0);

        [Header("Carrera")]
        [Tooltip("Distancia que recorre en dos pasos, parado y a toda velocidad")] [SerializeField] Vector2 stride = new Vector2(0.75f, 1.75f);
        [SerializeField] float topSpeed = 5.5f;
        [SerializeField] float footReach = 0.17f;
        [SerializeField] float footLift = 0.15f;
        [Tooltip("Giro del cuerpo hacia donde va, en grados: quieto y corriendo")] [SerializeField] Vector2 turnAngle = new Vector2(24, 60);

        struct Pose
        {
            public Vector3 hips, chest, head;           // desplazamiento y dos giros
            public Vector3 handL, handR, footL, footR;  // manos desde el hombro; pies desde el suelo
            public float pitchL, pitchR, flick;          // punta del pie y muñeca al saludar

            public static Pose Mix(in Pose a, in Pose b, float t)
            {
                if (t <= 0.001f) return a;
                return new Pose
                {
                    hips = Vector3.LerpUnclamped(a.hips, b.hips, t), chest = Vector3.LerpUnclamped(a.chest, b.chest, t), head = Vector3.LerpUnclamped(a.head, b.head, t),
                    handL = Vector3.LerpUnclamped(a.handL, b.handL, t), handR = Vector3.LerpUnclamped(a.handR, b.handR, t),
                    footL = Vector3.LerpUnclamped(a.footL, b.footL, t), footR = Vector3.LerpUnclamped(a.footR, b.footR, t),
                    pitchL = Mathf.LerpUnclamped(a.pitchL, b.pitchL, t), pitchR = Mathf.LerpUnclamped(a.pitchR, b.pitchR, t), flick = Mathf.LerpUnclamped(a.flick, b.flick, t)
                };
            }
        }

        float run, air, tuck, skid, cheer, wave, gaze, phase, facing = 1, yaw, still, clock;
        float crouch, crouchVelocity, lean, leanVelocity, lastSpeed, push, airTime;
        int fidget;

        /// <summary>Cada vez que un pie toca el suelo.</summary>
        public event Action Stepped;
        /// <summary>Al empezar a derrapar para dar la vuelta.</summary>
        public event Action Skidded;

        /// <summary>1 si mira a la derecha de la pantalla, -1 a la izquierda.</summary>
        public float Facing => facing;
        /// <summary>Segundos que lleva quieto.</summary>
        public float Still => still;
        /// <summary>Está saludando.</summary>
        public bool Waving => wave > 0.5f;
        /// <summary>Derrape, de 0 a 1.</summary>
        public float Skid => skid;
        /// <summary>Hacia dónde mira en reposo, de -1 a 1.</summary>
        public float Gaze => gaze;

        public void ResetPose()
        {
            run = air = tuck = skid = cheer = wave = gaze = still = crouch = crouchVelocity = lean = leanVelocity = lastSpeed = push = airTime = 0;
            facing = 1;
            yaw = float.NaN;
        }

        /// <summary>Impacto contra el suelo: dobla las rodillas.</summary>
        public void Land(float force) => crouchVelocity -= Mathf.Lerp(0.6f, 3.4f, force);

        /// <summary>Voltereta al cambiar la gravedad.</summary>
        public void Somersault() { tuck = 1; airTime = 0; still = 0; }

        static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));

        public void Tick(in Motion m, float dt)
        {
            clock += dt;
            float pace = Mathf.Clamp01(Mathf.Abs(m.speed) / topSpeed);
            bool moving = Mathf.Abs(m.speed) > 0.35f;

            // Aceleración suavizada: inclina el cuerpo al arrancar, frenar y dar la vuelta.
            float change = Mathf.Clamp((m.speed - lastSpeed) / dt / 60, -1, 1);
            lastSpeed = m.speed;
            push = Damp(push, change, 16, dt);
            bool braking = m.grounded && moving && push * m.speed < 0 && Mathf.Abs(push) > 0.35f && pace > 0.25f;
            if (braking && skid < 0.05f) Skidded?.Invoke();
            skid = Damp(skid, braking ? 1 : 0, braking ? 30 : 9, dt);
            if (moving && !braking) facing = Mathf.Sign(m.speed);

            run = Damp(run, m.grounded && moving ? Mathf.Clamp01(pace * 1.6f) : 0, 16, dt);
            air = Damp(air, m.grounded ? 0 : 1, m.grounded ? 24 : 13, dt);
            airTime = m.grounded ? 0 : airTime + dt;
            tuck = Mathf.MoveTowards(tuck, 0, dt / 0.34f);
            cheer = Damp(cheer, m.cheer ? 1 : 0, 14, dt);
            still = m.grounded && !moving && !m.cheer ? still + dt : 0;
            Fidget(dt);
            Ease.Spring(ref crouch, ref crouchVelocity, 300, 19, 0, dt);
            Ease.Spring(ref lean, ref leanVelocity, 190, 17, (Mathf.Abs(m.speed) / topSpeed * 9 + Mathf.Max(0, push * facing) * 14 - skid * 20) * 190, dt);

            // El giro va por el camino corto pasando por delante de la cámara.
            float way = facing * (m.upright >= 0 ? 1 : -1);
            float aim = -way * Mathf.Lerp(turnAngle.x, turnAngle.y, Mathf.Max(run, air * 0.75f)) * (1 - 0.75f * cheer) * (1 - 0.6f * wave);
            yaw = float.IsNaN(yaw) ? aim : Damp(yaw, aim, 15, dt);
            turn.localRotation = Quaternion.Euler(0, yaw, 0);

            Pose pose = Idle();
            if (run > 0.001f) pose = Pose.Mix(pose, Run(pace, m, dt), run);
            if (skid > 0.001f) pose = Pose.Mix(pose, Brake(), skid * (1 - air));
            if (air > 0.001f) pose = Pose.Mix(pose, Air(m), air);
            if (cheer > 0.001f) pose = Pose.Mix(pose, Cheer(), cheer);
            if (tuck > 0.001f) pose = Pose.Mix(pose, Tucked(), Mathf.Clamp01(Mathf.Sin(tuck * Mathf.PI) * 1.25f));
            Apply(pose, m);
        }

        // ---------- Gestos en reposo ----------

        // Cada pocos segundos hace algo distinto: mira alrededor, saluda o marca el ritmo con el pie.
        void Fidget(float dt)
        {
            const float Every = 4.2f;
            float t = still % Every;
            int turnNumber = Mathf.FloorToInt(still / Every);
            fidget = still < 2 || t < 1.7f ? 0 : 1 + turnNumber % 3;
            wave = Damp(wave, fidget == 1 ? 1 : 0, 10, dt);
            gaze = Damp(gaze, fidget == 2 ? (t < 2.9f ? 1 : -1) : 0, 7, dt);
        }

        // ---------- Poses ----------

        Pose Idle()
        {
            float breath = Mathf.Sin(clock * 2.6f), sway = Mathf.Sin(clock * 1.3f);
            float tap = fidget == 3 ? Mathf.Max(0, Mathf.Sin(clock * 13)) : 0;
            var p = new Pose
            {
                hips = new Vector3(sway * 0.012f, breath * 0.006f - 0.006f, 0),
                chest = new Vector3(breath * 1.6f - 2, gaze * -10, sway * -2.2f),
                head = new Vector3(-breath * 1.2f + 2, gaze * -30, sway * 2.6f + (fidget == 3 ? 5 : 0)),
                handL = new Vector3(-0.075f, -0.165f + breath * 0.007f, -0.035f),
                handR = new Vector3(0.075f, -0.165f + breath * 0.007f, -0.035f),
                footL = new Vector3(-0.012f, 0, 0.012f), footR = new Vector3(0.016f, 0, -0.018f),
                pitchR = tap * 20
            };
            if (wave > 0.01f)
            {
                float flap = Mathf.Sin(clock * 13);
                p.handR = Vector3.Lerp(p.handR, new Vector3(0.17f + flap * 0.03f, 0.10f, -0.08f), wave);
                p.flick = flap * 22 * wave;
                p.head.z += -6 * wave;
                p.chest.z += 3 * wave;
            }
            return p;
        }

        /// <summary>Recorrido de un pie en un ciclo: apoyo hacia atrás, talón arriba y zancada.</summary>
        Vector3 Foot(float cycle, float pace, float ground, out float pitch)
        {
            cycle -= Mathf.Floor(cycle);
            float reach = Mathf.Lerp(0.07f, footReach, pace), lift = Mathf.Lerp(0.04f, footLift, pace);
            if (cycle < ground)
            {
                float k = cycle / ground;
                pitch = Mathf.Lerp(16, 0, Mathf.Clamp01(k * 4)) - 34 * Mathf.Clamp01(k * 2 - 1) * pace;
                return new Vector3(0, 0.03f * Mathf.Clamp01(k * 2 - 1) * pace, Mathf.Lerp(-reach, reach, k));
            }
            float s = (cycle - ground) / (1 - ground);
            float along = -Mathf.Cos(Mathf.PI * s) * reach;          // de atrás hacia delante
            float kick = Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.72f)); // el talón sube pronto
            pitch = Mathf.Lerp(-34, 16, Mathf.SmoothStep(0, 1, s)) * pace - 46 * kick * (1 - s) * pace;
            return new Vector3(0, kick * lift, -along + 0.035f * kick * (1 - s));
        }

        Pose Run(float pace, in Motion m, float dt)
        {
            float length = Mathf.Lerp(stride.x, stride.y, pace), before = phase;
            phase = Mathf.Repeat(phase + Mathf.Abs(m.speed) * dt / length, 1);
            if (m.grounded && ((before < 0.5f) != (phase < 0.5f))) Stepped?.Invoke();
            float ground = Mathf.Lerp(0.55f, 0.32f, pace);
            float turnWave = Mathf.Cos(phase * 2 * Mathf.PI);
            // Dos botes por ciclo: baja al apoyar y flota entre zancadas.
            float bob = -Mathf.Cos((phase * 2 - ground * 0.9f) * 2 * Mathf.PI);
            var p = new Pose
            {
                hips = new Vector3(0, (bob * 0.034f + 0.012f) * pace, 0),
                chest = new Vector3(0, turnWave * -15 * pace, turnWave * 3),
                head = new Vector3(bob * -3 * pace, turnWave * 9 * pace, turnWave * -2),
                footL = Foot(phase, pace, ground, out float a),
                footR = Foot(phase + 0.5f, pace, ground, out float b),
                pitchL = a, pitchR = b
            };
            // Los brazos van al contrario que las piernas y con el codo doblado.
            p.handL = Arm(-1, -turnWave, pace);
            p.handR = Arm(1, turnWave, pace);
            return p;
        }

        static Vector3 Arm(float side, float swing, float pace)
        {
            float front = Mathf.Max(0, swing);
            return new Vector3(side * (0.055f - front * 0.03f), -0.135f + front * 0.13f * pace, -0.03f - swing * 0.15f * Mathf.Lerp(0.4f, 1, pace));
        }

        Pose Brake() => new Pose
        {
            hips = new Vector3(0, -0.045f, 0.05f), chest = new Vector3(10, 0, 0), head = new Vector3(-12, 0, 0),
            handL = new Vector3(-0.15f, 0.02f, -0.06f), handR = new Vector3(0.15f, -0.02f, 0.08f),
            footL = new Vector3(0, 0, -0.15f), footR = new Vector3(0, 0, -0.05f), pitchL = 14, pitchR = 6
        };

        Pose Air(in Motion m)
        {
            // Sube los brazos con el viento; en gravedad baja se mueve como en el agua.
            float speed = Mathf.Clamp01(m.fall / 11), flap = Mathf.Sin(clock * Mathf.Lerp(5, 19, speed));
            float kick = Mathf.Sin(clock * Mathf.Lerp(4, 9, speed));
            return new Pose
            {
                hips = new Vector3(0, 0.03f, 0),
                chest = new Vector3(4, 0, 0), head = new Vector3(Mathf.Lerp(-4, 9, speed), 0, flap * 1.5f),
                handL = new Vector3(-0.155f, Mathf.Lerp(0.0f, 0.12f, speed) + flap * 0.022f, -0.05f),
                handR = new Vector3(0.155f, Mathf.Lerp(0.02f, 0.12f, speed) - flap * 0.022f, 0.03f),
                footL = new Vector3(-0.01f, 0.06f + kick * 0.018f, -0.085f), footR = new Vector3(0.01f, 0.035f - kick * 0.018f, 0.10f),
                pitchL = 4, pitchR = -42
            };
        }

        Pose Tucked() => new Pose
        {
            hips = new Vector3(0, 0.05f, 0.02f), chest = new Vector3(-26, 0, 0), head = new Vector3(-14, 0, 0),
            handL = new Vector3(-0.045f, -0.12f, -0.16f), handR = new Vector3(0.045f, -0.12f, -0.16f),
            footL = new Vector3(0, 0.15f, -0.11f), footR = new Vector3(0, 0.13f, -0.09f), pitchL = -20, pitchR = -20
        };

        Pose Cheer()
        {
            float hop = Mathf.Abs(Mathf.Sin(clock * 8.5f));
            return new Pose
            {
                hips = new Vector3(0, hop * 0.06f, 0), chest = new Vector3(7, 0, 0), head = new Vector3(8, 0, Mathf.Sin(clock * 8.5f) * 5),
                handL = new Vector3(-0.165f, 0.11f + hop * 0.025f, -0.09f), handR = new Vector3(0.165f, 0.11f + hop * 0.025f, -0.09f),
                footL = new Vector3(-0.015f, hop * 0.05f, 0), footR = new Vector3(0.015f, hop * 0.05f, 0), pitchL = -hop * 22, pitchR = -hop * 22
            };
        }

        // ---------- Colocación ----------

        void Apply(in Pose p, in Motion m)
        {
            float planted = 1 - Mathf.Max(air, tuck);
            // Al aterrizar bajan las caderas y los pies se quedan en su sitio.
            float drop = Mathf.Clamp(crouch, -0.13f, 0.05f);
            Quaternion body = Quaternion.Euler(-lean, 0, 0);
            Vector3 hips = new Vector3(p.hips.x, groundY + hipHeight + p.hips.y + drop, p.hips.z);
            Quaternion chestTurn = body * Quaternion.Euler(p.chest + new Vector3(drop * 130, 0, 0));
            Vector3 chestAt = hips + chestTurn * new Vector3(0, chestLift, 0);
            chest.localPosition = chestAt;
            chest.localRotation = chestTurn;

            // La cabeza contrarresta el cuerpo para no perder de vista el camino ni la cámara.
            float toCamera = -yaw * 0.38f * Mathf.Max(run, air);
            head.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(chestTurn), 0.65f) * Quaternion.Euler(p.head + new Vector3(drop * -60, toCamera, 0));

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                Vector3 from = chestAt + chestTurn * new Vector3(shoulder.x * side, shoulder.y, shoulder.z);
                Vector3 hand = from + body * ((i == 0 ? p.handL : p.handR) + new Vector3(side * -drop * 0.5f, -drop * 0.7f, 0));
                Solve(arms[i], from, hand, new Vector3(side * 0.9f, -0.35f, 0.9f), null, i == 0 ? 0 : p.flick);

                Vector3 hip = hips + new Vector3(hipWidth * side, 0, 0);
                Vector3 foot = (i == 0 ? p.footL : p.footR) + new Vector3(hipWidth * side, groundY + ankle, 0);
                Solve(legs[i], hip, foot, new Vector3(side * 0.18f, 0, -1), Quaternion.Euler(i == 0 ? p.pitchL : p.pitchR, side * -9 * planted, 0), 0);
            }
        }

        /// <summary>Dobla una extremidad de dos tramos para que su extremo llegue al punto pedido.</summary>
        static void Solve(Limb limb, Vector3 root, Vector3 target, Vector3 pole, Quaternion? endTurn, float flick)
        {
            Vector3 line = target - root;
            float length = Mathf.Clamp(line.magnitude, 0.03f, limb.a + limb.b - 0.001f);
            Vector3 along = line.sqrMagnitude > 1e-8f ? line.normalized : Vector3.down;
            Vector3 bend = Vector3.ProjectOnPlane(pole, along).normalized;
            float cos = Mathf.Clamp((limb.a * limb.a + length * length - limb.b * limb.b) / (2 * limb.a * length), -1, 1);
            Vector3 joint = root + limb.a * (along * cos + bend * Mathf.Sqrt(1 - cos * cos));
            Vector3 tip = root + along * length;
            limb.upper.localPosition = root;
            limb.upper.localRotation = Quaternion.LookRotation(Vector3.Cross(joint - root, bend + along * 0.01f), root - joint);
            limb.lower.localPosition = joint;
            limb.lower.localRotation = Quaternion.LookRotation(Vector3.Cross(tip - joint, bend + along * 0.01f), joint - tip);
            limb.end.localPosition = tip;
            // Las manos siguen al antebrazo con el pulgar hacia delante; los pies llevan su propio giro.
            Vector3 reach = (tip - joint).normalized;
            limb.end.localRotation = endTurn ?? Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(0, -0.35f, 1), reach), -reach) * Quaternion.Euler(0, 0, flick);
        }
    }
}
