#if UNITY_EDITOR
using UnityEngine;

namespace CleanBloom.EditorTools
{
    public static partial class BloomScenery
    {
        const string CafeFrame = "79B88B", CafeTrim = "A5D69B", CafeShade = "589772";
        const string CafeOrange = "FF983E", CafeHoney = "FFCB44", CafeIvory = "FFF5D8";
        const float CafeEave = 2.7f, CafeRise = 1.9f;

        // 입구는 -X, 카운터는 +Z. 창 너머의 정원과 하늘은 프레임 사이로 보인다.
        static void Cafe(Transform root)
        {
            CafeShell(Group(root, "Conservatory"));
            CafeBar(Group(root, "Patisserie", V(-.32f, 0, 3.5f)));
            CafeTable(Group(root, "Daisy table • window", V(-3.13f, 0, 1.93f)));
            CafeTable(Group(root, "Daisy table • garden", V(2.05f, 0, -2.75f), V(0, -90, 0)));

            var lights = Group(root, "Apricot pendants");
            CafePendant(lights, -2, 1.13f, 2.46f);
            CafePendant(lights, -2, -1.91f, 2.65f);
            CafePendant(lights, 2, 1.91f, 2.65f);
            CafePendant(lights, 2, -1.13f, 2.46f);

            var plants = Group(root, "Greenhouse plants");
            CafePlanter(plants, -2.18f, -2.72f, 1.82f);
            CafePlanter(plants, 3.08f, 2.91f, 1.68f);
            CafePlanter(plants, -5.4f, 2.88f, 1.78f);
            CafePlanter(plants, -5.4f, -2.88f, 1.37f);
            CafePlanter(plants, 5.5f, 1.4f, 1.27f);
            CafePlanter(plants, 5.5f, -1.32f, 1.16f);
            Vine(plants, V(-2.12f, 2.89f, 2.82f), 1.18f);
            Vine(plants, V(-2.31f, 2.84f, 2.93f), .83f);
            Vine(plants, V(1.5f, 2.82f, 2.84f), .73f);
            Vine(plants, V(1.98f, 2.72f, -3.38f), .88f);
            Vine(plants, V(-3.99f, 2.72f, -3.35f), 1.27f);
            Vine(plants, V(5.96f, 4.47f, 1.02f), 1.59f);
            Vine(plants, V(5.96f, 4.09f, -2.34f), 1.49f);
        }

