using System.Collections.Generic;
using UnityEngine;
using static ShadowWarrior.RigPoly;

namespace ShadowWarrior
{
    public enum RigStyle { Player, Grunt, Archer, Rusher, Shield, Caster, Boss }
    public enum RigWeapon { Sword, Dagger, Spear, Greatsword, Staff, Kusarigama, Gloves, Cleaver, Bow, CasterStaff, ShieldSword, GruntSword }

    /// <summary>Tư thế: tọa độ trong hệ nhân vật (chân ở y=0, mặt hướng +x, cao ~2). Tay/chân dùng IK.</summary>
    public struct Pose
    {
        public float hx, hy, lean, head, ffx, ffy, fbx, fby, hfx, hfy, hbx, hby, wa, wb, ext;

        public Pose W(float? hx = null, float? hy = null, float? lean = null, float? head = null,
                      float? ffx = null, float? ffy = null, float? fbx = null, float? fby = null,
                      float? hfx = null, float? hfy = null, float? hbx = null, float? hby = null,
                      float? wa = null, float? wb = null, float? ext = null)
        {
            Pose p = this;
            if (hx.HasValue) p.hx = hx.Value; if (hy.HasValue) p.hy = hy.Value;
            if (lean.HasValue) p.lean = lean.Value; if (head.HasValue) p.head = head.Value;
            if (ffx.HasValue) p.ffx = ffx.Value; if (ffy.HasValue) p.ffy = ffy.Value;
            if (fbx.HasValue) p.fbx = fbx.Value; if (fby.HasValue) p.fby = fby.Value;
            if (hfx.HasValue) p.hfx = hfx.Value; if (hfy.HasValue) p.hfy = hfy.Value;
            if (hbx.HasValue) p.hbx = hbx.Value; if (hby.HasValue) p.hby = hby.Value;
            if (wa.HasValue) p.wa = wa.Value; if (wb.HasValue) p.wb = wb.Value;
            if (ext.HasValue) p.ext = ext.Value;
            return p;
        }

        public static Pose Lerp(Pose a, Pose b, float t)
        {
            Pose p;
            p.hx = Mathf.LerpUnclamped(a.hx, b.hx, t); p.hy = Mathf.LerpUnclamped(a.hy, b.hy, t);
            p.lean = Mathf.LerpUnclamped(a.lean, b.lean, t); p.head = Mathf.LerpUnclamped(a.head, b.head, t);
            p.ffx = Mathf.LerpUnclamped(a.ffx, b.ffx, t); p.ffy = Mathf.LerpUnclamped(a.ffy, b.ffy, t);
            p.fbx = Mathf.LerpUnclamped(a.fbx, b.fbx, t); p.fby = Mathf.LerpUnclamped(a.fby, b.fby, t);
            p.hfx = Mathf.LerpUnclamped(a.hfx, b.hfx, t); p.hfy = Mathf.LerpUnclamped(a.hfy, b.hfy, t);
            p.hbx = Mathf.LerpUnclamped(a.hbx, b.hbx, t); p.hby = Mathf.LerpUnclamped(a.hby, b.hby, t);
            p.wa = Mathf.LerpUnclamped(a.wa, b.wa, t); p.wb = Mathf.LerpUnclamped(a.wb, b.wb, t);
            p.ext = Mathf.LerpUnclamped(a.ext, b.ext, t);
            return p;
        }
    }

    /// <summary>Chuỗi key tư thế theo thời gian chuẩn hóa 0..1. ease: 0 mượt, 1 tăng tốc (đòn đánh), 2 giảm tốc, 3 tuyến tính.</summary>
    public sealed class RigClip
    {
        readonly List<float> t = new List<float>();
        readonly List<Pose> p = new List<Pose>();
        readonly List<int> e = new List<int>();
        public float[] hits = new float[0];

        public RigClip K(float time, Pose pose, int ease = 0) { t.Add(time); p.Add(pose); e.Add(ease); return this; }
        public RigClip Hit(params float[] h) { hits = h; return this; }
        public Pose First { get { return p[0]; } }
        public Pose Last { get { return p[p.Count - 1]; } }

