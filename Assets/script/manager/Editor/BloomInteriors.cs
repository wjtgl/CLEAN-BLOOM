#if UNITY_EDITOR
using UnityEngine;

namespace CleanBloom.EditorTools
{
    public static partial class BloomScenery
    {
        // 세탁소는 파란 도장과 크림색 몸체, 공방은 살구색 점토와 원목을 기본으로 쓴다.
        const string Enamel = "FFF4E6", PorcelainBlue = "90CCF2", CobaltTrim = "66A6D8";
        const string Tangerine = "FF9F39", Marigold = "FFCA38", ApricotClay = "EC8951";
        const string Beech = "E49B57", HoneyWood = "FFBD74";

        static void Laundry(Transform root)
        {
            string[] linens = { "C3B6E8", "FFD17A", "9CE4C0" };
            foreach (int side in new[] { 1, -1 })
            {
                // 문이 통로를 향하도록 두 줄을 마주 보게 놓는다.
                Vector3 turn = V(0, side == 1 ? 180 : 0, 0);
                string row = side == 1 ? "North" : "South";
                for (int i = 0; i < linens.Length; ++i)
                {
                    var unit = Group(root, $"Washer {row} {i + 1}", V((i - 1) * 1.5f, 0, side * 2.98f), turn);
                    Washer(unit, linens[i]);
                }

                var top = Group(root, "Linen shelf " + row, V(0, 1.93f, side * 2.98f), turn);
                Box(top, V(0, 0, 0), V(4.67f, .14f, 1.04f), PorcelainBlue, .06f);
                Box(top, V(0, .053f, 0), V(4.6f, .055f, 1), "BDE6FF", .02f);
                LinenStack(top, V(side * .29f, .08f, .13f), 2, true);
                LinenStack(top, V(-side * 1.63f, .08f, .05f), 3, false);
                LinenStack(top, V(-side * .95f, .08f, .09f), 2, true);
                Plant(top, V(side * 1.77f, .08f, .18f), .78f);
                Vine(top, V(side * 1.7f, .38f, .54f), .65f);
                Vine(top, V(side * 1.93f, .37f, .54f), .48f);
            }

            LaundryCart(Group(root, "Sunflower cart", V(2.84f, 0, 2.74f), V(0, -79, 0)));
            var niche = Group(root, "Detergents", V(-4.05f, 0, -3.44f));
            ShelfBacking(niche, .83f, .99f, 2.05f, "ADDDFA", "6EA9D5");
            Box(niche, V(0, 1.07f, .2f), V(1.71f, .1f, .47f), PorcelainBlue, .04f);
            Box(niche, V(0, 1.68f, .2f), V(1.71f, .1f, .47f), PorcelainBlue, .04f);
            LinenStack(niche, V(-.34f, 1.12f, .21f), 3, false);
            LinenStack(niche, V(.34f, 1.12f, .21f), 2, true);
            for (int i = -1; i <= 1; ++i)
            {
                var bottle = V(i * .39f, 1.73f, .2f);
                float h = i == 0 ? .58f : .46f;
                Lathe(niche, bottle, i == 0 ? Enamel : "8ADFC2", new Vector2(0, 0),
                    new Vector2(.13f, 0), new Vector2(.15f, .03f), new Vector2(.15f, h - .14f),
                    new Vector2(.135f, h - .09f), new Vector2(.08f, h - .05f), new Vector2(.08f, h));
                Cylinder(niche, bottle + Vector3.up * (h + .035f), .086f, .09f, Tangerine, default, .012f);
            }
            Solid(niche, V(0, 1.41f, .2f), V(1.68f, .72f, .46f));
        }

