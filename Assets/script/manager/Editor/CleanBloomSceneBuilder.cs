#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanBloom.EditorTools
{
    /// <summary>
    /// 메뉴 [CleanBloom] → 씬 자동 생성.
    /// MainMenu 씬(메인/레벨선택/상점/종료확인)과 Level1~4 (카페/세탁소/공방/선착장)를
    /// 모든 참조가 연결된 상태로 만든다. 화면에는 글자 없이 아이콘(Assets/Art/UI/Icons)과 숫자만 쓴다.
    /// </summary>
    public static class CleanBloomSceneBuilder
    {
        // 씬, 오브젝트 머티리얼, UI 아이콘
        const string SceneDir = "Assets/Scenes";
        const string MatDir = "Assets/Art/image/Materials";
        const string IconDir = "Assets/Art/UI/Icons";
        static string MenuPath => SceneDir + "/" + GameSession.MainMenuScene + ".unity";
        static string LevelPath(int i) => SceneDir + "/" + GameSession.LevelScenes[i] + ".unity";

        // 색
        static readonly Color Cream = new Color(0.87f, 0.96f, 0.91f); // 메뉴 배경(연민트: 크림색 꽃·버튼이 잘 보이게)
        static readonly Color Panel = new Color(0.99f, 0.96f, 0.88f, 0.98f);
        static readonly Color ButtonCol = new Color(0.84f, 0.97f, 0.89f);
        static readonly Color SubButtonCol = new Color(0.99f, 0.95f, 0.85f);
        static readonly Color Dark = new Color(0.12f, 0.15f, 0.16f);
        static readonly Color Orange = new Color(1f, 0.55f, 0.2f);
        static readonly Color Sky = new Color(0.45f, 0.75f, 1f);
        static readonly Color Mint = new Color(0.55f, 0.95f, 0.8f);
        static readonly Color Pink = new Color(1f, 0.55f, 0.75f);
        static readonly Color Gold = new Color(1f, 0.93f, 0.7f);

        // ───────────────────────── 메뉴 ─────────────────────────

        [MenuItem("CleanBloom/씬 자동 생성 (MainMenu + Level1~4)", priority = 0)]
        static void BuildAllMenu() => BuildAll(false);

        /// <summary>silent = true 이면 덮어쓰기 확인/완료 창 없이 실행(자동 재생성 요청용).</summary>
        public static void BuildAll(bool silent)
        {
            bool exists = File.Exists(MenuPath);
            for (int i = 0; i < GameSession.LevelCount; i++) exists |= File.Exists(LevelPath(i));
            if (exists && !silent)
            {
                if (!EditorUtility.DisplayDialog("CleanBloom",
                        "Assets/Scenes 에 MainMenu / Level1~4 씬이 이미 있어요.\n덮어쓸까요? (SampleScene은 그대로)", "덮어쓰기", "취소"))
                    return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AssetDatabase.Refresh();
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Art");
            EnsureFolder("Assets/Art", "image");
            EnsureFolder("Assets/Art/image", "Materials");

            BuildMainMenu();
            var levels = Levels();
            for (int i = 0; i < levels.Length; i++) BuildLevel(i, levels[i]);
            AssetDatabase.SaveAssets();
            AddScenesToBuild();
            EditorSceneManager.OpenScene(MenuPath);

            if (silent) Debug.Log("[CleanBloom] MainMenu, Level1~4 씬을 다시 만들었어요(타이머 UI 포함).");
            else EditorUtility.DisplayDialog("CleanBloom",
                "MainMenu, Level1~4 씬을 만들고 Build Settings에 넣었어요.\nMainMenu에서 Play를 눌러 보세요.", "확인");
        }

        [MenuItem("CleanBloom/저장 초기화 (코인·해금·강화)", priority = 20)]
        static void ResetSave()
        {
            SaveSystem.ResetAll();
            Debug.Log("[CleanBloom] 저장 데이터를 초기화했어요.");
        }

        [MenuItem("CleanBloom/데이터(CSV) 다시 읽기", priority = 10)]
        static void ReloadData()
        {
            AssetDatabase.Refresh();
            DataManager.Reload();
            var sb = new System.Text.StringBuilder("[CleanBloom] CSV 데이터\n");
            foreach (UpgradeType t in System.Enum.GetValues(typeof(UpgradeType)))
                for (int lv = 0; lv <= DataManager.MaxLevel(t); lv++)
                {
                    var d = DataManager.GetUpgrade(t, lv);
                    sb.AppendLine($"{d.itemId} Lv{d.level}: 가격 {d.cost}, 용량 {d.capacity}, {d.workAction} {d.workSeconds}초, {d.stationAction} {d.stationSeconds}초");
                }
            for (int i = 0; i < DataManager.MapIds.Length; i++)
            {
                var r = DataManager.GetReward(i);
                sb.AppendLine($"{r.mapId}: 첫 완료 {r.firstClearCoins}, 다시 {r.repeatClearCoins}, 이어하기 후 지급 {r.allowAfterContinue}");
            }
            for (int i = 0; i < DataManager.MapIds.Length; i++)
            {
                var t = DataManager.GetTimer(i);
                sb.AppendLine($"{t.mapId} 타이머: {t.timeLimitSeconds}초, 경고 {t.warningSeconds}초, 노랑<{t.yellowBelowSeconds} 주황<{t.orangeBelowSeconds} 코랄<{t.coralBelowSeconds}");
            }
            Debug.Log(sb.ToString());
        }

        [MenuItem("CleanBloom/테스트: 코인 +5", priority = 21)]
        static void AddCoins()
        {
            SaveSystem.Data.coins += 5;
            SaveSystem.Save();
            Debug.Log("[CleanBloom] 코인: " + SaveSystem.Data.coins);
        }

        [MenuItem("CleanBloom/테스트: 모든 장소 열기", priority = 22)]
        static void UnlockAll()
        {
            for (int i = 0; i < GameSession.LevelCount - 1; i++) SaveSystem.Data.completed[i] = true;
            SaveSystem.Save();
            Debug.Log("[CleanBloom] 모든 장소를 열었어요.");
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        static void AddScenesToBuild()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == MenuPath);
            list.Insert(0, new EditorBuildSettingsScene(MenuPath, true));
            for (int i = 0; i < GameSession.LevelCount; i++)
            {
                string p = LevelPath(i);
                if (File.Exists(p) && !list.Exists(s => s.path == p))
                    list.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ───────────────────────── 메인 메뉴 씬 ─────────────────────────

        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Cream;
            camGo.tag = "MainCamera";

            MakeEventSystem();
            var canvas = MakeCanvas("MenuCanvas");
            var bg = Img(canvas.transform, "Background", Cream);
            Stretch(bg.rectTransform);

            // ── 메인: 꽃 심벌 아래 재생 버튼, 문 화살표 = 종료
            var main = Stretch(UI("MainPanel", canvas.transform));
            var logo = IconImg(main, "FlowerSymbol", "flower", Pink);
            Place(logo.rectTransform, C, new Vector2(0, 190), new Vector2(280, 280));
            var play = IconBtn(main, "PlayButton", "play", "dot", ButtonCol, Color.white, C, new Vector2(0, -130), new Vector2(220, 220), out _);
            var quit = IconBtn(main, "QuitButton", "exit", "slot", SubButtonCol, Dark, new Vector2(1, 0), new Vector2(-50, 50), new Vector2(120, 120), out _);

            // ── 레벨 선택
            var levelPanel = Stretch(UI("LevelSelectPanel", canvas.transform));
            var lvCoin = CoinCounter(levelPanel, new Vector2(1f, 1f), new Vector2(-50, -40), Dark);

            var lsUI = levelPanel.gameObject.AddComponent<LevelSelectUI>();
            Color[] cardColors =
            {
                new Color(0.7f, 0.93f, 0.84f), new Color(0.72f, 0.86f, 1f),
                new Color(1f, 0.85f, 0.72f), new Color(0.6f, 0.85f, 0.85f)
            };
            string[] cardIcons = { "flower", "drop", "hand", "star" };
            lsUI.cards = new LevelCard[GameSession.LevelCount];
            for (int i = 0; i < GameSession.LevelCount; i++)
            {
                float x = -630f + 420f * i;
                var border = Img(levelPanel, "Card" + (i + 1), Color.white);
                border.sprite = Shape("slot");
                border.type = Image.Type.Simple;
                Place(border.rectTransform, C, new Vector2(x, 20), new Vector2(380, 480));
                var btn = border.gameObject.AddComponent<Button>();
                btn.targetGraphic = border;

                var inner = Img(border.transform, "Picture", cardColors[i]);
                inner.sprite = Shape("slot");
                Inset(inner.rectTransform, 14);
                inner.raycastTarget = false;
                // 장소 그림 자리(아트가 나오면 이 Image의 sprite를 장소 그림으로 교체)
                var placeIcon = IconImg(inner.transform, "PlaceArt", cardIcons[i], new Color(1f, 1f, 1f, 0.85f));
                Place(placeIcon.rectTransform, C, new Vector2(0, 10), new Vector2(170, 170));

                // 레벨 번호 = 점 개수
                var dots = Place(UI("LevelDots", inner.transform), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(300, 36));
                var dl = dots.gameObject.AddComponent<HorizontalLayoutGroup>();
                dl.spacing = 12; dl.childAlignment = TextAnchor.MiddleCenter;
                dl.childControlWidth = dl.childControlHeight = false;
                dl.childForceExpandWidth = dl.childForceExpandHeight = false;
                for (int d = 0; d <= i; d++)
                {
                    var dot = IconImg(dots, "Dot", "dot", Dark);
                    dot.rectTransform.sizeDelta = new Vector2(26, 26);
                }

                var check = IconImg(inner.transform, "Check", "check", new Color(0.1f, 0.55f, 0.4f));
                Place(check.rectTransform, new Vector2(0f, 1f), new Vector2(18, -18), new Vector2(80, 80));
                var stamp = IconImg(inner.transform, "FlowerStamp", "flower", Pink);
                Place(stamp.rectTransform, new Vector2(1f, 1f), new Vector2(-18, -18), new Vector2(80, 80));

                var lockImg = Img(inner.transform, "Lock", new Color(0f, 0f, 0f, 0.55f));
                lockImg.sprite = Shape("slot");
                Stretch(lockImg.rectTransform);
                lockImg.raycastTarget = false;
                var lockIcon = IconImg(lockImg.transform, "LockIcon", "lock", Color.white);
                Place(lockIcon.rectTransform, C, new Vector2(0, 10), new Vector2(140, 140));

                lsUI.cards[i] = new LevelCard
                {
                    button = btn, border = border,
                    lockIcon = lockImg.gameObject, checkIcon = check.gameObject, stampIcon = stamp.gameObject
                };
            }
            lsUI.coinText = lvCoin;
            var levelBack = IconBtn(levelPanel, "BackButton", "back", "slot", SubButtonCol, Dark, new Vector2(0f, 0f), new Vector2(50, 50), new Vector2(130, 110), out _);
            var openShop = IconBtn(levelPanel, "ShopButton", "cart", "slot", Gold, Dark, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(200, 120), out _);

            // ── 상점 팝업 (Art/UI/Popup: 바탕, X, 이전/다음). 장소 선택 화면 위에 뜸
            var shopPanel = Stretch(UI("ShopPopup", canvas.transform));
            var shopDim = Img(shopPanel, "Dim", new Color(0f, 0f, 0f, 0.45f));
            Stretch(shopDim.rectTransform);
            var shopBg = PopupBase(shopPanel, "Base", new Vector2(1400, 880), 1f);
            var shopTitle = IconImg(shopPanel, "CartIcon", "cart", Gold);
            Place(shopTitle.rectTransform, C, new Vector2(-560, 330), new Vector2(100, 100));
            var shopCoin = CoinCounter(shopPanel, C, new Vector2(330, 330), Dark);
            var shopClose = PopupButton(shopPanel, "CloseButton", "Close", null, C, new Vector2(640, 380), new Vector2(120, 120));

            var shopUI = shopPanel.gameObject.AddComponent<ShopUI>();
            shopUI.coinText = shopCoin;
            shopUI.plusSprite = Icon("plus");
            shopUI.checkSprite = Icon("check");
            shopUI.coinSprite = Icon("coin");
            shopUI.coinEmptySprite = Icon("coin_empty");
            shopUI.coinColor = Color.white;                 // 컬러 아이콘은 원래 색 그대로
            shopUI.coinLackColor = new Color(1f, 1f, 1f, 0.85f);
            shopUI.rowNormal = new Color(0.2f, 0.45f, 0.35f, 0.07f);
            shopUI.rowSelected = new Color(1f, 0.85f, 0.3f, 0.4f);
            shopUI.stageOff = new Color(0.2f, 0.35f, 0.3f, 0.18f);
            shopUI.capPreview = new Color(0.45f, 0.85f, 0.6f, 0.35f);
            shopUI.capOn = new Color(0.4f, 0.8f, 0.55f);
            shopUI.rowsPerPage = 2;
            string[] equipIcons = { "bag", "mop", "tank", "nozzle" };
            shopUI.rows = new ShopRow[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 120f - 240f * (i % 2); // 한 쪽에 2줄
                var rowRoot = Place(UI("Row" + i, shopPanel), C, new Vector2(0, y), new Vector2(1180, 200));
                var row = new ShopRow { root = rowRoot.gameObject, type = (UpgradeType)i, stagePips = new Image[2], priceCoins = new Image[2] };

                row.rowHighlight = Img(rowRoot, "Highlight", new Color(0.2f, 0.45f, 0.35f, 0.07f));
                row.rowHighlight.sprite = Shape("slot");
                row.rowHighlight.raycastTarget = false;
                Stretch(row.rowHighlight.rectTransform);

                row.icon = IconImg(rowRoot, "Equip", equipIcons[i], Color.white);
                Place(row.icon.rectTransform, C, new Vector2(-480, 0), new Vector2(140, 140));

                for (int p = 0; p < 2; p++)
                {
                    row.stagePips[p] = IconImg(rowRoot, "Stage" + p, "slot", Color.white);
                    Place(row.stagePips[p].rectTransform, C, new Vector2(-340 + 60 * p, 45), new Vector2(46, 46));
                }
                row.capacity = MakePips(rowRoot, "Capacity", C, new Vector2(-120, -30), new Vector2(440, 60), 50, 10, Shape("slot"), TextAnchor.MiddleCenter);

                for (int c = 0; c < 2; c++)
                {
                    row.priceCoins[c] = IconImg(rowRoot, "Price" + c, "coin", Gold);
                    Place(row.priceCoins[c].rectTransform, C, new Vector2(230 + 80 * c, 0), new Vector2(72, 72));
                }

                row.plusButton = IconBtn(rowRoot, "Plus", "plus", "slot", ButtonCol, Color.white, C, new Vector2(470, 0), new Vector2(130, 120), out row.plusIcon);
                shopUI.rows[i] = row;
            }
            shopUI.prevButton = PopupButton(shopPanel, "PrevButton", "Previous", "Previous_Disabled", C, new Vector2(-560, -330), new Vector2(120, 120));
            shopUI.nextButton = PopupButton(shopPanel, "NextButton", "Next", "Next_Disabled", C, new Vector2(560, -330), new Vector2(120, 120));
            shopUI.prevOn = PopupSprite("Previous");
            shopUI.prevOff = PopupSprite("Previous_Disabled");
            shopUI.nextOn = PopupSprite("Next");
            shopUI.nextOff = PopupSprite("Next_Disabled");
            shopUI.confirmButton = IconBtn(shopPanel, "ConfirmButton", "check", "dot", ButtonCol, Color.white, C, new Vector2(0, -330), new Vector2(130, 130), out shopUI.confirmIcon);
            var shopBack = shopClose; // X = 상점 닫기 → 장소 선택

            // ── 종료 확인 + 연결
            var confirm = MakeConfirm(canvas.transform);

            var menu = canvas.gameObject.AddComponent<MainMenuUI>();
            menu.mainPanel = main.gameObject;
            menu.levelSelectPanel = levelPanel.gameObject;
            menu.shopPanel = shopPanel.gameObject;
            menu.confirm = confirm;
            menu.exitIcon = Icon("exit");
            menu.playButton = play;
            menu.quitButton = quit;
            menu.levelBackButton = levelBack;
            menu.openShopButton = openShop;
            menu.shopBackButton = shopBack;

            levelPanel.gameObject.SetActive(false);
            shopPanel.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        // ───────────────────────── 레벨 데이터 (기획서 평면도 12m × 7m) ─────────────────────────
        // 좌표: x -6~6, z -3.5~3.5. 플레이어는 왼쪽 입구(-5.2, 0)에서 +x를 바라보고 시작.
        // 시설 회전 y: -90 = 입구(-x) 쪽, 90 = +x 쪽, 180 = 아래(-z) 쪽, 0 = 위(+z) 쪽을 바라봄

        class Deco
        {
            public PrimitiveType type; public Vector3 pos; public Vector3 scale; public Color color; public string name;
            public Deco(string n, PrimitiveType t, Vector3 p, Vector3 s, Color c) { name = n; type = t; pos = p; scale = s; color = c; }
        }

        class LevelDef
        {
            public string key;
            public Color floor, wall, trashColor, mopColor, sprayColor;
            public string trashName, mopName, sprayName;
            public Vector3[] trash, mop, spray;
            public Vector4[] furnaces;  // x, z, 회전y
            public Vector4[] stations;
            public Deco[] decos = new Deco[0];
        }

        static Vector3 P(float x, float z) => new Vector3(x, 0f, z);
        static Vector4 F(float x, float z, float rotY) => new Vector4(x, 0f, z, rotY);

        static LevelDef[] Levels()
        {
            return new[]
            {
                // 레벨 1 온실 카페: 대상 11 (컵 4, 발자국 4, 마른 흙 3), 화로 1, 급수대 1
                new LevelDef
                {
                    key = "Cafe",
                    floor = new Color(0.95f, 0.92f, 0.82f), wall = new Color(0.72f, 0.92f, 0.85f),
                    trashName = "PaperCup", trashColor = Color.white,
                    mopName = "Footprint", mopColor = new Color(0.35f, 0.22f, 0.12f),
                    sprayName = "DrySoil", sprayColor = new Color(0.6f, 0.45f, 0.28f),
                    trash = new[] { P(-4f, 0.4f), P(-3f, -0.9f), P(-2f, 1.2f), P(-1f, -0.3f) },
                    mop = new[] { P(0.5f, 1.5f), P(1.5f, -1.6f), P(2.6f, 0.5f), P(0f, -2.6f) },
                    spray = new[] { P(-2f, 2.6f), P(-0.5f, 2.6f), P(1f, 2.6f) },
                    furnaces = new[] { F(5.2f, 2.3f, -90) },
                    stations = new[] { F(5.2f, -2.3f, -90) },
                    decos = new[]
                    {
                        new Deco("Flowerbed", PrimitiveType.Cube, new Vector3(-0.5f, 0.25f, 3.25f), new Vector3(4f, 0.5f, 0.5f), new Color(0.45f, 0.7f, 0.4f)),
                        new Deco("PlantPot", PrimitiveType.Cylinder, new Vector3(-5.4f, 0.3f, -3f), new Vector3(0.5f, 0.3f, 0.5f), new Color(0.85f, 0.55f, 0.4f)),
                        new Deco("DaisyChair", PrimitiveType.Cylinder, new Vector3(3.5f, 0.25f, -3.1f), new Vector3(0.6f, 0.25f, 0.6f), new Color(1f, 0.95f, 0.6f)),
                    }
                },
                // 레벨 2 셀프 세탁소: 대상 13 (포장지 5, 비눗물 5, 마른 세제 3), 화로 1(오른쪽 위), 급수대 1(왼쪽 위)
                new LevelDef
                {
                    key = "Laundry",
                    floor = new Color(0.72f, 0.85f, 0.95f), wall = new Color(0.85f, 0.93f, 1f),
                    trashName = "DetergentWrapper", trashColor = new Color(1f, 0.9f, 0.5f),
                    mopName = "SoapPuddle", mopColor = new Color(0.95f, 0.97f, 1f),
                    sprayName = "DryDetergent", sprayColor = new Color(0.55f, 0.6f, 0.75f),
                    trash = new[] { P(-3f, 0.5f), P(-1.5f, -0.6f), P(0f, 0.8f), P(1.5f, -0.4f), P(3f, 0.6f) },
                    mop = new[] { P(-1.5f, 1.9f), P(0f, 1.9f), P(1.5f, 1.9f), P(-0.5f, -1.9f), P(1.5f, -1.9f) },
                    spray = new[] { P(4.2f, -0.5f), P(4.6f, 0.6f), P(3.6f, -1.4f) },
                    furnaces = new[] { F(5.2f, 2.3f, -90) },
                    stations = new[] { F(-3.8f, 2.9f, 180) },
                    decos = new[]
                    {
                        new Deco("Washer_N1", PrimitiveType.Cube, new Vector3(-1.5f, 0.45f, 3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("Washer_N2", PrimitiveType.Cube, new Vector3(0f, 0.45f, 3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("Washer_N3", PrimitiveType.Cube, new Vector3(1.5f, 0.45f, 3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("Washer_S1", PrimitiveType.Cube, new Vector3(-1.5f, 0.45f, -3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("Washer_S2", PrimitiveType.Cube, new Vector3(0f, 0.45f, -3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("Washer_S3", PrimitiveType.Cube, new Vector3(1.5f, 0.45f, -3f), new Vector3(0.9f, 0.9f, 0.8f), Color.white),
                        new Deco("YellowCart", PrimitiveType.Cube, new Vector3(-5.4f, 0.4f, -2.9f), new Vector3(0.8f, 0.8f, 0.6f), new Color(1f, 0.85f, 0.2f)),
                    }
                },
                // 레벨 3 도예 공방: 대상 15 (포장 종이 6, 젖은 점토 5, 굳은 흙 4), 화로 1(위쪽), 급수대 2(서로 반대쪽)
                new LevelDef
                {
                    key = "Pottery",
                    floor = new Color(1f, 0.88f, 0.78f), wall = new Color(0.98f, 0.8f, 0.68f),
                    trashName = "WrappingPaper", trashColor = new Color(0.95f, 0.95f, 0.88f),
                    mopName = "WetClay", mopColor = new Color(0.55f, 0.35f, 0.25f),
                    sprayName = "HardClay", sprayColor = new Color(0.7f, 0.5f, 0.35f),
                    trash = new[] { P(-1.5f, 1.2f), P(0f, 1.3f), P(1.5f, 1.2f), P(-1.5f, -1.2f), P(0f, -1.3f), P(1.5f, -1.2f) },
                    mop = new[] { P(-3.5f, -1.5f), P(-2.2f, -2.4f), P(3f, 1.6f), P(4f, 0.6f), P(2f, 2.5f) },
                    spray = new[] { P(-3.5f, 2.7f), P(-2.3f, 2.7f), P(2.5f, -2.7f), P(3.7f, -2.7f) },
                    furnaces = new[] { F(0f, 3f, 180) },
                    stations = new[] { F(5.2f, -2.6f, -90), F(-5.2f, 2.6f, 90) },
                    decos = new[]
                    {
                        new Deco("LowWorkbench", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(3f, 0.7f, 1.2f), new Color(0.75f, 0.55f, 0.4f)),
                        new Deco("PotteryWheel", PrimitiveType.Cylinder, new Vector3(-3f, 0.3f, -0.6f), new Vector3(0.7f, 0.3f, 0.7f), new Color(0.6f, 0.6f, 0.65f)),
                        new Deco("Jar_1", PrimitiveType.Cylinder, new Vector3(-1f, 0.45f, -3.1f), new Vector3(0.6f, 0.45f, 0.6f), new Color(0.85f, 0.5f, 0.35f)),
                        new Deco("Jar_2", PrimitiveType.Cylinder, new Vector3(1.4f, 0.45f, 3.1f), new Vector3(0.6f, 0.45f, 0.6f), new Color(0.85f, 0.5f, 0.35f)),
                        new Deco("Shelf", PrimitiveType.Cube, new Vector3(3.1f, 0.6f, -3.3f), new Vector3(2f, 1.2f, 0.3f), new Color(0.65f, 0.45f, 0.3f)),
                    }
                },
                // 레벨 4 바닷가 선착장: 대상 17 (포장지 7, 젖은 발자국 6, 소금 자국 4), 화로 2, 급수대 2 (양쪽 끝)
                new LevelDef
                {
                    key = "Dock",
                    floor = new Color(0.9f, 0.78f, 0.6f), wall = new Color(0.25f, 0.65f, 0.65f),
                    trashName = "SnackWrapper", trashColor = new Color(1f, 0.6f, 0.6f),
                    mopName = "WetFootprint", mopColor = new Color(0.45f, 0.35f, 0.25f),
                    sprayName = "SaltMark", sprayColor = new Color(0.97f, 0.97f, 0.97f),
                    trash = new[] { P(-3.5f, 1.8f), P(-2f, -1.8f), P(-0.5f, 1.9f), P(1f, -1.8f), P(2.5f, 1.8f), P(3.5f, -1.4f), P(0f, 0f) },
                    mop = new[] { P(-1.6f, 1.0f), P(-0.3f, 1.1f), P(1.1f, 1.0f), P(-2.8f, 0.3f), P(2.1f, 0.2f), P(-1.0f, -0.8f) },
                    spray = new[] { P(-3.5f, -2.8f), P(-1.8f, -2.8f), P(0.8f, -2.8f), P(2.5f, -2.8f) },
                    furnaces = new[] { F(5.2f, 2.3f, -90), F(-5.2f, -2.3f, 90) },
                    stations = new[] { F(5.2f, -2.3f, -90), F(-5.2f, 2.3f, 90) },
                    decos = new[]
                    {
                        new Deco("Railing_N", PrimitiveType.Cube, new Vector3(0f, 0.5f, 3.35f), new Vector3(12f, 1f, 0.1f), new Color(0.15f, 0.7f, 0.7f)),
                        new Deco("Railing_S", PrimitiveType.Cube, new Vector3(0f, 0.5f, -3.35f), new Vector3(12f, 1f, 0.1f), new Color(0.15f, 0.7f, 0.7f)),
                        new Deco("Kiosk", PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 2.95f), new Vector3(1.4f, 0.8f, 0.8f), new Color(1f, 0.8f, 0.55f)),
                        new Deco("Crate_1", PrimitiveType.Cube, new Vector3(3.9f, 0.3f, -3f), new Vector3(0.6f, 0.6f, 0.6f), new Color(0.7f, 0.5f, 0.3f)),
                        new Deco("Crate_2", PrimitiveType.Cube, new Vector3(-3.9f, 0.3f, 3f), new Vector3(0.6f, 0.6f, 0.6f), new Color(0.7f, 0.5f, 0.3f)),
                    }
                },
            };
        }

        static void BuildLevel(int index, LevelDef d)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            string k = d.key;
            var mFloor = Mat(k + "_Floor", d.floor);
            var mWall = Mat(k + "_Wall", d.wall);
            var mFurnace = Mat("Furnace_Orange", Orange);
            var mWater = Mat("WaterStation_Sky", Sky);
            var mTrash = Mat(k + "_Trash_" + d.trashName, d.trashColor);
            var mMop = Mat(k + "_Stain_" + d.mopName, d.mopColor);
            var mSpray = Mat(k + "_Stain_" + d.sprayName, d.sprayColor);

            // 12m × 7m 바닥과 벽 (벽 너머 대상은 선택되지 않음)
            var env = new GameObject("Environment").transform;
            Prim(PrimitiveType.Plane, "Floor", env, Vector3.zero, new Vector3(1.2f, 1f, 0.7f), mFloor);
            Prim(PrimitiveType.Cube, "Wall_N", env, new Vector3(0, 1.25f, 3.6f), new Vector3(12.4f, 2.5f, 0.2f), mWall);
            Prim(PrimitiveType.Cube, "Wall_S", env, new Vector3(0, 1.25f, -3.6f), new Vector3(12.4f, 2.5f, 0.2f), mWall);
            Prim(PrimitiveType.Cube, "Wall_E", env, new Vector3(6.1f, 1.25f, 0), new Vector3(0.2f, 2.5f, 7f), mWall);
            Prim(PrimitiveType.Cube, "Wall_W", env, new Vector3(-6.1f, 1.25f, 0), new Vector3(0.2f, 2.5f, 7f), mWall);
            foreach (var deco in d.decos)
                Prim(deco.type, deco.name, env, deco.pos, deco.scale, Mat(k + "_" + deco.name, deco.color));

            // 시설
            var facilities = new GameObject("Facilities").transform;
            for (int i = 0; i < d.furnaces.Length; i++)
                BuildFurnace(facilities, "Furnace_" + (i + 1), d.furnaces[i], mFurnace);
            for (int i = 0; i < d.stations.Length; i++)
                BuildWaterStation(facilities, "WaterStation_" + (i + 1), d.stations[i], mWater);

            // 청소 대상
            var targets = new GameObject("CleanTargets").transform;
            for (int i = 0; i < d.trash.Length; i++)
            {
                var t = Prim(PrimitiveType.Cylinder, d.trashName + "_" + (i + 1), targets, d.trash[i] + Vector3.up * 0.12f,
                    new Vector3(0.16f, 0.12f, 0.16f), mTrash);
                t.AddComponent<Trash>();
            }
            for (int i = 0; i < d.mop.Length; i++)
                MakeStain(d.mopName + "_" + (i + 1), targets, d.mop[i], new Vector3(0.9f, 0.005f, 0.6f), mMop, StainType.Mop);
            for (int i = 0; i < d.spray.Length; i++)
                MakeStain(d.sprayName + "_" + (i + 1), targets, d.spray[i], new Vector3(0.8f, 0.02f, 0.8f), mSpray, StainType.Spray);

            // 플레이어
            var interactor = BuildPlayer(new Vector3(-5.2f, 0f, 0f), out var equipment);

            // 레벨 매니저
            var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
            lm.levelIndex = index;

            // UI
            MakeEventSystem();
            var canvas = MakeCanvas("GameCanvas");
            BuildHUD(canvas.transform, equipment, interactor);
            BuildGameMenus(canvas.transform);

            EditorSceneManager.SaveScene(scene, LevelPath(index));
        }

        static Furnace BuildFurnace(Transform parent, string name, Vector4 at, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(new Vector3(at.x, 0f, at.z), Quaternion.Euler(0, at.w, 0));
            Prim(PrimitiveType.Cube, "Body", root.transform, new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 1f), m);
            var hinge = new GameObject("LidHinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0, 1f, -0.5f);
            Prim(PrimitiveType.Cube, "Lid", hinge, new Vector3(0, 0.05f, 0.5f), new Vector3(1.05f, 0.1f, 1.05f),
                Mat("Furnace_Lid", new Color(0.85f, 0.35f, 0.1f)));
            Prim(PrimitiveType.Sphere, "FlameSign", root.transform, new Vector3(0, 1.6f, 0), Vector3.one * 0.3f,
                Mat("Flame_Sign", new Color(1f, 0.4f, 0.1f)), false);

            var f = root.AddComponent<Furnace>();
            f.interactRange = 2f;
            f.lid = hinge;
            return f;
        }

        static WaterStation BuildWaterStation(Transform parent, string name, Vector4 at, Material m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(new Vector3(at.x, 0f, at.z), Quaternion.Euler(0, at.w, 0));
            Prim(PrimitiveType.Cube, "Basin", root.transform, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 0.8f), m);
            Prim(PrimitiveType.Cylinder, "Faucet", root.transform, new Vector3(0, 1.1f, -0.25f), new Vector3(0.1f, 0.25f, 0.1f),
                Mat("Faucet_Metal", new Color(0.8f, 0.85f, 0.9f)));
            Prim(PrimitiveType.Sphere, "DropSign", root.transform, new Vector3(0, 1.6f, 0), Vector3.one * 0.3f,
                Mat("Drop_Sign", new Color(0.3f, 0.6f, 1f)), false);

            var w = root.AddComponent<WaterStation>();
            w.interactRange = 2f;
            return w;
        }

        static void MakeStain(string name, Transform parent, Vector3 pos, Vector3 scale, Material m, StainType type)
        {
            var go = Prim(PrimitiveType.Cylinder, name, parent, pos + Vector3.up * (scale.y + 0.002f), scale, m, false);
            go.AddComponent<BoxCollider>(); // 납작한 얼룩에는 캡슐 대신 박스 콜라이더
            var s = go.AddComponent<Stain>();
            s.type = type;
        }

        static PlayerInteractor BuildPlayer(Vector3 pos, out PlayerEquipment equipment)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 90, 0)); // 입구에서 안쪽(+x)을 바라봄
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            var pc = player.AddComponent<PlayerController>();
            equipment = player.AddComponent<PlayerEquipment>();
            var pi = player.AddComponent<PlayerInteractor>();

            var camGo = new GameObject("CameraPivot");
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            pc.cameraPivot = camGo.transform;
            pi.cam = cam;
            pi.equipment = equipment;

            // 손에 드는 도구 (업그레이드 단계마다 모양이 바뀜)
            var holderGo = new GameObject("ToolHolder");
            holderGo.transform.SetParent(camGo.transform, false);
            holderGo.transform.localPosition = new Vector3(0.36f, -0.3f, 0.62f); // 화면 오른쪽 아래 구석(가운데를 가리지 않게)
            var holder = holderGo.AddComponent<ToolHolder>();
            holder.interactor = pi;

            // 손(모아의 둥근 장갑): 항상 보임. 손등이 보이고 손가락은 앞을 향함
            var hand = new GameObject("Hand");
            hand.transform.SetParent(holderGo.transform, false);
            hand.transform.localPosition = new Vector3(0f, -0.01f, -0.04f);
            hand.transform.localRotation = Quaternion.Euler(15f, -12f, 0f);
            var mGlove = Mat("Moa_Glove", new Color(0.98f, 0.95f, 0.86f));
            Prim(PrimitiveType.Sphere, "Palm", hand.transform, Vector3.zero, new Vector3(0.085f, 0.04f, 0.095f), mGlove, false);
            Prim(PrimitiveType.Cylinder, "Cuff", hand.transform, new Vector3(0f, 0f, -0.055f), new Vector3(0.095f, 0.022f, 0.075f),
                Mat("Moa_Cuff", new Color(0.45f, 0.82f, 0.62f)), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // 손가락 4개: 관절(Pivot)을 X축으로 접으면 주먹을 쥠
            float[] fx = { -0.03f, -0.01f, 0.01f, 0.03f };
            float[] fl = { 1.0f, 1.12f, 1.0f, 0.8f };
            var fingers = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("Finger" + (i + 1)).transform;
                pivot.SetParent(hand.transform, false);
                pivot.localPosition = new Vector3(fx[i], 0.004f, 0.04f);
                var f = Prim(PrimitiveType.Capsule, "Segment", pivot, new Vector3(0f, 0f, 0.024f * fl[i]),
                    new Vector3(0.021f, 0.024f * fl[i], 0.021f), mGlove, false);
                f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                fingers[i] = pivot;
            }
            var thumbPivot = new GameObject("Thumb").transform;
            thumbPivot.SetParent(hand.transform, false);
            thumbPivot.localPosition = new Vector3(-0.042f, -0.004f, 0.005f);
            thumbPivot.localRotation = Quaternion.Euler(0f, -50f, 0f);
            Prim(PrimitiveType.Capsule, "Segment", thumbPivot, new Vector3(0f, 0f, 0.022f), new Vector3(0.023f, 0.022f, 0.023f), mGlove, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // 봉투: 손에 매달린 주황 봉투, 단계마다 커짐
            var bag = new GameObject("Bag");
            bag.transform.SetParent(holderGo.transform, false);
            LeveledVisual(bag.transform, UpgradeType.Bag, PrimitiveType.Sphere,
                new[] { 0.075f, 0.085f, 0.095f }, i => new Vector3(1f, 1.15f, 1f),
                new[] { Orange, new Color(1f, 0.45f, 0.15f), new Color(1f, 0.35f, 0.25f) }, new Vector3(0f, -0.09f, 0.03f));
            // 봉투 묶음 매듭(봉투처럼 보이게)
            Prim(PrimitiveType.Sphere, "Knot", bag.transform, new Vector3(0f, -0.035f, 0.03f), new Vector3(0.035f, 0.03f, 0.035f),
                Mat("Bag_Knot", new Color(0.95f, 0.88f, 0.7f)), false);

            // 걸레: 손잡이 + 단계마다 커지는 민트 스펀지
            var mop = new GameObject("Mop");
            mop.transform.SetParent(holderGo.transform, false);
            mop.transform.localRotation = Quaternion.Euler(20, 0, -10);
            Prim(PrimitiveType.Cylinder, "Stick", mop.transform, new Vector3(0, 0.05f, 0), new Vector3(0.03f, 0.2f, 0.03f),
                Mat("Mop_Stick", new Color(0.85f, 0.75f, 0.55f)), false);
            LeveledVisual(mop.transform, UpgradeType.Mop, PrimitiveType.Cube,
                new[] { 0.085f, 0.1f, 0.115f }, i => new Vector3(1.3f, 0.45f, 0.8f),
                new[] { new Color(0.6f, 0.95f, 0.85f), new Color(0.5f, 0.9f, 0.95f), new Color(0.75f, 0.7f, 1f) },
                new Vector3(0, -0.17f, 0));

            // 분사기: 물통(단계마다 커짐) + 노즐(단계마다 길어짐)
            var sprayer = new GameObject("Sprayer");
            sprayer.transform.SetParent(holderGo.transform, false);
            LeveledVisual(sprayer.transform, UpgradeType.WaterTank, PrimitiveType.Cylinder,
                new[] { 0.065f, 0.075f, 0.085f }, i => new Vector3(1f, 1.4f, 1f),
                new[] { Sky, new Color(0.35f, 0.65f, 1f), new Color(0.25f, 0.5f, 0.95f) }, Vector3.zero);
            LeveledVisual(sprayer.transform, UpgradeType.Nozzle, PrimitiveType.Cube,
                new[] { 0.045f, 0.045f, 0.045f }, i => new Vector3(0.5f, 0.5f, 2f + i * 1.2f),
                new[] { new Color(0.8f, 0.8f, 0.8f), new Color(1f, 0.8f, 0.3f), new Color(1f, 0.55f, 0.75f) },
                new Vector3(0, 0.12f, 0.08f));

            holder.hand = hand;
            holder.fingers = fingers;
            holder.thumb = thumbPivot;
            holder.idle = bag;          // 아무것도 조준하지 않아도 봉투는 보임
            holder.equipment = equipment;
            holder.handAndBag = bag;
            holder.mop = mop;
            holder.sprayer = sprayer;
            return pi;
        }

        /// <summary>단계 0/1/2 오브젝트 3개 + EquipmentVisual 생성.</summary>
        static void LeveledVisual(Transform parent, UpgradeType type, PrimitiveType prim, float[] sizes,
            System.Func<int, Vector3> shape, Color[] colors, Vector3 offset)
        {
            var root = new GameObject(type + "_Visual");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = offset;
            var vis = root.AddComponent<EquipmentVisual>();
            vis.type = type;
            vis.levelObjects = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var go = Prim(prim, "Lv" + i, root.transform, Vector3.zero, Vector3.Scale(Vector3.one * sizes[i], shape(i)),
                    Mat($"Tool_{type}_Lv{i}", colors[i]), false);
                go.SetActive(i == 0);
                vis.levelObjects[i] = go;
            }
        }

        static GameHUD BuildHUD(Transform canvas, PlayerEquipment eq, PlayerInteractor pi)
        {
            var hudRoot = Stretch(UI("HUD", canvas));
            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.equipment = eq;
            hud.interactor = pi;

            // 아이콘
            hud.handIcon = Icon("hand");
            hud.mopIcon = Icon("mop");
            hud.sprayIcon = Icon("spray");
            hud.flameIcon = Icon("flame");
            hud.dropIcon = Icon("drop");
            hud.checkIcon = Icon("check");
            hud.bagIcon = Icon("bag");
            hud.pauseIcon = Icon("pause");

            // 왼쪽 위: 청소한 양(점) + 바닥 완료 체크
            var progBg = Img(hudRoot, "ProgressBg", new Color(0, 0, 0, 0.35f));
            progBg.sprite = Shape("slot");
            Place(progBg.rectTransform, new Vector2(0, 1), new Vector2(30, -30), new Vector2(660, 64));
            hud.progressPips = MakePips(progBg.transform, "ProgressPips", new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(560, 40), 26, 7, Shape("dot"), TextAnchor.MiddleLeft);
            hud.floorCheck = IconImg(progBg.transform, "FloorCheck", "check", Mint);
            Place(hud.floorCheck.rectTransform, new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(52, 52));

            // 오른쪽 위: 꽃 시계 (Art/UI/Timer, Readme 규칙: Base 위에 색 게이지를 같은 크기·중심으로, 숫자는 별도 UI)
            const float timerSize = 230f;
            var timerRoot = Place(UI("Timer", hudRoot), new Vector2(1, 1), new Vector2(-24, -14), new Vector2(timerSize, timerSize));
            var tBase = Img(timerRoot, "Base", Color.white);
            tBase.sprite = TimerSprite("Base");
            tBase.raycastTarget = false;
            Stretch(tBase.rectTransform);
            var fill = Img(timerRoot, "Gauge", Color.white);
            fill.sprite = TimerSprite("Mint");
            fill.raycastTarget = false;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 1f;
            Stretch(fill.rectTransform);
            // 숫자: 512 기준 70 → 비율대로, 색 #064D43
            var tText = Txt(timerRoot, "Time", "05:00", Mathf.RoundToInt(70f * timerSize / 512f), TextAnchor.MiddleCenter,
                new Color(6f / 255f, 77f / 255f, 67f / 255f));
            Place(tText.rectTransform, C, new Vector2(0, -4), new Vector2(timerSize * 0.7f, timerSize * 0.25f));
            var off = IconImg(timerRoot, "NoTimer", "clock", Color.white);
            Place(off.rectTransform, C, new Vector2(0, -4), new Vector2(timerSize * 0.4f, timerSize * 0.4f));
            off.enabled = false;
            hud.timerRoot = timerRoot;
            hud.timerFill = fill;
            hud.timerText = tText;
            hud.timerOffIcon = off;
            hud.gaugeMint = TimerSprite("Mint");
            hud.gaugeYellow = TimerSprite("Yellow");
            hud.gaugeOrange = TimerSprite("Orange");
            hud.gaugeCoral = TimerSprite("Coral");

            // 아래: 봉투 / 걸레 / 물통
            string[] names = { "Bag", "Mop", "Water" };
            string[] icons = { "bag", "mop", "tank" };
            Color[] iconCols = { Orange, Mint, Sky };
            var groups = new RectTransform[3];
            var frames = new Image[3];
            var pips = new PipRow[3];
            for (int i = 0; i < 3; i++)
            {
                groups[i] = Place(UI(names[i], hudRoot), new Vector2(0.5f, 0f), new Vector2(-390 + 390 * i, 26), new Vector2(360, 104));
                frames[i] = Img(groups[i], "Frame", new Color(1, 1, 1, 0.12f));
                frames[i].sprite = Shape("slot");
                Stretch(frames[i].rectTransform);
                var inner = Img(groups[i], "Inner", new Color(0, 0, 0, 0.55f));
                inner.sprite = Shape("slot");
                Inset(inner.rectTransform, 7);
                var ic = IconImg(groups[i], "Icon", icons[i], iconCols[i]);
                Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(72, 72));
                pips[i] = MakePips(groups[i], "Pips", new Vector2(0, 0.5f), new Vector2(104, 0), new Vector2(240, 40), 36, 8, Shape("slot"), TextAnchor.MiddleLeft);
            }
            hud.bagGroup = groups[0]; hud.mopGroup = groups[1]; hud.waterGroup = groups[2];
            hud.bagFrame = frames[0]; hud.mopFrame = frames[1]; hud.waterFrame = frames[2];
            hud.bagPips = pips[0]; hud.mopPips = pips[1]; hud.waterPips = pips[2];

            // 가운데: 작업 원, 조준점, 도구 아이콘, 필요한 시설 아이콘
            var ring = IconImg(hudRoot, "WorkRing", "dot", new Color(0.55f, 0.95f, 0.8f, 0.8f));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            ring.enabled = false;
            Place(ring.rectTransform, C, Vector2.zero, new Vector2(70, 70));
            hud.workRing = ring;

            var cross = IconImg(hudRoot, "Crosshair", "dot", Color.white);
            Place(cross.rectTransform, C, Vector2.zero, new Vector2(10, 10));

            hud.toolHintIcon = IconImg(hudRoot, "ToolHint", "hand", Color.white);
            Place(hud.toolHintIcon.rectTransform, C, new Vector2(0, -78), new Vector2(56, 56));
            AddShadow(hud.toolHintIcon);
            hud.toolHintIcon.enabled = false;

            hud.needIcon = IconImg(hudRoot, "NeedIcon", "flame", Orange);
            Place(hud.needIcon.rectTransform, C, new Vector2(0, 150), new Vector2(120, 120));
            AddShadow(hud.needIcon);
            hud.needIcon.enabled = false;
            return hud;
        }

        static GameMenuUI BuildGameMenus(Transform canvas)
        {
            var ui = canvas.gameObject.AddComponent<GameMenuUI>();
            ui.restartIcon = Icon("restart");
            ui.homeIcon = Icon("home");

            // 일시정지: 큰 일시정지 그림 + [재생] [다시] [집]
            var pause = PopupModal(canvas, "PausePopup", new Vector2(760, 520), out var pBox);
            ui.pausePanel = pause.gameObject;
            ui.pauseCloseButton = PopupButton(pBox, "CloseButton", "Close", null, C, new Vector2(340, 220), new Vector2(110, 110)); // X = 계속하기
            Place(IconImg(pBox, "PauseIcon", "pause_btn", Color.white).rectTransform, C, new Vector2(0, 140), new Vector2(150, 150));
            ui.resumeButton = IconBtn(pBox, "Resume", "play", "dot", ButtonCol, Color.white, C, new Vector2(0, -60), new Vector2(170, 170), out _);
            ui.pauseRestartButton = IconBtn(pBox, "Restart", "restart", "slot", SubButtonCol, Dark, C, new Vector2(-220, -60), new Vector2(120, 120), out _);
            ui.pauseHomeButton = IconBtn(pBox, "Home", "home", "slot", SubButtonCol, Dark, C, new Vector2(220, -60), new Vector2(120, 120), out _);

            // 5분 경과: 빈 시계 + [이어하기(재생, 먼저 선택)] [다시] [집]
            var over = Modal(canvas, "TimeOverPanel", new Vector2(720, 520), out var oBox);
            ui.timeOverPanel = over.gameObject;
            Place(IconImg(oBox, "EmptyClock", "clock", Orange).rectTransform, C, new Vector2(0, 140), new Vector2(150, 150));
            ui.continueButton = IconBtn(oBox, "Continue", "play", "dot", ButtonCol, Color.white, C, new Vector2(0, -60), new Vector2(170, 170), out _);
            ui.timeOverRestartButton = IconBtn(oBox, "Restart", "restart", "slot", SubButtonCol, Dark, C, new Vector2(-220, -60), new Vector2(120, 120), out _);
            ui.timeOverHomeButton = IconBtn(oBox, "Home", "home", "slot", SubButtonCol, Dark, C, new Vector2(220, -60), new Vector2(120, 120), out _);

            // 청소 완료: 큰 체크 + 꽃 도장 + 받은 코인 + 새 장소 별 / [다시] [상점] [집]
            var clear = Modal(canvas, "ClearPanel", new Vector2(820, 640), out var cBox);
            ui.clearPanel = clear.gameObject;
            Place(IconImg(cBox, "BigCheck", "check", Mint).rectTransform, C, new Vector2(0, 200), new Vector2(150, 150));
            ui.clearStampIcon = IconImg(cBox, "FlowerStamp", "flower", Pink);
            Place(ui.clearStampIcon.rectTransform, C, new Vector2(210, 200), new Vector2(110, 110));
            var unlock = IconImg(cBox, "NewPlace", "star", Gold);
            Place(unlock.rectTransform, C, new Vector2(-210, 200), new Vector2(110, 110));
            ui.clearUnlockBadge = unlock.gameObject;

            var coinRow = Place(UI("CoinRow", cBox), C, new Vector2(0, 40), new Vector2(600, 110));
            var cl = coinRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            cl.spacing = 20; cl.childAlignment = TextAnchor.MiddleCenter;
            cl.childControlWidth = cl.childControlHeight = false;
            cl.childForceExpandWidth = cl.childForceExpandHeight = false;
            ui.clearCoinRow = coinRow;
            ui.clearCoinTemplate = IconImg(coinRow, "CoinTemplate", "coin", Gold);
            ui.clearCoinTemplate.rectTransform.sizeDelta = new Vector2(100, 100);
            ui.clearCoinTemplate.gameObject.SetActive(false);

            ui.clearRetryButton = IconBtn(cBox, "Retry", "restart", "slot", ButtonCol, Color.white, C, new Vector2(-230, -190), new Vector2(150, 130), out _);
            ui.clearShopButton = IconBtn(cBox, "Shop", "cart", "slot", Gold, Dark, C, new Vector2(0, -190), new Vector2(150, 130), out _);
            ui.clearHomeButton = IconBtn(cBox, "LevelSelect", "home", "slot", SubButtonCol, Dark, C, new Vector2(230, -190), new Vector2(150, 130), out _);

            ui.confirm = MakeConfirm(canvas);

            pause.gameObject.SetActive(false);
            over.gameObject.SetActive(false);
            clear.gameObject.SetActive(false);
            return ui;
        }

        // ───────────────────────── 3D 헬퍼 ─────────────────────────

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m,
            bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Material Mat(string name, Color c)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(DefaultShader());
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Shader DefaultShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("HDRP/Lit");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        // ───────────────────────── UI 헬퍼 ─────────────────────────

        static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        static Font font;
        static Font UIFont => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>컬러 그림 아이콘: Assets/Art/UI/Icons/icon_{name}.png (색을 입히지 않고 원래 색 그대로)</summary>
        static Sprite Icon(string name) => LoadSprite(IconDir + "/icon_" + name + ".png");

        /// <summary>색을 입혀 쓰는 흰 모양(점/둥근 칸/고리): Assets/Art/UI/Icons/Shapes/shape_{name}.png</summary>
        static Sprite Shape(string name) => LoadSprite(IconDir + "/Shapes/shape_" + name + ".png");

        const string TimerDir = "Assets/Art/UI/Timer";

        /// <summary>타이머 아트: Assets/Art/UI/Timer/Timer_{name}.png (Sprite, Mesh Type Full Rect, Pivot 중앙)</summary>
        static Sprite TimerSprite(string name)
        {
            string path = TimerDir + "/Timer_" + name + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("[CleanBloom] 타이머 그림이 없어요: " + path);
                return null;
            }
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            if (ti.textureType != TextureImporterType.Sprite || st.spriteMeshType != SpriteMeshType.FullRect)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                st.spriteAlignment = (int)SpriteAlignment.Center;
                ti.SetTextureSettings(st);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static bool IsShape(string name) => name == "dot" || name == "slot" || name == "ring" || name == "slot_dashed";

        static Sprite LoadSprite(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("[CleanBloom] 아이콘이 없어요: " + path);
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static Canvas MakeCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        static RectTransform UI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Inset(RectTransform rt, float px)
        {
            Stretch(rt);
            rt.offsetMin = new Vector2(px, px);
            rt.offsetMax = new Vector2(-px, -px);
        }

        static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(Transform parent, string name, Color c)
        {
            var img = UI(name, parent).gameObject.AddComponent<Image>();
            img.color = c;
            return img;
        }

        /// <summary>모양(dot/slot/ring)은 색을 입히고, 그림 아이콘은 원래 색 그대로(투명도만 적용).</summary>
        static Image IconImg(Transform parent, string name, string icon, Color c)
        {
            bool shape = IsShape(icon);
            var img = Img(parent, name, shape ? c : new Color(1f, 1f, 1f, c.a));
            img.sprite = shape ? Shape(icon) : Icon(icon);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform parent, string name, string s, int size, TextAnchor anchor, Color c)
        {
            var t = UI(name, parent).gameObject.AddComponent<Text>();
            t.font = UIFont;
            t.text = s;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = anchor;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void AddShadow(Graphic g)
        {
            var sh = g.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.7f);
            sh.effectDistance = new Vector2(2, -2);
        }

        /// <summary>코인 그림 + 숫자. 숫자 Text를 돌려준다.</summary>
        static Text CoinCounter(Transform parent, Vector2 anchor, Vector2 pos, Color numberColor)
        {
            var root = Place(UI("Coins", parent), anchor, pos, new Vector2(220, 80));
            var coin = IconImg(root, "CoinIcon", "coin", Gold);
            Place(coin.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(72, 72));
            var t = Txt(root, "Count", "0", 56, TextAnchor.MiddleLeft, numberColor);
            Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(88, 0), new Vector2(130, 80));
            return t;
        }

        /// <summary>배경(slot=둥근 네모, dot=원) 위에 아이콘을 얹은 버튼.</summary>
        static Button IconBtn(Transform parent, string name, string icon, string shape, Color bgColor, Color iconColor,
            Vector2 anchor, Vector2 pos, Vector2 size, out Image iconImage)
        {
            var bg = Img(parent, name, bgColor);
            bg.sprite = Shape(shape);
            Place(bg.rectTransform, anchor, pos, size);
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 0.85f);
            cb.selectedColor = new Color(1f, 0.95f, 0.7f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            b.colors = cb;
            iconImage = IconImg(bg.transform, "Icon", icon, iconColor);
            Inset(iconImage.rectTransform, Mathf.Min(size.x, size.y) * 0.2f);
            return b;
        }

        /// <summary>점/칸 줄(PipRow): 가로 정렬 컨테이너 + 꺼진 템플릿 이미지.</summary>
        static PipRow MakePips(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
            float pip, float spacing, Sprite sprite, TextAnchor align)
        {
            var rt = Place(UI(name, parent), anchor, pos, size);
            var lg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            lg.spacing = spacing;
            lg.childAlignment = align;
            lg.childControlWidth = lg.childControlHeight = false;
            lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            var t = Img(rt, "PipTemplate", Color.white);
            t.sprite = sprite;
            t.raycastTarget = false;
            t.rectTransform.sizeDelta = new Vector2(pip, pip);
            t.gameObject.SetActive(false);
            return new PipRow { container = rt, template = t };
        }

        const string PopupDir = "Assets/Art/UI/Popup";

        /// <summary>팝업 아트: Assets/Art/UI/Popup/Popup_{name}.png. border(px)가 있으면 9-slice로 늘여도 모서리 유지.</summary>
        static Sprite PopupSprite(string name, float border = 0f)
        {
            string path = PopupDir + "/Popup_" + name + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("[CleanBloom] 팝업 그림이 없어요: " + path);
                return null;
            }
            var b = new Vector4(border, border, border, border);
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != b)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spriteBorder = b;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>팝업 바탕(초록 테두리 크림 판). 9-slice, cornerScale이 클수록 모서리가 작아짐.</summary>
        static Image PopupBase(Transform parent, string name, Vector2 size, float cornerScale)
        {
            var img = Img(parent, name, Color.white);
            img.sprite = PopupSprite("Base", 140f);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = cornerScale;
            img.raycastTarget = true; // 뒤쪽 클릭 막기
            Place(img.rectTransform, C, Vector2.zero, size);
            return img;
        }

        /// <summary>팝업 버튼(X/이전/다음). disabledName이 있으면 비활성일 때 그 그림으로 바뀜.</summary>
        static Button PopupButton(Transform parent, string name, string spriteName, string disabledName, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, name, Color.white);
            img.sprite = PopupSprite(spriteName);
            img.preserveAspect = true;
            Place(img.rectTransform, anchor, pos, size);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (!string.IsNullOrEmpty(disabledName))
            {
                b.transition = Selectable.Transition.SpriteSwap;
                var st = b.spriteState;
                st.disabledSprite = PopupSprite(disabledName);
                b.spriteState = st;
            }
            else
            {
                var cb = b.colors;
                cb.highlightedColor = new Color(1f, 1f, 0.9f);
                cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
                b.colors = cb;
            }
            return b;
        }

        /// <summary>팝업 아트 바탕을 쓰는 모달. 반환값은 켜고 끌 루트(어두운 판).</summary>
        static RectTransform PopupModal(Transform canvas, string name, Vector2 size, out Transform box)
        {
            var dim = Img(canvas, name, new Color(0, 0, 0, 0.55f));
            Stretch(dim.rectTransform);
            var b = PopupBase(dim.transform, "Base", size, 1.4f);
            box = b.transform;
            return dim.rectTransform;
        }

        /// <summary>화면을 어둡게 덮는 판 + 가운데 상자. 반환값은 켜고 끌 루트.</summary>
        static RectTransform Modal(Transform canvas, string name, Vector2 size, out Transform box)
        {
            var dim = Img(canvas, name, new Color(0, 0, 0, 0.55f));
            Stretch(dim.rectTransform);
            var b = Img(dim.transform, "Box", Panel);
            b.sprite = Shape("slot");
            Place(b.rectTransform, C, Vector2.zero, size);
            box = b.transform;
            return dim.rectTransform;
        }

        /// <summary>확인 창: 동작 아이콘 + [체크] [X].</summary>
        static ConfirmDialog MakeConfirm(Transform canvas)
        {
            var holder = Stretch(UI("ConfirmDialog", canvas));
            var window = Img(holder, "Window", new Color(0, 0, 0, 0.6f));
            Stretch(window.rectTransform);
            var box = Img(window.transform, "Box", Panel);
            box.sprite = Shape("slot");
            Place(box.rectTransform, C, Vector2.zero, new Vector2(620, 440));
            var icon = IconImg(box.transform, "ActionIcon", "restart", Color.white);
            Place(icon.rectTransform, C, new Vector2(0, 90), new Vector2(150, 150));
            var yes = IconBtn(box.transform, "Yes", "check", "dot", ButtonCol, Color.white, C, new Vector2(-130, -110), new Vector2(140, 140), out _);
            var no = IconBtn(box.transform, "No", "cross", "dot", SubButtonCol, Color.white, C, new Vector2(130, -110), new Vector2(140, 140), out _);

            var cd = holder.gameObject.AddComponent<ConfirmDialog>();
            cd.root = window.gameObject;
            cd.actionIcon = icon;
            cd.yesButton = yes;
            cd.noButton = no;
            window.gameObject.SetActive(false);
            return cd;
        }
    }
}
#endif
