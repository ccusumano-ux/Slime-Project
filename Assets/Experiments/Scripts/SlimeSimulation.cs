using System;
using System.Collections.Generic;

namespace SlimeDodgeGPT
{
    // Fixed-step arena, in pixels and seconds. Y increases down from the top.
    public sealed class SlimeSimulation
    {
        public sealed class Player
        {
            public float x = 480, y = 470, vx, vy, dense, cooldown, invuln;
            public float faceY, lean, leanRate, ripple, rippleRate;
            public int hp = 3;
            public bool grounded = true;
        }

        public sealed class Platform
        {
            public float x, top, y = 470, w = 160, h = 32, rise, sink = float.PositiveInfinity;
            public bool active, dust, retiring;
        }

        public sealed class Hazard
        {
            public string type;
            public float x, y, vx, vy, warning, life, age, lane = float.NaN;
        }

        public struct SimEvent
        {
            public string type;
            public float x, y;
        }

        public readonly Player player = new Player();
        public readonly List<Platform> platforms = new List<Platform>(3);
        public readonly List<Hazard> hazards = new List<Hazard>(40);
        public readonly List<SimEvent> events = new List<SimEvent>(8);
        public float runSpeed = 390, jumpSpeed = 795, plungeSpeed = 900, interval;
        public float[] anchorX = { 92, 282, 450, 642, 865 };
        public float[] anchorY = { 348, 360, 238, 360, 329 };
        // Every triple includes anchor 1 or 3. Raise the high ledge last.
        private static readonly int[,] Layouts = {
            {0,1,2}, {0,1,3}, {0,1,4}, {0,3,2}, {0,3,4},
            {1,3,2}, {1,4,2}, {1,3,4}, {3,4,2}
        };
        private int lastLayout = -1;
        public string recharge;
        public Func<double> random;
        public float attackInterval=1.27f;
        public float time, nextRise = 4.6f, nextAttack = .38f, nextSpikes = 9, grace, buffer;
        public int cycle, score, blocks, wave;
        public bool dead, refunded, jumpHeld, denseHeld, plunging;
        private double elapsed;
        private static readonly string[] Intro = { "fireball", "arrow", "pickaxe", "arrow", "fireball" };
        private static readonly string[] Mix = { "arrow", "fireball", "pickaxe" };

        public SlimeSimulation(string recharge = "classic")
        {
            this.recharge = recharge;
            interval = recharge == "quick" ? 3 : 4;
            random = new Random().NextDouble;
        }

        private void Emit(string type, Hazard source = null)
        {
            events.Add(new SimEvent { type = type, x = source?.x ?? player.x, y = source?.y ?? player.y });
        }

        private static float Ease(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        private void MovePlatforms()
        {
            if (time >= nextRise)
            {
                cycle++;
                int choices = Layouts.GetLength(0) - (lastLayout < 0 ? 0 : 1);
                int layout = Math.Min(choices - 1, (int)(random() * choices));
                if (lastLayout >= 0 && layout >= lastLayout) layout++;
                lastLayout = layout;
                platforms.Clear();
                for (int i = 0; i < 3; i++)
                {
                    int anchor = Layouts[layout, i];
                    platforms.Add(new Platform {
                        x = anchorX[anchor] - 80, top = anchorY[anchor],
                        rise = time + .55f + (i == 2 ? .85f : i * .17f)
                    });
                }
                nextRise = float.PositiveInfinity;
            }
            var p = player;
            for (int i = platforms.Count - 1; i >= 0; --i)
            {
                var a = platforms[i];
                float oldY = a.y;
                float up = (time - a.rise) / .78f;
                float down = (time - a.sink) / .95f;
                a.y = 470 - (470 - a.top) * Ease(up) * (1 - Ease(down));
                a.active = up > 0 && down < 1;
                a.dust = time < a.rise || (up < 1 && a.y > 415) || (down > 0 && a.y > 420);
                a.retiring = time > a.sink - .65f;
                if (a.active && p.grounded && Math.Abs(p.y - oldY) < .01f &&
                    p.x > a.x - 12 && p.x < a.x + a.w + 12) p.y = a.y;
                if (time >= a.sink + .95f) platforms.RemoveAt(i);
            }
        }

        // Absorb float rounding over up to 480 ticks of a four-second cooldown.
        private static float Decay(float value, float dt) => value <= dt + .00003f ? 0 : value - dt;

        public void Step(float dt, float move, bool jump, bool dense)
        {
            events.Clear();
            if (dead) return;
            if ((float)elapsed != time) elapsed = time;
            elapsed += dt;
            time = (float)elapsed;
            MovePlatforms();
            MovePlayer(dt, move, jump, dense);
            UpdateWaves();
            // Preserve spawn order when several objects contact the player on one tick.
            int kept = 0;
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                if (AdvanceHazard(h, dt)) hazards[kept++] = h;
            }
            hazards.RemoveRange(kept, hazards.Count - kept);
            score = (int)Math.Floor(10 * elapsed + .08335 * elapsed * elapsed) + 25 * blocks;
        }