        public Pose Sample(float u)
        {
            if (u <= t[0]) return p[0];
            for (int i = 1; i < t.Count; i++)
            {
                if (u <= t[i])
                {
                    float s = (u - t[i - 1]) / Mathf.Max(0.0001f, t[i] - t[i - 1]);
                    switch (e[i])
                    {
                        case 1: s = s * s; break;
                        case 2: s = 1f - (1f - s) * (1f - s); break;
                        case 3: break;
                        default: s = s * s * (3f - 2f * s); break;
                    }
                    return Pose.Lerp(p[i - 1], p[i], s);
                }
            }
            return p[p.Count - 1];
        }
    }

    public sealed class RigWeaponDef
    {
        public RigWeapon id;
        public Vector2[][] shapeA, shapeB;
        public float scale = 1f;
        public bool twoHand;          // tay sau bám cán vũ khí
        public float grip2;           // khoảng cách tay sau lùi dọc cán
        public Pose stance;
        public RigClip a1, a2, block, cast;
        public Vector2 tip;           // đầu mũi (cho vệt chém)
        public bool chain, bow, shieldB, fists;
    }

    public static class RigDefs
    {
        static readonly Dictionary<RigWeapon, RigWeaponDef> defs = new Dictionary<RigWeapon, RigWeaponDef>();

        public static RigWeaponDef Get(RigWeapon w)
        {
            RigWeaponDef d;
            if (defs.TryGetValue(w, out d)) return d;
            d = Build(w);
            defs[w] = d;
            return d;
        }

        public static RigWeapon FromKind(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Dagger: return RigWeapon.Dagger;
                case WeaponKind.Spear: return RigWeapon.Spear;
                case WeaponKind.Greatsword: return RigWeapon.Greatsword;
                case WeaponKind.Staff: return RigWeapon.Staff;
                case WeaponKind.Kusarigama: return RigWeapon.Kusarigama;
                case WeaponKind.Gloves: return RigWeapon.Gloves;
                case WeaponKind.Boss: return RigWeapon.Cleaver;
                default: return RigWeapon.Sword;
            }
        }

        static Pose S(float hy, float lean, float ffx, float fbx, float hfx, float hfy, float wa, float hbx = 0f, float hby = 0f, float wb = 0f, float ext = 0f)
        {
            Pose p = new Pose();
            p.hx = 0f; p.hy = hy; p.lean = lean; p.head = 0f;
            p.ffx = ffx; p.ffy = 0f; p.fbx = fbx; p.fby = 0f;
            p.hfx = hfx; p.hfy = hfy; p.hbx = hbx; p.hby = hby;
            p.wa = wa; p.wb = wb; p.ext = ext;
            return p;
        }

        // ---------- clip dùng chung ----------
        public static RigClip HitClip(Pose s)
        {
            return new RigClip().K(0f, s)
                .K(0.3f, s.W(hx: -0.1f, lean: s.lean - 20f, head: -14f, hy: s.hy - 0.02f, hfx: s.hfx - 0.15f, hfy: s.hfy + 0.08f), 2)
                .K(1f, s.W(hx: -0.04f, lean: s.lean - 4f));
        }

        public static RigClip DeathClip(Pose s)
        {
            return new RigClip().K(0f, s)
                .K(0.2f, s.W(hx: -0.12f, lean: -22f, head: -14f, hfx: s.hfx - 0.25f, hfy: s.hfy + 0.15f, ffx: 0.4f), 2)
                .K(0.55f, s.W(hx: -0.45f, hy: 0.5f, lean: -62f, head: -20f, ffx: 0.55f, ffy: 0.2f, fbx: 0.15f, hfx: -0.2f, hfy: 1.2f, hbx: -0.3f, hby: 1.0f, wa: 170f, wb: 170f), 0)
                .K(1f, s.W(hx: -0.62f, hy: 0.15f, lean: -88f, head: -8f, ffx: 0.3f, ffy: 0.22f, fbx: 0.18f, fby: 0.1f, hfx: -1.25f, hfy: 0.45f, hbx: -1.1f, hby: 0.3f, wa: 200f, wb: 190f, ext: 0f), 2);
        }

