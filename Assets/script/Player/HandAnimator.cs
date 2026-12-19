using System;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 손 자세 하나: 카메라 기준 위치·회전 + 손가락 쥐는 정도.
    /// fist = true면 '주먹 기본 자세(새끼손가락 아래, 손등 오른쪽, 손가락 앞)' 위에 euler를 더한다.
    /// </summary>
    [Serializable]
    public class HandPose
    {
        public Vector3 position;
        public Vector3 euler;
        [Range(0f, 100f)] public float curl;
        [Range(0f, 90f)] public float thumb;
        public bool fist;

        public HandPose() { }

        public HandPose(Vector3 position, Vector3 euler, float curl, float thumb, bool fist)
        {
            this.position = position; this.euler = euler; this.curl = curl; this.thumb = thumb; this.fist = fist;
        }

        public Quaternion Rotation => Quaternion.Euler(euler) * (fist ? HandAnimator.FistBase : Quaternion.identity);
    }

    public enum HeldTool { Empty, Mop, Spray }
    public enum HandWork { None, Pickup, Mop, Spray, Furnace, Station }

    /// <summary>
    /// 1인칭 두 손의 움직임을 계산한다(위치는 모두 카메라 기준). 오른손 = 빈손/걸레/분사기, 왼손 = 봉투.
    /// - 도구 바꾸기: 손을 화면 아래로 내렸다가 새 도구를 들고 올라옴(살짝 튀어 오름)
    /// - 줍기: 컵 쪽으로 뻗기 → 쥐기 → 왼쪽 봉투로 던질 준비 → (완료) 손을 펴며 던짐
    /// - 걸레: 손잡이가 패드(바닥) 쪽을 향하도록 손목을 돌리고 좌우로 비틂
    /// - 분사기: 노즐이 얼룩을 겨누고, 손잡이를 당길 때마다 반동
    /// - 화로: 왼손이 봉투를 뒤로 뺐다가 앞으로 휘둘러 털어 넣음
    /// - 세척대: 도구를 앞으로 내밀어 헹구기/채우기
    /// 계산 방식은 미리보기 시뮬레이터(anim.py)와 같다.
    /// </summary>
    public class HandAnimator
    {
        public static readonly Vector3 Grip = new Vector3(0f, -0.032f, 0f);   // 손 기준 손잡이 중심(쥔 손가락 안쪽)
        public static Quaternion FistBase => Quaternion.LookRotation(Vector3.forward, Vector3.right);

        /// <summary>손 기준 도구 방향: 도구 위(손잡이 위쪽) = 엄지 쪽, 도구 앞 = 손가락과 손등 사이(twist).</summary>
        public static Quaternion ToolInHand(float twist)
        {
            float b = twist * Mathf.Deg2Rad;
            return Quaternion.LookRotation(new Vector3(0f, Mathf.Sin(b), Mathf.Cos(b)), Vector3.left);
        }

        // ── 조절값(미리보기와 같은 숫자) ──
        public const float PoseSpeed = 13f, GrabSpeed = 26f;
        public const float LowerTime = 0.14f, RaiseTime = 0.26f, LowerTilt = 38f;
        public static readonly Vector3 LowerOffset = new Vector3(0.04f, -0.24f, -0.06f);
        public const float Reach = 0.17f, SqueezeHz = 3.2f;
        public static readonly Vector3 CarryPos = new Vector3(0.07f, -0.12f, 0.40f);
        public static readonly Vector3 CarryEuler = new Vector3(12f, -28f, 22f);
        public const float ReleaseTime = 0.3f;

        public HandPose empty, spray, mop, bag;
        public float sprayTwist, mopTwist;

        // ── 결과 ──
        public HeldTool Shown { get; private set; } = HeldTool.Empty;
        public HeldTool Wanted = HeldTool.Empty;
        public Vector3 pos, lpos;
        public Quaternion rot, lrot;
        public float curl, thumb, lcurl, lthumb, trigger, pour, punch;

        int equipPhase;
        float equipT, lowered, releaseT = 9f, time;
        Vector2 swing, swingV;
        bool bagStarted;
        Vector3 lastGrip, lastGripV;

        public HandAnimator(HandPose empty, HandPose spray, HandPose mop, HandPose bag, float sprayTwist, float mopTwist)
        {
            this.empty = empty; this.spray = spray; this.mop = mop; this.bag = bag;
            this.sprayTwist = sprayTwist; this.mopTwist = mopTwist;
            pos = empty.position; rot = empty.Rotation; curl = empty.curl; thumb = empty.thumb;
            lpos = bag.position; lrot = bag.Rotation; lcurl = bag.curl; lthumb = bag.thumb;
        }

        HandPose Base(HeldTool t) => t == HeldTool.Spray ? spray : t == HeldTool.Mop ? mop : empty;

        public void Snap()
        {
            var b = Base(Shown);
            pos = b.position; rot = b.Rotation; curl = b.curl; thumb = b.thumb;
            lpos = bag.position; lrot = bag.Rotation; lcurl = bag.curl; lthumb = bag.thumb;
        }

        static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static float EaseOutBack(float x, float s)
        {
            x = Mathf.Clamp01(x) - 1f;
            return x * x * ((s + 1f) * x + s) + 1f;
        }

        static float Damp(float k, float dt) => 1f - Mathf.Exp(-k * dt);

        /// <summary>한 프레임 계산. target/pad는 카메라 기준 위치.</summary>
        public void Step(float dt, HandWork work, float progress, bool hasTarget, Vector3 target,
            bool hasPad, Vector3 pad, bool pickupDone)
        {
            time += dt;

            // ── 도구 바꾸기: 내리기 → 바꾸기 → 올리기 ──
            if (Wanted != Shown && equipPhase == 0) { equipPhase = 1; equipT = 0f; }
            if (equipPhase == 1)
            {
                equipT += dt;
                lowered = Mathf.Pow(Smooth01(equipT / LowerTime), 1.5f);
                if (equipT >= LowerTime) { Shown = Wanted; equipPhase = 2; equipT = 0f; }
            }
            else if (equipPhase == 2)
            {
                equipT += dt;
                lowered = 1f - EaseOutBack(equipT / RaiseTime, 1.4f);
                if (equipT >= RaiseTime) { equipPhase = 0; lowered = 0f; }
            }

            var b = Base(Shown);
            Vector3 p = b.position;
            Quaternion r = b.Rotation;
            float c = b.curl, th = b.thumb;
            float speed = PoseSpeed, fspeed = PoseSpeed, trig = 0f;

            // ── 줍기(빈손) ──
            if (work == HandWork.Pickup && hasTarget && Shown == HeldTool.Empty)
            {
                float t = progress;
                Vector3 dir = (target - p).normalized;
                Vector3 reachPos = p + dir * Reach + new Vector3(0f, -0.02f, 0f);
                reachPos.y = Mathf.Max(reachPos.y, -0.36f * reachPos.z);   // HUD 위에서
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg * 0.5f;
                Quaternion reachRot = Quaternion.Euler(28f, yaw, 0f) * r;
                Quaternion carryRot = Quaternion.Euler(CarryEuler) * r;
                float a = Smooth01(t / 0.42f);
                float g = Smooth01((t - 0.42f) / 0.1f);
                float k = Smooth01((t - 0.55f) / 0.45f);
                p += (reachPos - p) * a;
                r = Quaternion.Slerp(r, reachRot, a);
                c += (5f - c) * a;
                th += (32f - th) * a;
                if (t > 0.42f)
                {
                    p += new Vector3(0f, -0.02f, 0.012f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, (t - 0.42f) / 0.13f));
                    c += (86f - c) * g;
                    th += (55f - th) * g;
                    fspeed = GrabSpeed;
                }
                if (t > 0.55f)
                {
                    Vector3 arc = new Vector3(0f, 0.035f, 0f) * Mathf.Sin(Mathf.PI * k);
                    p += (CarryPos - p) * k + arc;
                    r = Quaternion.Slerp(r, carryRot, k);
                }
                speed = 18f;
            }
            if (pickupDone) releaseT = 0f;
            if (releaseT < ReleaseTime && Shown == HeldTool.Empty)
            {
                // 손을 펴며 봉투 쪽으로 던지는 마무리
                releaseT += dt;
                float k = 1f - Smooth01(releaseT / ReleaseTime);
                p += (CarryPos + new Vector3(-0.05f, 0.03f, 0.02f) - p) * k;
                r = Quaternion.Slerp(r, Quaternion.Euler(CarryEuler) * Quaternion.Euler(0f, -12f, 10f) * r, k);
                c = 3f; th = 22f; fspeed = GrabSpeed;
            }

            // ── 분사 ──
            if (work == HandWork.Spray && Shown == HeldTool.Spray && hasTarget)
            {
                Vector3 grip = p + r * Grip;
                Vector3 fwd = r * (ToolInHand(sprayTwist) * Vector3.forward);
                Quaternion aim = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fwd, target - grip), 0.75f);
                r = aim * r;
                p = grip + new Vector3(0f, -0.015f, 0.03f) - r * Grip;
                float ph = Mathf.Repeat(time * SqueezeHz, 1f);
                float s = Smooth01(ph / 0.22f) * (1f - Smooth01((ph - 0.45f) / 0.4f));
                float kick = Mathf.Exp(-ph * 14f);
                trig = s;
                p += new Vector3(0f, 0.004f, -0.014f) * kick;
                r = Quaternion.Euler(-3f * kick, 0f, 0f) * r;
                c += 8f * s;
                speed = 22f;
            }

            // ── 걸레 ──
            if (work == HandWork.Mop && Shown == HeldTool.Mop && hasPad)
            {
                Vector3 grip = p + r * Grip;
                grip += (pad - grip) * 0.05f;
                Vector3 down = r * Vector3.right;   // 손 X = 손잡이 아래쪽
                Quaternion q = Quaternion.FromToRotation(down, pad - grip);
                float wave = Mathf.Sin(time * 9f);
                r = Quaternion.Euler(0f, 0f, 6f * wave) * q * r;
                p = grip - r * Grip;
                c = 76f;
                speed = 20f;
            }

            // ── 세척대 ──
            if (work == HandWork.Station)
            {
                float ph = Mathf.Sin(time * 9f);
                if (Shown == HeldTool.Mop) { p += new Vector3(-0.02f, -0.08f + 0.025f * ph, 0.06f); r = Quaternion.Euler(24f, 0f, 0f) * r; }
                else if (Shown == HeldTool.Spray) { p += new Vector3(-0.03f, -0.05f, 0.06f); r = Quaternion.Euler(38f + 4f * ph, 0f, 0f) * r; }
                else { p += new Vector3(-0.02f, -0.06f + 0.02f * ph, 0.07f); r = Quaternion.Euler(30f, 0f, 0f) * r; }
            }

            // ── 도구 바꾸는 중: 아래로 ──
            if (lowered != 0f)
            {
                p += LowerOffset * lowered;
                r = Quaternion.Euler(LowerTilt * lowered, 0f, 0f) * r;
            }

            pos += (p - pos) * Damp(speed, dt);
            rot = Quaternion.Slerp(rot, r, Damp(speed, dt));
            curl += (c - curl) * Damp(fspeed, dt);
            thumb += (th - thumb) * Damp(fspeed, dt);
            trigger += (trig - trigger) * Damp(30f, dt);

            // ── 왼손 + 봉투 ──
            Vector3 lp = bag.position;
            Quaternion lr = bag.Rotation;
            float lc = bag.curl;
            float pourTarget = 0f;
            if (work == HandWork.Furnace)
            {
                float t = progress;
                float back = Smooth01(t / 0.22f) * (1f - Smooth01((t - 0.22f) / 0.2f));
                float outT = Smooth01((t - 0.22f) / 0.28f) * (1f - Smooth01((t - 0.85f) / 0.15f));
                lp += new Vector3(0.02f, -0.03f, -0.05f) * back + new Vector3(-0.17f, 0.07f, 0.12f) * outT;
                lr = Quaternion.Euler(18f * back - 30f * outT, 30f * outT, 0f) * lr;
                pourTarget = outT;
                if (t > 0.5f && t < 0.85f)
                {
                    float shake = Mathf.Sin(time * 34f);
                    lr = Quaternion.Euler(7f * shake, 0f, 5f * shake) * lr;
                    lp += new Vector3(0f, 0.008f * shake, 0f);
                }
            }
            punch = Mathf.Max(0f, punch - dt * 3f);
            if (punch > 0f)
            {
                lc += (88f - lc) * punch;
                lp += new Vector3(0f, -0.025f, 0f) * Mathf.Sin(punch * Mathf.PI);
            }
            lpos += (lp - lpos) * Damp(12f, dt);
            lrot = Quaternion.Slerp(lrot, lr, Damp(12f, dt));
            lcurl += (lc - lcurl) * Damp(20f, dt);
            lthumb = bag.thumb;
            pour += (pourTarget - pour) * Damp(12f, dt);
        }

        /// <summary>
        /// 봉투는 왼손 매듭에 매달린 추: 매듭의 가속도(카메라 기준)로 흔들리고, 화로에서는 앞으로 기울어진다.
        /// 반환값 = 봉투의 회전(왼손 리그 기준).
        /// </summary>
        public Quaternion BagRotation(float dt, Vector3 gripCam)
        {
            if (!bagStarted) { bagStarted = true; lastGrip = gripCam; lastGripV = Vector3.zero; }
            Vector3 v = (gripCam - lastGrip) / Mathf.Max(dt, 1e-4f);
            Vector3 acc = (v - lastGripV) / Mathf.Max(dt, 1e-4f);
            lastGrip = gripCam; lastGripV = v;
            Vector2 drive = new Vector2(Mathf.Clamp(acc.z * 300f, -3000f, 3000f), Mathf.Clamp(-acc.x * 300f, -3000f, 3000f));
            swingV += (-swing * 70f - swingV * 7f + drive) * dt;
            swing += swingV * dt;
            swing.x = Mathf.Clamp(swing.x, -30f, 30f);
            swing.y = Mathf.Clamp(swing.y, -30f, 30f);
            return Quaternion.Euler(swing.x - 70f * pour, 0f, swing.y - 20f * pour);
        }
    }

    /// <summary>걷기 흔들림(8자) + 숨쉬기 + 시선을 돌릴 때 손이 살짝 늦게 따라오는 움직임.</summary>
    public class ViewmodelMotion
    {
        const float BobStride = 1.5f;      // 한 번 흔들리는 동안 걷는 거리(m, 두 걸음)
        const float SwayPos = 0.00011f;    // 회전 속도(도/초)당 손이 밀리는 거리
        const float SwayRot = 0.012f;
        const float SwayLimit = 0.035f;

        float amp, phase, t;
        Vector2 sw, sv;
        public Vector3 Offset { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        public void Step(float dt, float speed, float yawRate, float pitchRate, bool bob, bool sway)
        {
            t += dt;
            float a = bob ? Mathf.Min(1f, speed / 2.2f) : 0f;
            amp += (a - amp) * (1f - Mathf.Exp(-6f * dt));
            phase += speed * dt / BobStride * 2f * Mathf.PI;
            Vector3 b = new Vector3(Mathf.Cos(phase) * 0.011f, -Mathf.Abs(Mathf.Sin(phase)) * 0.016f + 0.008f, 0f) * amp;
            float breathe = Mathf.Sin(t * 1.7f) * 0.0025f * (1f - amp);
            Vector2 target = sway
                ? new Vector2(Mathf.Clamp(-yawRate * SwayPos, -SwayLimit, SwayLimit), Mathf.Clamp(pitchRate * SwayPos, -SwayLimit, SwayLimit))
                : Vector2.zero;
            sv += ((target - sw) * 150f - sv * 17f) * dt;
            sw += sv * dt;
            Offset = b + new Vector3(sw.x, sw.y + breathe, 0f);
            float rx = -sw.y / SwayPos * SwayRot * 0.5f + Mathf.Sin(t * 1.7f) * 0.5f * (1f - amp);
            float ry = sw.x / SwayPos * SwayRot;
            float rz = -sw.x / SwayPos * SwayRot * 0.6f + Mathf.Cos(phase) * 1.4f * amp;
            Rotation = Quaternion.Euler(rx, ry, rz);
        }
    }
}