        private void MovePlayer(float dt, float move, bool jump, bool dense)
        {
            var p = player;
            if (p.cooldown > 0 && Decay(p.cooldown, dt) == 0) Emit("ready");
            p.cooldown = Decay(p.cooldown, dt);
            p.dense = Decay(p.dense, dt);
            p.invuln = Decay(p.invuln, dt);
            buffer = jump && !jumpHeld ? .12f : Decay(buffer, dt);
            grace = p.grounded ? .1f : Decay(grace, dt);

            if (dense && !denseHeld && p.cooldown == 0)
            {
                p.dense = 1;
                p.cooldown = interval;
                refunded = false;
                if (!p.grounded)
                {
                    plunging = true;
                    grace = buffer = 0;
                    p.vy = Math.Max(plungeSpeed, p.vy);
                }
                Emit("dense");
            }
            if (buffer > 0 && grace > 0)
            {
                buffer = grace = 0;
                p.vy = -jumpSpeed;
                p.grounded = false;
                Emit("jump");
                if (!jump) p.vy *= .58f;
            }
            else if (!jump && jumpHeld && p.vy < 0) p.vy *= .58f;
            jumpHeld = jump;
            denseHeld = dense;

            float speed = p.dense > 0 ? 270 : runSpeed;
            float accel = (p.grounded ? 5200 : 3700) * dt;
            p.vx += Math.Max(-accel, Math.Min(accel, move * speed - p.vx));
            p.x += p.vx * dt;
            if (p.x < 24 || p.x > 936)
            {
                p.x = Math.Max(24, Math.Min(936, p.x));
                p.vx = 0;
            }
            bool apex = jump && Math.Abs(p.vy) < 115 && p.dense == 0;
            float gravity = apex ? 1050 : p.vy < 0 ? 2100 : p.dense > 0 ? 3800 : 2500;
            p.vy = Math.Min(1220, p.vy + gravity * dt);
            float surface = 470;
            foreach (var s in platforms)
                if (s.active && p.x > s.x - 12 && p.x < s.x + s.w + 12 && p.y <= s.y)
                    surface = Math.Min(surface, s.y);
            p.y += p.vy * dt;
            if (p.y >= surface)
            {
                p.y = surface;
                if (!p.grounded)
                {
                    p.rippleRate = Math.Min(11, p.vy * .013f);
                    Emit(plunging ? "slam" : "land");
                }
                plunging = false;
                p.grounded = true;
                p.vy = 0;
            }
            else p.grounded = false;

            float target = Math.Max(-.16f, Math.Min(.225f, p.vy / (p.vy > 0 ? 3600 : 4900)));
            float response = p.grounded ? 13 : plunging ? 40 : 29;
            p.faceY += (target - p.faceY) * (1 - (float)Math.Exp(-response * dt));
            p.leanRate += ((-p.vx * .032f - p.lean) * 310 - p.leanRate * 17) * dt;
            p.lean += p.leanRate * dt;
            p.rippleRate += (-p.ripple * 680 - p.rippleRate * 14) * dt;
            p.ripple += p.rippleRate * dt;
        }

        private void UpdateWaves()
        {
            float level = Math.Min(1, time / 90);
            if (time >= nextSpikes)
            {
                for (int x = 16; x < 960; x += 32)
                    hazards.Add(new Hazard { type = "spike", x = x, y = 454, warning = 2, life = 3 + 2 * level });
                foreach (var a in platforms) a.sink = time + 5.85f + 2 * level;
                nextSpikes += 18 - 5 * level;
                nextRise = nextSpikes - 4.4f;
                nextAttack = Math.Max(nextAttack, time + 2);
            }
            if (time >= nextAttack)
            {
                Attack(level);
                nextAttack += attackInterval - .65f * level;
            }
        }

        private bool AdvanceHazard(Hazard h, float dt)
        {
            bool spike = h.type == "spike";
            if (h.warning > 0)
            {
                h.warning = Decay(h.warning, dt);
                if (h.warning > 0) return true;
                if (!spike || h.x == 16) Emit("launch", h);
            }
            if (spike && (h.life -= dt) <= 0) return false;
            if (h.type == "pickaxe") h.vy += 720 * dt;
            h.age += dt;
            if (h.type == "fireball")
            {
                if (float.IsNaN(h.lane)) h.lane = h.y;
                h.y = h.lane + 2 * (float)Math.Sin(9 * h.age);
            }
            h.x += h.vx * dt;
            h.y += h.vy * dt;
            if (h.x < -48 || h.x > 1008 || h.y > 590) return false;
            var p = player;
            bool arrow = h.type == "arrow";
            if (Math.Abs(h.x - p.x) >= (arrow ? 22 : 32) ||
                Math.Abs(h.y - p.y + 16) >= (arrow ? 37 : 29)) return true;

            if (p.dense > 0)
            {
                if (!spike)
                {
                    if (recharge == "timed" && !refunded && p.dense >= .8f - .000001f)
                    {
                        p.cooldown -= 1;
                        refunded = true;
                        Emit("refund", h);
                    }
                    blocks++;
                    Emit("block", h);
                }
            }
            else if (p.invuln == 0)
            {
                p.hp--;
                p.invuln = 1;
                dead = p.hp == 0;
                Emit("hurt");
            }
            return spike;
        }

        private void Attack(float level)
        {
            var p = player;
            string type = wave < Intro.Length ? Intro[wave] : Mix[(int)(random() * 3)];
            wave++;
            var h = new Hazard { type = type, warning = .72f - .23f * level };
            hazards.Add(h);
            if (type == "arrow")
            {
                h.x = p.x;
                h.y = 28;
                h.vy = 600 + 200 * level;
                return;
            }
            h.x = p.x >= 480 ? 24 : 936;
            float target = 470;
            foreach (var s in platforms)
                if (s.active && Math.Abs(p.y - s.y) < Math.Abs(p.y - target)) target = s.y;
            target -= 20;
            if (type == "fireball")
            {
                h.y = target;
                h.vx = Math.Sign(p.x - h.x) * (480 + 160 * level);
            }
            else
            {
                float flight = 1.17f - .26f * level;
                h.y = target - 40;
                h.vx = (p.x - h.x) / flight;
                h.vy = (target - h.y) / flight - 360 * flight;
            }
        }
    }
}