        static void Washer(Transform p, string cloth)
        {
            Box(p, V(0, .09f, 0), V(1.45f, .18f, .9f), CobaltTrim, .05f);
            Box(p, V(0, .84f, 0), V(1.49f, 1.43f, .94f), Enamel, .075f);
            Box(p, V(0, 1.67f, 0), V(1.49f, .38f, .94f), PorcelainBlue, .1f);
            Solid(p, V(0, .93f, .065f), V(1.5f, 1.86f, 1.08f));
            var outwards = V(90, 0, 0);
            var hub = V(0, .82f, .48f);
            Cylinder(p, hub, .585f, .09f, "6BA8D9", outwards, .034f);
            Cylinder(p, hub + V(0, 0, .056f), .49f, .052f, "567294", outwards);
            Torus(p, hub + V(0, 0, .057f), .52f, .072f, PorcelainBlue, outwards);
            Torus(p, hub + V(0, 0, .067f), .444f, .018f, "DBEEFC", outwards);
            Box(p, hub + V(-.522f, 0, .117f), V(.145f, .38f, .119f), "AFDDF9", .055f);

            // 유리 너머로 보이는 빨래와 위쪽 반사광.
            for (int i = -2; i <= 2; ++i)
                Ball(p, hub + V(i * .134f, -.277f + .033f * i * i, .084f),
                    V(.236f, .22f, .065f), cloth, V(0, 0, 26 * i));
            Ball(p, hub + V(-.10f, -.147f, .105f), V(.32f, .196f, .055f), cloth, V(0, 0, -34));
            Ball(p, hub + V(.125f, -.19f, .122f), V(.33f, .223f, .05f), cloth, V(0, 0, 27));
            Ball(p, hub + V(.193f, .239f, .089f), V(.205f, .045f, .016f), "BCDDF3", V(0, 0, -42));
            Ball(p, hub + V(.286f, .121f, .089f), V(.047f, .047f, .015f), Enamel);
            for (int i = 0; i < 2; ++i)
            {
                var d = V(i * .32f - .2f, 1.682f, .50f);
                Cylinder(p, d, .114f, .07f, "F28232", outwards, .018f);
                Cylinder(p, d + V(0, 0, .039f), .102f, .041f, Tangerine, outwards, .015f);
                Box(p, d + V(.015f, .056f, .06f), V(.018f, .044f, .012f), "FFF0CE", .005f, V(0, 0, -15));
            }
            Box(p, V(.368f, 1.68f, .482f), V(.155f, .066f, .058f), Marigold, .024f);
        }

        static void LinenStack(Transform p, Vector3 bottom, int count, bool yellow)
        {
            for (int i = 0; i < count; i++)
            {
                bool gold = (i % 2 == 0) == yellow;
                var center = bottom + V(0, .076f + .149f * i, .008f * i);
                Box(p, center, V(.617f, .155f, .406f), gold ? "FFDA62" : Enamel, .071f, V(0, i * 3 - 4, 0));
                Box(p, center + V(.198f, .002f, .201f), V(.048f, .065f, .015f),
                    gold ? "FFEFA4" : "FFDDAB", .007f, V(0, i * 3 - 4, 0));
            }
        }

        static void LaundryCart(Transform p)
        {
            const string rim = "FFAF19";
            Solid(p, V(0, .48f, 0), V(1.14f, .96f, .77f));
            Box(p, V(0, .271f, 0), V(1, .112f, .69f), rim, .045f);
            foreach (int sign in new[] { -1, 1 })
            {
                // 열린 노란 바구니, 보강살과 네 바퀴.
                Box(p, V(0, .558f, sign * .337f), V(1.032f, .61f, .064f), Marigold, .026f);
                Box(p, V(sign * .485f, .558f, 0), V(.064f, .61f, .69f), Marigold, .026f);
                Box(p, V(0, .85f, sign * .34f), V(1.105f, .102f, .104f), "FFD648", .045f);
                Box(p, V(sign * .494f, .85f, 0), V(.102f, .102f, .767f), "FFD648", .045f);
                for (int rib = -2; rib <= 2; rib++)
                    Box(p, V(rib * .188f, .55f, sign * .369f), V(.025f, .53f, .02f), rim, .009f);
                for (int wheel = -1; wheel <= 1; wheel += 2)
                {
                    var w = V(.365f * wheel, .135f, .285f * sign);
                    Cylinder(p, w, .135f, .114f, "536679", V(90, 0, 0), .022f);
                    Cylinder(p, w + V(0, 0, sign * .058f), .084f, .032f, Marigold, V(90, 0, 0), .012f);
                }
                Beam(p, V(-.515f, .6f, sign * .292f), V(-.643f, 1.08f, sign * .292f), .045f, rim);
                Ball(p, V(-.643f, 1.08f, sign * .292f), V(.09f, .09f, .09f), rim);
            }
            Beam(p, V(-.643f, 1.08f, -.292f), V(-.643f, 1.08f, .292f), .045f, rim);
        }