        /// <summary>Giơ vũ khí lên trời và giữ (mưa thiên thạch, mưa tên, đại thảm họa, triệu hồi).</summary>
        public static RigClip RaiseClip(Pose s)
        {
            return new RigClip().K(0f, s)
                .K(0.3f, s.W(hx: -0.06f, hy: s.hy - 0.06f, lean: -14f, hfx: 0.05f, hfy: 1.55f, wa: 96f, hbx: -0.1f, hby: 1.45f, ffx: s.ffx + 0.05f, fbx: s.fbx - 0.08f), 0)
                .K(0.7f, s.W(hx: -0.08f, hy: s.hy + 0.05f, lean: -20f, head: 10f, hfx: 0.0f, hfy: 2.1f, wa: 98f, hbx: -0.12f, hby: 1.95f, ffx: s.ffx + 0.05f, fbx: s.fbx - 0.1f), 2)
                .K(1f, s.W(hx: -0.08f, hy: s.hy + 0.05f, lean: -20f, head: 10f, hfx: 0.0f, hfy: 2.12f, wa: 98f, hbx: -0.12f, hby: 1.97f, ffx: s.ffx + 0.05f, fbx: s.fbx - 0.1f), 0);
        }

        /// <summary>Nhảy lên rồi đập xuống đất.</summary>
        public static RigClip SlamClip(Pose s)
        {
            return new RigClip().K(0f, s)
                .K(0.25f, s.W(hx: -0.08f, hy: s.hy - 0.14f, lean: -10f, hfx: -0.1f, hfy: 1.2f, wa: 120f, ffx: s.ffx + 0.1f, fbx: s.fbx - 0.15f), 0)
                .K(0.5f, s.W(hx: 0.05f, hy: s.hy + 0.55f, lean: -8f, hfx: 0.05f, hfy: 2.25f, wa: 98f, hbx: -0.1f, hby: 2.1f, ffy: 0.5f, fby: 0.35f, ffx: s.ffx + 0.1f, fbx: s.fbx - 0.1f), 2)
                .K(0.66f, s.W(hx: 0.18f, hy: s.hy - 0.16f, lean: 30f, hfx: 0.95f, hfy: 0.25f, wa: -34f, hbx: 0.7f, hby: 0.5f, ffx: s.ffx + 0.3f, fbx: s.fbx - 0.05f), 1)
                .K(1f, s.W(hx: 0.16f, hy: s.hy - 0.14f, lean: 28f, hfx: 0.95f, hfy: 0.25f, wa: -34f, hbx: 0.7f, hby: 0.5f, ffx: s.ffx + 0.3f), 0);
        }

        /// <summary>Cúi thấp lao tới, vũ khí chĩa trước (xung phong, lướt chém).</summary>
        public static RigClip LungeClip(Pose s)
        {
            return new RigClip().K(0f, s)
                .K(0.35f, s.W(hx: 0.1f, hy: s.hy - 0.16f, lean: 32f, head: -8f, hfx: 0.95f, hfy: 1.0f, wa: 8f, hbx: 0.6f, hby: 0.95f, ffx: s.ffx + 0.34f, fbx: s.fbx - 0.34f), 2)
                .K(1f, s.W(hx: 0.12f, hy: s.hy - 0.17f, lean: 34f, head: -8f, hfx: 1.0f, hfy: 1.0f, wa: 6f, hbx: 0.62f, hby: 0.95f, ffx: s.ffx + 0.36f, fbx: s.fbx - 0.36f), 0);
        }

        static Pose Low(Pose s)
        {
            return s.W(hx: -0.04f, hy: s.hy - 0.34f, lean: 22f, head: 6f, ffx: s.ffx + 0.18f, fbx: s.fbx - 0.22f, hfx: 0.5f, hfy: 0.72f, wa: 10f, hbx: 0.3f, hby: 0.7f);
        }

        /// <summary>Ngồi thủ thấp.</summary>
        public static RigClip CrouchClip(Pose s)
        {
            return new RigClip().K(0f, s).K(1f, Low(s), 2);
        }

        /// <summary>Ngồi xuống quét kiếm sát đất.</summary>
        public static RigClip SweepClip(Pose s)
        {
            Pose l = Low(s);
            return new RigClip().K(0f, s)
                .K(0.3f, l.W(hfx: -0.1f, hfy: 0.6f, wa: 170f), 0)
                .K(0.45f, l.W(hx: 0.1f, hfx: 0.95f, hfy: 0.35f, wa: -8f, lean: 30f), 1)
                .K(0.75f, l.W(hx: 0.12f, hfx: 0.9f, hfy: 0.3f, wa: -30f, lean: 30f), 3)
                .K(1f, s, 0).Hit(0.45f);
        }

        /// <summary>Đứng dậy sau khi nằm đất (ngược với DeathClip).</summary>
        public static RigClip GetUpClip(Pose s)
        {
            RigClip d = DeathClip(s);
            return new RigClip().K(0f, d.Last).K(0.5f, Low(s), 2).K(1f, s, 0);
        }