        static void CafeShell(Transform shell)
        {
            // 타원형 지붕과 양끝의 아치문은 각각 같은 단면의 보를 따라 연결한다.
            void Arch(float x, float y, float radius, float rise, int pieces, float width)
            {
                var arc = new Vector3[pieces + 1];
                for (int i = 0; i <= pieces; i++)
                {
                    float a = Mathf.PI * i / pieces;
                    arc[i] = V(x, y + rise * Mathf.Sin(a), -radius * Mathf.Cos(a));
                }
                Tube(shell, arc, width * .5f, CafeFrame);
            }

            for (int x = -6; x <= 6; x += 2)
            {
                Arch(x, CafeEave, 3.5f, CafeRise, 40, .145f);
                for (int side = -1; side <= 1; side += 2)
                    Box(shell, V(x, CafeEave * .5f, side * 3.5f), V(.14f, CafeEave, .17f), CafeFrame, .012f);
            }
            for (int i = -3; i <= 3; i++)
            {
                float angle = i * Mathf.PI / 8f;
                Vector3 center = V(0, CafeEave + CafeRise * Mathf.Cos(angle), 3.5f * Mathf.Sin(angle));
                Box(shell, center, V(12, .084f, .084f), CafeTrim, .013f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 3.5f;
                Box(shell, V(0, CafeEave, z), V(12.16f, .16f, .2f), CafeFrame, .018f);
                CafeWainscot(Group(shell, "Side panels", V(0, 0, z)), 12);
                for (int x = -5; x <= 5; x += 2)
                    Box(shell, V(x, 1.71f, z), V(.068f, 1.95f, .09f), CafeTrim);

                float end = side * 6;
                Arch(end, 1.94f, 1.02f, 1.02f, 28, .175f);
                Box(shell, V(end, 3.76f, 0), V(.1f, 1.58f, .105f), CafeFrame);
                Box(shell, V(end, 1.94f, 0), V(.12f, .092f, 2), CafeFrame);
                Box(shell, V(end, .115f, 0), V(.14f, .23f, 2), CafeShade, .015f);
                for (int half = -1; half <= 1; half += 2)
                {
                    var panel = Group(shell, "End panels", V(end, 0, half * 2.26f), V(0, 90, 0));
                    CafeWainscot(panel, 2.48f);
                    Box(shell, V(end, CafeEave, half * 2.1f), V(.145f, .112f, 2.8f), CafeFrame, .012f);
                    Box(shell, V(end, 2.43f, half * 2.34f), V(.112f, 3.32f, .11f), CafeFrame);
                    Box(shell, V(end, 3.56f, half * 1.02f), V(.09f, 1.83f, .092f), CafeFrame);
                    Box(shell, V(end, .97f, half * 1.02f), V(.16f, 1.94f, .15f), CafeFrame, .014f);
                    Box(shell, V(end, 1.45f, half * .056f), V(.14f, 2.9f, .106f), CafeFrame, .013f);
                    Box(shell, V(end, .8f, half * .51f), V(.11f, .07f, 1), CafeFrame);
                    Box(shell, V(end - side * .107f, 1.11f, half * .115f), V(.108f, .324f, .118f), CafeOrange, .052f);
                }
            }
        }

        static void CafeWainscot(Transform panel, float width)
        {
            Box(panel, V(0, .4f, 0), V(width, .8f, .098f), "9BC989");
            int count = Mathf.RoundToInt(width / .265f);
            for (int i = 1; i < count; i++)
                Box(panel, V(width * ((float)i / count - .5f), .42f, 0), V(.012f, .7f, .112f), "80B47B");
            Box(panel, V(0, .078f, 0), V(width, .156f, .172f), CafeFrame, .012f);
            Box(panel, V(0, .745f, 0), V(width, .068f, .14f), CafeShade);
            Box(panel, V(0, .818f, 0), V(width, .105f, .205f), CafeTrim, .017f);
        }

        static void CafePendant(Transform p, float x, float z, float y)
        {
            float hook = CafeEave + CafeRise * Mathf.Sqrt(1f - z * z / (3.5f * 3.5f));
            var lamp = Group(p, "Pendant", V(x, y, z));
            Beam(lamp, V(0, .285f, 0), V(0, hook - y, 0), .018f, "DC883F");
            Cylinder(lamp, V(0, .306f, 0), .074f, .142f, CafeOrange, default, .025f);
            Lathe(lamp, Vector3.zero, CafeOrange, new Vector2(.336f, 0), new Vector2(.331f, .059f),
                new Vector2(.307f, .13f), new Vector2(.254f, .195f), new Vector2(.181f, .25f),
                new Vector2(.091f, .279f), new Vector2(0, .286f));
            Torus(lamp, Vector3.zero, .328f, .014f, "FFBA59");
            Cylinder(lamp, V(0, .025f, 0), .328f, .04f, "FFDC83");
            Glow(lamp, V(0, .013f, 0), V(.348f, .289f, .348f), "FFF3B0");
        }

        static void CafePlanter(Transform p, float x, float z, float height)
        {
            Plant(p, V(x, 0, z), height);
            Solid(p, V(x, .19f * height, z), V(.46f, .38f, .46f) * height);
        }

        static void CafeTable(Transform table)
        {
            Cylinder(table, V(0, .047f, 0), .323f, .094f, CafeFrame, default, .04f);
            Cylinder(table, V(0, .42f, 0), .093f, .76f, CafeFrame);
            Cylinder(table, V(0, .763f, 0), .207f, .103f, CafeShade, default, .032f);
            Cylinder(table, V(0, .846f, 0), .52f, .112f, CafeTrim, default, .03f);
            Solid(table, V(0, .448f, 0), V(.884f, .896f, .884f));

            // 테이블 가운데 작은 머그 화병과 데이지 세 송이.
            Lathe(table, V(0, .902f, 0), CafeOrange, new Vector2(.075f, 0), new Vector2(.097f, .025f),
                new Vector2(.103f, .166f), new Vector2(.1f, .18f), new Vector2(.082f, .18f));
            Cylinder(table, V(0, 1.066f, 0), .096f, .01f, "815744");
            Torus(table, V(0, .999f, -.11f), .061f, .017f, CafeOrange, V(0, 0, 90));
            for (int i = -1; i <= 1; i++)
            {
                Vector3 flower = V(.048f - .072f * i * i, 1.27f - .068f * i * i, .102f * i);
                Beam(table, V(0, 1.054f, 0), flower, .01f, "699943");
                Daisy(table, flower, .076f, V(-.9f, .45f, .54f * i).normalized);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var seat = Group(table, "Flower chair", V(.29f, 0, side * .715f), V(0, -90 - side * 34, 0));
                for (int leg = 0; leg < 4; leg++)
                {
                    int dx = leg < 2 ? -1 : 1, dz = leg % 2 == 0 ? -1 : 1;
                    Beam(seat, V(dx * .185f, .022f, dz * .185f), V(dx * .114f, .459f, dz * .114f),
                        .051f, CafeFrame);
                }
                Cylinder(seat, V(0, .502f, 0), .285f, .126f, CafeHoney, default, .056f);
                Box(seat, V(0, .634f, -.217f), V(.179f, .38f, .093f), CafeFrame, .036f);
                Daisy(seat, V(0, .839f, -.24f), .354f, Vector3.forward);
                Ball(seat, V(0, .839f, -.293f), V(.24f, .24f, .102f), CafeHoney);
                Solid(seat, V(0, .292f, 0), V(.497f, .584f, .497f));
                Solid(seat, V(0, .859f, -.23f), V(.54f, .556f, .129f));
            }
        }

        static void CafeBar(Transform bar)
        {
            // 벽에 붙은 카운터 앞쪽의 흙 얼룩 세 곳은 바닥에 그대로 드러난다.
            Box(bar, V(0, .492f, -.208f), V(3.77f, .984f, .407f), "82B781", .036f);
            for (int i = -8; i <= 8; i++)
                Box(bar, V(.203f * i, .51f, -.412f), V(.012f, .888f, .015f), "629867");
            Box(bar, V(0, .064f, -.213f), V(3.82f, .128f, .434f), CafeFrame, .022f);
            Box(bar, V(0, 1, -.242f), V(3.91f, .122f, .491f), "FFE6BE", .05f);
            Solid(bar, V(0, .528f, -.238f), V(3.87f, 1.056f, .47f));
            Box(bar, V(0, 1.898f, -.071f), V(3.72f, 1.715f, .132f), "93B46A", .024f);
            for (int side = -1; side <= 1; side += 2)
                Box(bar, V(side * 1.832f, 1.897f, -.209f), V(.119f, 1.684f, .392f), CafeFrame, .035f);

            // 천막의 곡면을 따라 줄무늬가 처마의 반원까지 이어진다.
            const float stripe = .36f;
            for (int i = -5; i <= 5; i++)
            {
                string color = i % 2 == 0 ? "FFA556" : "FFD185";
                float x = i * stripe;
                Vector3 previous = V(x, 2.908f, -.012f);
                for (int j = 1; j <= 6; j++)
                {
                    float angle = j * Mathf.PI / 12f;
                    Vector3 next = V(x, 2.375f + .533f * Mathf.Cos(angle), -.012f - Mathf.Sin(angle));
                    Vector3 delta = next - previous;
                    float pitch = -Mathf.Atan2(delta.y, delta.z) * Mathf.Rad2Deg;
                    Box(bar, (previous + next) * .5f, V(stripe, .065f, delta.magnitude + .024f),
                        color, .013f, V(pitch, 0, 0));
                    previous = next;
                }
                Cylinder(bar, V(x, 2.342f, -1.012f), stripe * .5f, .066f, color, V(90, 0, 0), .014f);
            }

            // 두 단 접시 위의 빵과 세라믹 보관병.
            var display = Group(bar, "Pastry stand", V(-.565f, 1.061f, -.324f));
            Cylinder(display, V(0, .013f, 0), .153f, .026f, CafeOrange);
            Cylinder(display, V(0, .079f, 0), .049f, .122f, "E58138");
            Cylinder(display, V(0, .145f, 0), .248f, .045f, CafeOrange, default, .019f);
            Cylinder(display, V(0, .249f, 0), .021f, .212f, "DE833C");
            Cylinder(display, V(0, .363f, 0), .158f, .028f, CafeIvory, default, .012f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                Ball(display, V(.149f * Mathf.Sin(a), .211f, .149f * Mathf.Cos(a)),
                    V(.143f, .113f, .151f), i % 2 == 0 ? "FFC474" : "F5AD56");
            }
            Ball(display, V(0, .409f, 0), V(.18f, .124f, .18f), "FFD091");
            Ball(display, V(0, .478f, 0), V(.065f, .065f, .065f), "F86D4E");
            for (int i = 0; i < 2; i++)
            {
                float x = .582f + .326f * i, h = .275f + .084f * i;
                Cylinder(bar, V(x, 1.061f + h * .5f, -.31f), .128f, h, CafeIvory, default, .035f);
                Cylinder(bar, V(x, 1.064f + h, -.31f), .104f, .052f, "FFCD8D", default, .014f);
                Ball(bar, V(x, 1.104f + h, -.31f), V(.073f, .068f, .073f), CafeOrange);
            }
        }
    }
}
#endif