        static void ShelfBacking(Transform p, float radius, float baseY, float spring, string rim, string inset)
        {
            // 둥근 벽감의 앞면을 선반보다 뒤로 밀어 넣는다.
            for (int i = 0; i < 2; i++)
            {
                float r = radius - i * .09f;
                float z = .04f + .027f * i;
                string c = i == 0 ? rim : inset;
                Cylinder(p, V(0, spring, z), r, .042f, c, V(90, 0, 0), .012f);
                Box(p, V(0, (spring + baseY) * .5f, z + .004f), V(2 * r, spring - baseY, .042f), c, .01f);
            }
        }

        static void Pottery(Transform root)
        {
            PotteryBench(Group(root, "Potter's table"));
            foreach (int side in new[] { -1, 1 })
            {
                var shelves = Group(root, side > 0 ? "Biscuit ware" : "Stoneware",
                    V(2.85f * side, 0, 3.46f * side), V(0, side > 0 ? 180 : 0, 0));
                ShelfBacking(shelves, 1.06f, .1f, 1.78f, "EE9E6D", "D77B4E");
                for (int shelf = 0; shelf < 3; ++shelf)
                {
                    float h = .23f + shelf * .69f;
                    Box(shelves, V(0, h, .283f), V(2.15f, .126f, .57f), Beech, .045f);
                    Box(shelves, V(0, h + .037f, .56f), V(2.085f, .02f, .017f), HoneyWood, .008f);
                    int n = shelf == 1 ? 4 : 3;
                    for (int i = 0; i < n; i++)
                    {
                        float x = (i - (n - 1) * .5f) * (n == 3 ? .63f : .48f);
                        string c = (i + shelf) % 3 == 0 ? ApricotClay : (i % 2 == 0 ? "FFD1A1" : "FFB580");
                        Jar(shelves, V(x, h + .063f, .32f), n == 3 ? .235f : .19f,
                            shelf == 0 ? .315f : .407f + .066f * (i % 2), c);
                    }
                }
                Solid(shelves, V(0, 1.06f, .27f), V(2.15f, 2.12f, .56f));
                Box(shelves, V(0, 2.99f, .22f), V(2.64f, .126f, .48f), Beech, .05f);
                Plant(shelves, V(.925f, 3.053f, .26f), .62f);
                Vine(shelves, V(.93f, 3.25f, .492f), .91f);
                Vine(shelves, V(1.08f, 3.17f, .49f), .63f);
            }

            // 큰 항아리는 청소 구역 바깥 가장자리에 놓고, 데이지 무늬가 통로를 보게 한다.
            void DaisyJar(float x, float z, float yaw, float r, float h)
            {
                var p = Group(root, "Daisy urn", V(x, 0, z), V(0, yaw, 0));
                Jar(p, Vector3.zero, r, h, ApricotClay);
                Solid(p, V(0, h * .5f, 0), V(r * 1.8f, h, r * 1.8f));
                Daisy(p, V(0, h * .48f, r * .985f), r * .51f, Vector3.forward);
            }

            DaisyJar(-4.31f, -2.78f, -13, .438f, 1.01f);
            DaisyJar(-1.17f, 2.91f, -143, .467f, 1.11f);
            DaisyJar(-.64f, -2.88f, -38, .508f, 1.19f);
            DaisyJar(.48f, -3.02f, -42, .37f, .88f);
            DaisyJar(4.47f, 2.81f, -135, .43f, 1.03f);
            DaisyJar(5.381f, 2.48f, -111, .485f, 1.2f);
            DaisyJar(5.43f, -1.29f, -73, .415f, 1.077f);
            var potted = Group(root, "Kiln garden");
            Plant(potted, V(-5.28f, 0, -2.64f), 1.23f);
            Solid(potted, V(-5.28f, .45f, -2.64f), V(.6f, .9f, .6f));
        }