        // ---------- clip chung theo kiểu vũ khí ----------
        static RigClip SlashDown(Pose s, float windX, float windY, float windA, float hitX, float hitY, float hitA, float reachLean)
        {
            return new RigClip().K(0f, s)
                .K(0.22f, s.W(hx: -0.08f, hy: s.hy + 0.03f, lean: -8f, hfx: windX, hfy: windY, wa: windA, ffx: s.ffx - 0.04f, fbx: s.fbx - 0.05f), 0)
                .K(0.46f, s.W(hx: 0.12f, hy: s.hy - 0.07f, lean: reachLean, hfx: hitX, hfy: hitY, wa: hitA, ffx: s.ffx + 0.14f, fbx: s.fbx - 0.03f), 1)
                .K(0.66f, s.W(hx: 0.16f, hy: s.hy - 0.08f, lean: reachLean + 2f, hfx: hitX + 0.06f, hfy: hitY - 0.34f, wa: hitA - 32f, ffx: s.ffx + 0.18f), 2)
                .K(1f, s, 0).Hit(0.46f);
        }

        static RigClip SlashUp(Pose s, float windX, float windY, float windA, float hitX, float hitY, float hitA)
        {
            return new RigClip().K(0f, s)
                .K(0.22f, s.W(hx: 0f, hy: s.hy - 0.05f, lean: 16f, hfx: windX, hfy: windY, wa: windA, ffx: s.ffx + 0.04f, fbx: s.fbx - 0.03f), 0)
                .K(0.46f, s.W(hx: 0.1f, hy: s.hy - 0.03f, lean: 10f, hfx: hitX, hfy: hitY, wa: hitA, ffx: s.ffx + 0.12f), 1)
                .K(0.68f, s.W(hx: 0.12f, hfx: hitX - 0.14f, hfy: hitY + 0.3f, wa: hitA + 58f), 2)
                .K(1f, s, 0).Hit(0.46f);
        }

