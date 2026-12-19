#if UNITY_EDITOR
using UnityEngine;

namespace CleanBloom.EditorTools
{
    public static partial class BloomScenery
    {
        static void Pier(Transform root)
        {
            // 선착장 양 끝은 바다를 내다볼 수 있게 비워 둔다.
            PierRail(Group(root, "South rope rail", V(0, 0, -3.39f)), -5.84f, 5.84f, 8);
            var north = Group(root, "North rope rail", V(0, 0, 3.39f));
            PierRail(north, -5.84f, -2.48f, 2);
            PierRail(north, 1.67f, 5.84f, 3);

            PierKiosk(Group(root, "Seashell kiosk", V(-0.10f, 0, 3.35f)));
            PierPlanter(Group(root, "Daisy box", V(-1.83f, 0, 3.15f)));
            var crates = Group(root, "Stacked cargo", V(-1.91f, 0, 2.24f));
            PierCrate(crates, 0, .56f, -5);
            PierCrate(crates, .56f, .41f, 7);
            Solid(crates, V(0, .47f, 0), V(.56f, .94f, .56f));

            // 수면은 판자보다 56cm 낮다. 돛과 섬은 실제 거리에서 보이는 입체 모형이다.
            PierBoat(Group(root, "Cream sailboat", V(24, -.56f, -18), V(0, 122, 0)));
            var islands = Group(root, "Coastal islands", V(0, -.56f, 0));
            PierIsland(islands, V(39, 0, 12), 1.05f, 32);
            PierIsland(islands, V(31, 0, -44), 1.35f, 110);
            PierIsland(islands, V(-24, 0, -27), .96f, 175);
            PierIsland(islands, V(-39, 0, 14), 1.45f, 201);
            PierIsland(islands, V(-3, 0, 32), .78f, -72);
            Ball(islands, V(1.8f, -.08f, -7.6f), V(2.5f, 2.05f, 2.26f), "EDBFA3", V(0, 18, 22));
            Ball(islands, V(2.2f, -.17f, -6.42f), V(1.66f, 1.67f, 1.5f), "FFDEC4");
            Ball(islands, V(3.21f, -.13f, -6.95f), V(1.91f, 1.18f, 2.4f), "CDA397");
        }

        static void PierRail(Transform p, float start, float end, int spans)
        {
            float spacing = (end - start) / spans;
            Solid(p, V((start + end) / 2, .49f, 0), V(end - start + .26f, .98f, .24f));
            for (int i = 0; i <= spans; i++)
            {
                float x = start + spacing * i;
                Cylinder(p, V(x, .12f, 0), .139f, 1.6f, i % 2 == 0 ? "E8AA6D" : "F4BE85", default, .015f);
                Cylinder(p, V(x, .884f, 0), .146f, .053f, "C68247", default, .012f);
                Cylinder(p, V(x, .988f, 0), .149f, .18f, "65DCC6", default, .037f);
                for (int sign = -1; sign <= 1; sign += 2)
                    if (i + sign >= 0 && i + sign <= spans)
                        Cylinder(p, V(x + .131f * sign, .777f, 0), .075f, .035f, "D59250", V(0, 0, 90), .011f);
                if (i == spans) continue;
                var rope = new Vector3[19];
                for (int j = 0; j < rope.Length; j++)
                {
                    float t = j / (rope.Length - 1f);
                    rope[j] = V(x + .12f + (spacing - .24f) * t, .796f - spacing * .64f * t * (1 - t), 0);
                }
                Tube(p, rope, .05f, "FFF2CE");
            }
        }