        static void Jar(Transform p, Vector3 pos, float r, float h, string c)
        {
            Vector2 Ring(float radius, float y) => new Vector2(r * radius, h * y);
            Lathe(p, pos, c, Ring(0, 0), Ring(.63f, 0), Ring(.689f, .023f), Ring(.81f, .109f),
                Ring(.923f, .229f), Ring(.98f, .35f), Ring(1f, .477f), Ring(.983f, .577f),
                Ring(.923f, .7f), Ring(.802f, .819f), Ring(.76f, .879f), Ring(.766f, .934f),
                Ring(.836f, .946f), Ring(.864f, .969f), Ring(.84f, .994f),
                Ring(.79f, 1f), Ring(.711f, .996f), Ring(.684f, .972f), Ring(.684f, .88f));
            Cylinder(p, pos + V(0, h * .878f, 0), r * .694f, .015f, "994D35");
        }

        static void PotteryBench(Transform p)
        {
            Cylinder(p, V(0, .669f, 0), .916f, .199f, HoneyWood, default, .051f);
            Torus(p, V(0, .604f, 0), .899f, .014f, Beech);
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, 45 + 90 * i, 0) * Vector3.forward;
                Beam(p, d * .73f + V(0, .018f, 0), d * .59f + V(0, .618f, 0), .127f, Beech);
            }
            Solid(p, V(0, .38f, 0), V(1.61f, .76f, 1.61f));

            var seat = V(-.917f, 0, -.41f);
            Cylinder(p, seat + V(0, .411f, 0), .29f, .121f, "FFE1B6", default, .044f);
            for (int i = 0; i < 3; ++i)
            {
                var d = Quaternion.Euler(0, 25 + 120 * i, 0) * Vector3.forward;
                Beam(p, seat + d * .222f + V(0, .012f, 0), seat + d * .126f + V(0, .369f, 0), .067f, Beech);
            }
            Solid(p, seat + V(0, .235f, 0), V(.512f, .47f, .512f));

            var wheel = V(0, .77f, .114f);
            Cylinder(p, wheel + V(0, .034f, 0), .476f, .07f, "D27C47", default, .025f);
            Cylinder(p, wheel + V(0, .127f, 0), .415f, .132f, "D4C5C2", default, .021f);
            foreach (float r in new[] { .099f, .224f, .358f })
                Torus(p, wheel + V(0, .191f, 0), r, .006f, "AA9690");

            var cup = V(.077f, .77f, -.555f);
            Cylinder(p, cup + V(0, .131f, 0), .133f, .262f, Enamel, default, .017f);
            Cylinder(p, cup + V(0, .263f, 0), .111f, .007f, "AE6D4E");
            for (int i = -1; i <= 1; i++)
            {
                var d = V(.125f * i, 1f, .235f * i).normalized;
                var basePos = cup + V(.024f * i, .25f, .045f * i);
                var tip = basePos + d * (i == 0 ? .306f : .226f);
                Beam(p, basePos, tip, .021f, "B26536");
                Beam(p, tip - d * .049f, tip + d * .01f, .026f, "FAD8A4");
                Ball(p, tip + d * .053f, V(.08f, .131f, .08f), Enamel, V(i * 13, 0, -i * 7));
            }
        }
    }
}
#endif