        static RigWeaponDef Build(RigWeapon w)
        {
            var d = new RigWeaponDef();
            d.id = w;
            switch (w)
            {
                case RigWeapon.Sword:
                case RigWeapon.GruntSword:
                case RigWeapon.ShieldSword:
                {
                    bool two = w == RigWeapon.Sword;
                    d.shapeA = new[]
                    {
                        R(-0.24f, -0.022f, 0f, 0.022f), E(0.02f, 0f, 0.016f, 0.062f, 10),
                        P(0.03f, -0.024f, 0.68f, -0.03f, 0.82f, 0.032f, 0.52f, 0.036f, 0.03f, 0.028f)
                    };
                    d.scale = w == RigWeapon.Sword ? 1f : 0.9f;
                    d.twoHand = two; d.grip2 = 0.22f;
                    d.tip = new Vector2(0.82f, 0.03f) * d.scale;
                    if (w == RigWeapon.ShieldSword)
                    {
                        d.shapeB = new[] { E(0.05f, 0f, 0.12f, 0.36f, 18), E(0.05f, 0f, 0.05f, 0.05f, 8) };
                        d.shieldB = true;
                        d.stance = S(0.84f, 6f, 0.3f, -0.26f, 0.52f, 1.08f, 55f, 0.52f, 1.12f, 0f);
                    }
                    else if (two) d.stance = S(0.87f, 8f, 0.32f, -0.27f, 0.5f, 1.1f, 58f);
                    else d.stance = S(0.86f, 8f, 0.3f, -0.27f, 0.5f, 1.1f, 55f, 0.05f, 1.0f, 0f);
                    Pose s = d.stance;
                    d.a1 = SlashDown(s, -0.02f, 1.82f, 150f, 0.78f, 1.12f, -8f, 24f);
                    d.a2 = SlashUp(s, 0.3f, 0.62f, -70f, 0.8f, 1.55f, 38f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(lean: 4f, hfx: 0.44f, hfy: 1.22f, wa: 100f, hbx: w == RigWeapon.ShieldSword ? 0.56f : 0.3f, hby: w == RigWeapon.ShieldSword ? 1.1f : 1.1f));
                    d.cast = new RigClip().K(0f, s).K(0.4f, s.W(lean: -4f, hfx: 0.15f, hfy: 1.95f, wa: 100f), 0).K(0.7f, s.W(lean: 18f, hfx: 0.75f, hfy: 1.5f, wa: 20f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Dagger:
                {
                    var blade = new[] { R(-0.1f, -0.018f, 0f, 0.018f), R(0f, -0.05f, 0.022f, 0.05f), P(0.02f, -0.03f, 0.34f, -0.024f, 0.46f, 0f, 0.34f, 0.024f, 0.02f, 0.03f) };
                    d.shapeA = blade; d.shapeB = blade; d.tip = new Vector2(0.46f, 0f);
                    d.stance = S(0.8f, 16f, 0.34f, -0.3f, 0.55f, 1.08f, 35f, 0.3f, 1.0f, 50f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.2f, s.W(lean: 8f, hfx: 0.05f, hfy: 1.1f, wa: 15f, hbx: 0.4f, hby: 1.0f), 0)
                        .K(0.4f, s.W(lean: 26f, hx: 0.12f, hfx: 0.88f, hfy: 1.14f, wa: 2f, ffx: 0.5f, hbx: 0.25f, hby: 1.0f), 1)
                        .K(0.52f, s.W(lean: 20f, hx: 0.14f, hfx: 0.4f, hfy: 1.0f, hbx: 0.4f, hby: 1.12f, wb: 20f, ffx: 0.5f), 0)
                        .K(0.62f, s.W(lean: 26f, hx: 0.16f, hfx: 0.4f, hfy: 1.0f, hbx: 0.9f, hby: 1.2f, wb: 0f, ffx: 0.52f), 1)
                        .K(1f, s, 0).Hit(0.4f, 0.62f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.2f, s.W(lean: 10f, hfx: 0.2f, hfy: 1.55f, wa: 110f, hbx: 0.2f, hby: 0.7f, wb: -60f), 0)
                        .K(0.4f, s.W(lean: 24f, hx: 0.12f, hfx: 0.82f, hfy: 0.95f, wa: -20f, hbx: 0.2f, hby: 0.8f, wb: -60f, ffx: 0.5f), 1)
                        .K(0.52f, s.W(lean: 20f, hx: 0.14f, hfx: 0.3f, hfy: 0.9f, wa: -30f, hbx: 0.3f, hby: 1.5f, wb: 100f, ffx: 0.5f), 0)
                        .K(0.62f, s.W(lean: 22f, hx: 0.14f, hfx: 0.3f, hfy: 0.9f, wa: -30f, hbx: 0.88f, hby: 1.3f, wb: 30f, ffx: 0.5f), 1)
                        .K(1f, s, 0).Hit(0.4f, 0.62f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(lean: 8f, hfx: 0.45f, hfy: 1.3f, wa: 80f, hbx: 0.42f, hby: 1.25f, wb: 100f));
                    d.cast = new RigClip().K(0f, s).K(0.5f, s.W(hbx: 0.8f, hby: 1.5f, wb: 40f, lean: 12f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Spear:
                {
                    d.shapeA = new[] { R(-0.65f, -0.018f, 1f, 0.018f), P(1f, -0.045f, 1.08f, -0.06f, 1.26f, 0f, 1.08f, 0.06f, 1f, 0.045f), E(1f, 0f, 0.015f, 0.07f, 8) };
                    d.twoHand = true; d.grip2 = 0.55f; d.tip = new Vector2(1.26f, 0f);
                    d.stance = S(0.85f, 6f, 0.36f, -0.3f, 0.5f, 1.12f, 14f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.3f, s.W(hx: -0.06f, lean: 0f, hfx: 0.02f, hfy: 1.1f, wa: 10f, fbx: -0.36f), 0)
                        .K(0.5f, s.W(hx: 0.14f, hy: 0.8f, lean: 22f, hfx: 0.88f, hfy: 1.14f, wa: 6f, ffx: 0.52f, fbx: -0.34f), 1)
                        .K(0.7f, s.W(hx: 0.15f, hy: 0.8f, lean: 22f, hfx: 0.92f, hfy: 1.14f, wa: 6f, ffx: 0.52f, fbx: -0.34f), 3)
                        .K(1f, s, 0).Hit(0.5f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.3f, s.W(hx: -0.04f, lean: 10f, hfx: 0.1f, hfy: 0.8f, wa: -12f), 0)
                        .K(0.5f, s.W(hx: 0.14f, hy: 0.8f, lean: 20f, hfx: 0.86f, hfy: 1.5f, wa: 18f, ffx: 0.5f), 1)
                        .K(0.7f, s.W(hx: 0.15f, hy: 0.8f, lean: 20f, hfx: 0.9f, hfy: 1.52f, wa: 18f, ffx: 0.5f), 3)
                        .K(1f, s, 0).Hit(0.5f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.42f, hfy: 1.2f, wa: 80f));
                    d.cast = new RigClip().K(0f, s).K(0.45f, s.W(hfx: 0.2f, hfy: 1.7f, wa: 100f), 0).K(0.7f, s.W(hfx: 0.8f, hfy: 1.4f, wa: 30f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Greatsword:
                case RigWeapon.Cleaver:
                {
                    if (w == RigWeapon.Greatsword)
                    {
                        d.shapeA = new[] { R(-0.32f, -0.026f, 0f, 0.026f), R(0f, -0.1f, 0.04f, 0.1f), P(0.04f, -0.05f, 0.9f, -0.055f, 1.08f, 0.05f, 0.04f, 0.055f) };
                        d.tip = new Vector2(1.08f, 0.05f);
                    }
                    else
                    {
                        d.shapeA = new[] { R(-0.32f, -0.03f, 0f, 0.03f), R(0f, -0.1f, 0.05f, 0.1f), P(0.05f, -0.05f, 0.35f, -0.075f, 0.75f, -0.1f, 1.02f, -0.02f, 1.14f, 0.15f, 0.92f, 0.07f, 0.7f, 0.1f, 0.35f, 0.07f, 0.05f, 0.05f), P(0.78f, 0.1f, 0.9f, 0.2f, 0.98f, 0.1f) };
                        d.tip = new Vector2(1.12f, 0.12f);
                    }
                    d.twoHand = true; d.grip2 = 0.24f;
                    d.stance = S(0.84f, 12f, 0.34f, -0.3f, 0.42f, 1.0f, 78f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.35f, s.W(hx: -0.1f, hy: 0.9f, lean: -10f, hfx: -0.05f, hfy: 1.95f, wa: 165f, fbx: -0.34f), 0)
                        .K(0.55f, s.W(hx: 0.14f, hy: 0.78f, lean: 28f, hfx: 0.82f, hfy: 0.92f, wa: -28f, ffx: 0.5f, fbx: -0.34f), 1)
                        .K(0.78f, s.W(hx: 0.16f, hy: 0.78f, lean: 30f, hfx: 0.86f, hfy: 0.8f, wa: -45f, ffx: 0.52f, fbx: -0.34f), 3)
                        .K(1f, s, 0).Hit(0.55f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.3f, s.W(hx: -0.06f, lean: 6f, hfx: -0.1f, hfy: 1.3f, wa: 200f, fbx: -0.35f), 0)
                        .K(0.52f, s.W(hx: 0.14f, lean: 20f, hfx: 0.72f, hfy: 1.25f, wa: -5f, ffx: 0.5f), 1)
                        .K(0.78f, s.W(hx: 0.16f, lean: 22f, hfx: 0.6f, hfy: 1.2f, wa: -70f, ffx: 0.5f), 3)
                        .K(1f, s, 0).Hit(0.52f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.38f, hfy: 1.2f, wa: 96f));
                    d.cast = new RigClip().K(0f, s).K(0.4f, s.W(hfx: 0.1f, hfy: 1.9f, wa: 110f), 0).K(0.7f, s.W(hfx: 0.7f, hfy: 1.4f, wa: 10f, lean: 20f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Staff:
                {
                    d.shapeA = new[] { R(-0.9f, -0.02f, 0.9f, 0.02f), R(-0.9f, -0.032f, -0.8f, 0.032f), R(0.8f, -0.032f, 0.9f, 0.032f), R(-0.1f, -0.03f, 0.1f, 0.03f) };
                    d.twoHand = true; d.grip2 = 0.5f; d.tip = new Vector2(0.9f, 0f);
                    d.stance = S(0.86f, 8f, 0.32f, -0.28f, 0.5f, 1.1f, 62f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.2f, s.W(wa: 20f, hx: -0.05f, lean: 2f, hfy: 1.0f), 0)
                        .K(0.45f, s.W(wa: 200f, hx: 0.08f, lean: 14f, hfx: 0.46f, ffx: 0.44f), 1)
                        .K(0.75f, s.W(wa: 330f, hx: 0.08f, lean: 12f, hfx: 0.46f, ffx: 0.44f), 3)
                        .K(1f, s.W(wa: 422f), 0).Hit(0.45f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.2f, s.W(wa: 100f, hx: -0.05f, lean: 2f), 0)
                        .K(0.45f, s.W(wa: -80f, hx: 0.08f, lean: 14f, hfx: 0.46f, ffx: 0.44f), 1)
                        .K(0.75f, s.W(wa: -210f, hx: 0.08f, lean: 12f, hfx: 0.46f, ffx: 0.44f), 3)
                        .K(1f, s.W(wa: -298f), 0).Hit(0.45f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.44f, hfy: 1.25f, wa: 80f));
                    d.cast = new RigClip().K(0f, s).K(0.45f, s.W(hfy: 1.7f, wa: 100f, lean: 2f), 0).K(0.7f, s.W(hfx: 0.7f, hfy: 1.4f, wa: 30f, lean: 16f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Kusarigama:
                {
                    d.shapeA = new[] { R(-0.05f, -0.02f, 0.4f, 0.02f), P(0.4f, -0.02f, 0.62f, -0.01f, 0.76f, 0.06f, 0.78f, 0.17f, 0.7f, 0.1f, 0.58f, 0.06f, 0.4f, 0.03f) };
                    d.shapeB = new[] { R(-0.06f, -0.025f, 0.06f, 0.025f), E(0.06f, 0f, 0.03f, 0.03f, 8) };
                    d.chain = true; d.tip = new Vector2(0.77f, 0.14f);
                    d.stance = S(0.85f, 10f, 0.34f, -0.28f, 0.52f, 1.05f, 30f, 0.28f, 0.98f, -70f, 0.25f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.25f, s.W(lean: 2f, hx: -0.06f, hbx: -0.1f, hby: 1.75f, wb: 130f, ext: 0.4f), 0)
                        .K(0.5f, s.W(lean: 22f, hx: 0.12f, hbx: 0.82f, hby: 1.32f, wb: 2f, ext: 1f, ffx: 0.5f), 1)
                        .K(0.72f, s.W(lean: 20f, hx: 0.12f, hbx: 0.7f, hby: 1.25f, wb: -5f, ext: 1f, ffx: 0.5f), 3)
                        .K(1f, s, 0).Hit(0.5f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.25f, s.W(lean: 4f, hfx: 0.05f, hfy: 1.7f, wa: 140f, hbx: 0.2f, hby: 0.9f, wb: -100f, ext: 0.6f), 0)
                        .K(0.48f, s.W(lean: 22f, hx: 0.12f, hfx: 0.86f, hfy: 1.0f, wa: -30f, wb: -20f, ext: 0.9f, ffx: 0.5f), 1)
                        .K(0.72f, s.W(lean: 20f, hx: 0.12f, hfx: 0.9f, hfy: 0.9f, wa: -45f, wb: -40f, ext: 0.7f, ffx: 0.5f), 3)
                        .K(1f, s, 0).Hit(0.48f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.45f, hfy: 1.3f, wa: 90f, hbx: 0.35f, hby: 1.25f, wb: 120f, ext: 0.2f));
                    d.cast = new RigClip().K(0f, s).K(0.5f, s.W(hbx: 0.75f, hby: 1.5f, wb: 40f, lean: 12f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Gloves:
                {
                    var fist = new[] { E(0.06f, 0f, 0.11f, 0.095f, 12), R(-0.12f, -0.085f, 0f, 0.085f), P(0.1f, 0.07f, 0.15f, 0.14f, 0.17f, 0.06f) };
                    d.shapeA = fist; d.shapeB = fist; d.fists = true; d.tip = new Vector2(0.17f, 0f);
                    d.stance = S(0.82f, 14f, 0.3f, -0.28f, 0.5f, 1.32f, 70f, 0.34f, 1.28f, 80f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.18f, s.W(lean: 10f, hfx: 0.3f, hfy: 1.34f, hx: -0.04f), 0)
                        .K(0.3f, s.W(lean: 22f, hx: 0.1f, hfx: 0.9f, hfy: 1.38f, wa: 0f, ffx: 0.46f), 1)
                        .K(0.42f, s, 0)
                        .K(0.55f, s.W(lean: 24f, hx: 0.12f, hbx: 0.92f, hby: 1.34f, wb: 0f, ffx: 0.46f, hfx: 0.35f), 1)
                        .K(0.68f, s, 0)
                        .K(0.82f, s.W(lean: 28f, hx: 0.14f, hfx: 0.8f, hfy: 1.5f, wa: -10f, hbx: 0.3f, ffx: 0.5f), 1)
                        .K(1f, s, 0).Hit(0.3f, 0.55f, 0.82f);
                    d.a2 = new RigClip().K(0f, s)
                        .K(0.18f, s.W(lean: 10f, hbx: 0.3f, hby: 1.3f, hx: -0.04f), 0)
                        .K(0.3f, s.W(lean: 22f, hx: 0.1f, hbx: 0.92f, hby: 1.34f, wb: 0f, ffx: 0.46f), 1)
                        .K(0.42f, s, 0)
                        .K(0.55f, s.W(lean: 24f, hx: 0.12f, hfx: 0.9f, hfy: 1.38f, wa: 0f, ffx: 0.46f), 1)
                        .K(0.68f, s, 0)
                        .K(0.82f, s.W(lean: 18f, hx: 0.12f, hbx: 0.82f, hby: 1.75f, wb: 40f, hy: 0.76f, ffx: 0.5f), 1)
                        .K(1f, s, 0).Hit(0.3f, 0.55f, 0.82f);
                    d.block = new RigClip().K(0f, s).K(1f, s.W(lean: 10f, hfx: 0.35f, hfy: 1.5f, hbx: 0.3f, hby: 1.45f));
                    d.cast = new RigClip().K(0f, s).K(0.5f, s.W(hbx: 0.8f, hby: 1.5f, lean: 12f), 1).K(1f, s);
                    break;
                }
                case RigWeapon.Bow:
                {
                    var pts = new List<float>();
                    for (int i = 0; i <= 10; i++) { float t = -1f + i * 0.2f; pts.Add(0.17f * (1f - t * t) + 0.015f); pts.Add(t * 0.58f); }
                    for (int i = 10; i >= 0; i--) { float t = -1f + i * 0.2f; pts.Add(0.17f * (1f - t * t) - 0.015f); pts.Add(t * 0.58f); }
                    d.shapeA = new[] { P(pts.ToArray()) };
                    d.bow = true; d.tip = Vector2.zero;
                    d.stance = S(0.86f, 4f, 0.3f, -0.28f, 0.62f, 1.38f, 0f, 0.3f, 1.3f, 0f, 0f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.5f, s.W(hbx: -0.15f, hby: 1.38f, ext: 1f, hfx: 0.7f, lean: 2f), 0)
                        .K(0.68f, s.W(hbx: -0.15f, hby: 1.38f, ext: 1f, hfx: 0.7f, lean: 2f), 3)
                        .K(0.76f, s.W(hbx: 0.5f, hby: 1.36f, ext: 0f, hfx: 0.66f, lean: 4f), 2)
                        .K(1f, s, 0).Hit(0.7f);
                    d.a2 = d.a1;
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.45f, hfy: 1.3f, hbx: 0.35f, hby: 1.25f));
                    d.cast = d.a1;
                    break;
                }
                case RigWeapon.CasterStaff:
                {
                    d.shapeA = new[] { R(-0.7f, -0.018f, 0.85f, 0.018f), E(0.95f, 0f, 0.085f, 0.085f, 14), P(0.82f, 0.02f, 0.98f, 0.2f, 0.9f, 0.02f), P(0.82f, -0.02f, 0.98f, -0.2f, 0.9f, -0.02f) };
                    d.tip = new Vector2(0.95f, 0f);
                    d.stance = S(0.86f, 6f, 0.3f, -0.27f, 0.45f, 1.0f, 82f, 0.2f, 1.1f, 0f);
                    Pose s = d.stance;
                    d.a1 = new RigClip().K(0f, s)
                        .K(0.4f, s.W(hfy: 1.6f, hfx: 0.3f, wa: 100f, hbx: 0.35f, hby: 1.6f, lean: 0f), 0)
                        .K(0.65f, s.W(hfx: 0.8f, hfy: 1.4f, wa: 40f, hbx: 0.9f, hby: 1.5f, lean: 14f), 1)
                        .K(0.85f, s.W(hfx: 0.8f, hfy: 1.4f, wa: 40f, hbx: 0.9f, hby: 1.5f, lean: 14f), 3)
                        .K(1f, s, 0).Hit(0.65f);
                    d.a2 = d.a1;
                    d.block = new RigClip().K(0f, s).K(1f, s.W(hfx: 0.4f, hfy: 1.2f, wa: 90f));
                    d.cast = d.a1;
                    break;
                }
            }
            return d;
        }
    }
}