        static void PierKiosk(Transform p)
        {
            const string milk = "FFF0CD", mint = "79DCCA", jade = "3CBAAA", honey = "FFB24C";
            // 창구와 내부 선반. 앞면의 좌우 기둥과 뒷면 사이에는 빈 공간을 남긴다.
            Solid(p, V(0, 1.25f, -.12f), V(2.92f, 2.5f, 1.97f));
            Box(p, V(0, -.11f, 0), V(3.18f, .22f, 2.24f), "AE774D", .035f);
            Box(p, V(0, .075f, 0), V(3.04f, .15f, 2.07f), milk, .025f);
            Box(p, V(0, .53f, 0), V(2.81f, .9f, 1.83f), "48A897", .02f);
            for (int i = -5; i <= 5; i++)
            {
                float x = .26f * i;
                string tint = i % 2 == 0 ? mint : milk;
                float top = 3.54f - Mathf.Abs(x) * .62f;
                Box(p, V(x, (top + .08f) / 2, .94f), V(.262f, top - .08f, .105f), tint, .01f);
                if (Mathf.Abs(i) >= 4)
                    Box(p, V(x, (top + .08f) / 2, -.94f), V(.262f, top - .08f, .105f), tint, .01f);
                else
                {
                    Box(p, V(x, .528f, -.94f), V(.262f, .896f, .105f), tint, .01f);
                    Box(p, V(x, (top + 2.24f) / 2, -.94f), V(.262f, top - 2.24f, .105f), tint, .01f);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = -3; i <= 3; i++)
                    Box(p, V(1.424f * side, 1.355f, i * .255f), V(.105f, 2.54f, .258f), i % 2 == 0 ? milk : mint, .01f);
                for (int i = -1; i <= 1; i += 2)
                    Box(p, V(1.414f * side, 1.32f, i * .934f), V(.15f, 2.6f, .14f), milk, .022f);
                Box(p, V(side * .898f, 1.63f, -.956f), V(.095f, 1.30f, .171f), milk, .018f);
                Box(p, V(side * .77f, .886f, -1.078f), V(.094f, .24f, .23f), "DF8238", .031f, V(-23, 0, 0));
            }
            Box(p, V(0, 1.013f, -.95f), V(2.1f, .126f, .63f), honey, .035f);
            Box(p, V(0, 1.015f, .23f), V(2.76f, .099f, 1.40f), "D39258", .018f);
            Box(p, V(0, 1.58f, .686f), V(2.68f, .083f, .448f), "EAAB63", .017f);
            Box(p, V(0, 1.635f, -.914f), V(.063f, 1.15f, .089f), milk, .012f);
            Box(p, V(0, 2.247f, -.936f), V(1.91f, .16f, .17f), milk, .022f);
            for (int i = 0; i < 5; i++)
            {
                float x = .25f * (i - 2);
                Cylinder(p, V(x, 1.72f, .51f), .079f, .20f, i % 2 == 0 ? "FF9966" : "FCDA7D", default, .02f);
                Cylinder(p, V(x, 1.834f, .51f), .086f, .04f, milk, default, .012f);
            }

            // 박공지붕의 처마와 줄무늬 차양.
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 tilt = V(0, 0, -32 * side);
                for (int j = -4; j <= 4; j++)
                    Box(p, V(.813f * side, 3.096f, .266f * j), V(1.95f, .13f, .269f),
                        j % 2 == 0 ? "59D4BC" : "62DDC5", .019f, tilt);
                for (int i = -1; i <= 1; i += 2)
                    Box(p, V(.806f * side, 3.04f, 1.188f * i), V(2.01f, .202f, .175f), milk, .044f, tilt);
            }
            Cylinder(p, V(0, 3.57f, 0), .105f, 2.47f, jade, V(90, 0, 0), .04f);
            for (int j = -3; j <= 3; j++)
            {
                string stripe = j % 2 == 0 ? milk : "FF975F";
                Box(p, V(j * .304f, 2.508f, -1.253f), V(.307f, .075f, .742f), stripe, .013f, V(-32, 0, 0));
                Cylinder(p, V(j * .304f, 2.158f, -1.562f), .152f, .078f, stripe, V(90, 0, 0), .012f);
                Box(p, V(j * .304f, 2.25f, -1.562f), V(.303f, .199f, .08f), stripe, .01f);
            }
            // 입구 쪽 벽면의 구명환과 창구 위의 고리등.
            var ring = Group(p, "Lifebuoy", V(-1.563f, 1.484f, -.336f), V(0, 0, 90));
            Torus(ring, Vector3.zero, .349f, .105f, "FF7750");
            for (int i = 0; i < 4; i++)
            {
                var stripe = new Vector3[8];
                for (int j = 0; j < stripe.Length; j++)
                {
                    float a = (i * 90 + 23 + j * 6) * Mathf.Deg2Rad;
                    stripe[j] = .349f * V(Mathf.Cos(a), 0, Mathf.Sin(a));
                }
                Tube(ring, stripe, .112f, "FFF6E5");
            }
            var hook = new Vector3[18];
            hook[0] = V(1.235f, 2.31f, -.996f);
            hook[1] = V(1.235f, 2.31f, -1.152f);
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.PI * i / 15;
                hook[i + 2] = V(1.235f, 2.625f + .24f * Mathf.Sin(a), -1.392f + .24f * Mathf.Cos(a));
            }
            Tube(p, hook, .044f, "F59633");
            Vector3 lamp = V(1.235f, 2.577f, -1.632f);
            Ball(p, lamp, V(.395f, .172f, .395f), honey);
            Torus(p, lamp - .032f * Vector3.up, .182f, .024f, "EC872A");
            Glow(p, lamp - .15f * Vector3.up, V(.267f, .312f, .267f), "FFE68C");
            Ball(p, lamp - .296f * Vector3.up, V(.106f, .065f, .106f), honey);
        }

        static void PierPlanter(Transform p)
        {
            Solid(p, V(0, .24f, 0), V(.51f, .48f, 1.05f));
            Box(p, V(0, .245f, 0), V(.46f, .49f, 1.02f), "CD8845", .028f);
            for (int i = -2; i <= 2; i++)
                Box(p, V(-.22f, .224f, .198f * i), V(.056f, .407f, .197f), i % 2 == 0 ? "FFBB61" : "F0A856", .009f);
            Box(p, V(0, .451f, 0), V(.525f, .149f, 1.07f), "6BD9BB", .028f);
            Box(p, V(0, .516f, 0), V(.414f, .032f, .97f), "4C8847", .012f);
            for (int i = 0; i < 6; i++)
            {
                float z = (i - 2.5f) * .152f;
                Vector3 stem = V(0, .49f, z);
                Vector3 flower = V(i % 2 == 0 ? -.085f : .03f, .795f + .135f * Mathf.Sin(i * 2.4f), z);
                Beam(p, stem, flower, .014f, "5C9E30");
                for (int side = -1; side <= 1; side += 2)
                    Ball(p, stem + V(.11f * side, .09f, 0), V(.144f, .311f, .168f),
                        side > 0 ? "76BC32" : "94CD3A", V(16 * side, 0, -side * 49));
                Daisy(p, flower, .103f, V(-1f, .36f, -.50f + .41f * Mathf.Cos(i)).normalized);
            }
        }

        static void PierCrate(Transform p, float bottom, float size, float angle)
        {
            var frame = Group(p, "Crate", V(0, bottom + size * .5f, 0), V(0, angle, 0));
            Box(frame, Vector3.zero, Vector3.one * size * .925f, "C17D39", size * .063f);
            for (int i = 0; i < 4; i++)
            {
                var face = Group(frame, "Brace", Vector3.zero, V(0, i * 90, 0));
                foreach (int side in new[] { -1, 1 })
                {
                    Box(face, V(0, side * .417f, -.435f) * size, V(.863f, .164f, .11f) * size, "FFC071", size * .031f);
                    Box(face, V(side * .426f, 0, -.445f) * size, V(.134f, .998f, .108f) * size, "FFB75A", size * .032f);
                    Box(face, V(0, 0, -.438f - .005f * side) * size, V(.939f, .103f, .074f) * size,
                        side > 0 ? "F0A152" : "FFAF55", size * .017f, V(0, 0, side * 42));
                }
            }
            for (int j = -1; j <= 1; j++)
                Box(frame, V(j * .279f, .45f, 0) * size, V(.277f, .095f, .883f) * size, "F9AF5F", .012f);
        }

        static void PierBoat(Transform p)
        {
            // 뱃전이 양 끝으로 갈수록 좁아지고 위로 들리는 선체.
            Vector3 Rim(float t, float side) => V(4.12f * t, .89f + .22f * t * t, side * 1.04f * (1 - t * t));
            for (int side = -1; side <= 1; side += 2)
            {
                var edge = new Vector3[23];
                for (int j = 0; j < edge.Length; j++)
                {
                    float t = j / 11f - 1;
                    edge[j] = Rim(t, side);
                    if (j == 0) continue;
                    Vector3 a = edge[j - 1], b = edge[j];
                    Vector3 c = V(a.x * .78f, -.21f, a.z * .63f), d = V(b.x * .78f, -.21f, b.z * .63f);
                    Triangle(p, a, b, d, "FFFBDF");
                    Triangle(p, a, d, c, "FFFBDF");
                    Vector3 mid = V(b.x, b.y, 0);
                    if (j < edge.Length - 1) Triangle(p, a, b, mid, "DE8D49");
                    if (j > 1) Triangle(p, a, mid, V(a.x, a.y, 0), "DE8D49");
                }
                Tube(p, edge, .077f, "F8AA57");
            }
            Box(p, V(-1.13f, 1.04f, 0), V(1.48f, .44f, 1.28f), "FFA157", .105f);
            Cylinder(p, V(0, 4.67f, 0), .093f, 7.86f, "FFC581", default, .029f);
            Beam(p, V(-3.73f, 1.77f, 0), V(0, 1.61f, 0), .073f, "FFB66F");
            // 두 장의 돛은 아래쪽 가장자리를 살짝 위로 휘고 바람을 받아 볼록한 곡면으로 만든다.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Cloth(float u, float v)
                {
                    float arch = Mathf.Sin(Mathf.PI * u);
                    float x = (.15f + 3.43f * u + .29f * Mathf.Sin(v * Mathf.PI)) * (1 - v) + .1f * v;
                    float foot = side < 0 ? 1.7f + .16f * u : 1.45f;
                    float y = Mathf.Lerp(foot + .36f * arch, side < 0 ? 8.28f : 7.92f, v);
                    return V(side * x, y, -.54f * arch * (1 - v) * (v + .4f));
                }
                string canvas = side < 0 ? "FFFBE7" : "FFF2D6";
                for (int i = 0; i < 9; i++)
                    for (int j = 0; j < 6; j++)
                    {
                        float u = i / 9f, v = j / 6f;
                        Vector3 a = Cloth(u, v), b = Cloth(u + 1f / 9, v), c = Cloth(u, v + 1f / 6);
                        Triangle(p, a, b, c, canvas);
                        if (j < 5) Triangle(p, b, Cloth(u + 1f / 9, v + 1f / 6), c, canvas);
                    }
            }
        }

        static void PierIsland(Transform parent, Vector3 pos, float size, float yaw)
        {
            var p = Group(parent, "Distant island", pos, V(0, yaw, 0));
            Ball(p, Vector3.zero, V(17, 3.7f, 10) * size, "ECAF90");
            Ball(p, V(-1, .7f, 0) * size, V(13, 5.81f, 9.6f) * size, "83BC49");
            // 해안선을 따라 크기와 기울기가 다른 바위와 둥근 수풀을 교차한다.
            for (int i = -5; i <= 5; i++)
            {
                float h = 4.72f - .12f * i * i + .69f * Mathf.Sin(i * 3.64f + yaw);
                float z = -4.1f + .092f * i * i;
                Ball(p, V(1.46f * i, 0, z) * size, V(3.47f, h, 4.52f) * size,
                    i % 3 == 0 ? "F4C4A4" : "FFDBAB", V(13, 0, -i * 6));
                Ball(p, V(1.17f * i, h * .493f, z + 2.12f) * size, V(3.15f, 2.58f, 3.3f) * size,
                    i % 2 == 0 ? "9CCC49" : "65BA53");
                if (i % 2 == 0)
                    Ball(p, V(1.11f * i, h * .68f, z + 2.71f) * size, V(2.14f, 2.25f, 2.14f) * size, "B5DB55");
            }
        }
    }
}
#endif
