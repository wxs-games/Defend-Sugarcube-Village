using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float LayoutWidth = 540f;
        private const float LayoutHeight = 1170f;
        private const float ContentHeight = 960f;
        private const float ContentTop = (LayoutHeight - ContentHeight) * 0.5f;
        private const float PortraitCameraSize = 6.825f;
        private const float BattleHudHeight = 110f;
        private const float BattleHudLineHeight = 30f;
        private GUIStyle captionStyle;
        private GUIStyle statusStyle;
        private GUIStyle compactHudHintStyle, fieldHeading, fieldSmall, fieldClock, fieldCount;
        private GUIStyle labelStyle;
        private GUIStyle journalStyle, characterNameStyle;
        private GUIStyle titleStyle;
        private GUIStyle waveTransitionStyle;
        private GUIStyle buttonStyle;
        private GUIStyle weaponCardCaptionStyle;
        private GUIStyle primaryButtonStyle;
        private GUIStyle homeStageTitleStyle;
        private GUIStyle homeWeaponTitleStyle;
        private GUIStyle homeWeaponCaptionStyle;
        private GUIStyle homeWeaponStatusStyle;
        private bool choosingStage;

        private void CreateArena()
        {
            if (arenaCamera != null && gate != null && barrel != null && spawnBand != null && square != null && circle != null)
            {
                FitCamera();
                return;
            }

            ownsSprites = true;
            GameObject cameraObject = new GameObject("Battle Camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            arenaCamera = cameraObject.AddComponent<Camera>();
            arenaCamera.orthographic = true;
            arenaCamera.clearFlags = CameraClearFlags.SolidColor;
            arenaCamera.backgroundColor = Ink;
            FitCamera();

            square = MakeSprite(false);
            circle = MakeSprite(true);
            Shape("Field", square, new Vector2(0f, 0.62f), new Vector2(5.7f, 8.35f), Steel, 0);
            for (int i = -2; i <= 2; i++)
                Shape("Lane marker", square, new Vector2(i * 0.95f, 0.65f), new Vector2(0.018f, 8.05f),
                    new Color32(57, 74, 84, 255), 1);
            for (int i = -3; i <= 4; i++)
                Shape("Range marker", square, new Vector2(0f, i), new Vector2(5.62f, 0.012f),
                    new Color32(57, 74, 84, 255), 1);

            gate = Shape("Gate", square, new Vector2(0f, DefaultGateY), new Vector2(5.7f, 0.56f), Mint, 2).transform;
            for (int i = -5; i <= 5; i++)
                Shape("Gate segment", square, new Vector2(i * 0.51f, DefaultGateY), new Vector2(0.46f, 0.08f), Steel, 3).transform.SetParent(gate, true);

            Shape("Turret base", circle, DefaultShotOrigin, new Vector2(1.30f, 1.30f), Mint, 6);
            barrel = Shape("Turret barrel pivot", square, DefaultShotOrigin, Vector2.one, Color.white, 7);
            barrel.enabled = false;
            SpriteRenderer muzzle = Shape("Barrel", square, Vector2.zero, new Vector2(0.27f, 0.98f), Color.white, 7);
            muzzle.transform.SetParent(barrel.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.39f, 0f);

            spawnBand = new GameObject("Enemy Spawn Band").transform;
            spawnBand.SetParent(transform, false);
            spawnBand.localPosition = new Vector3(0f, 4.55f, 0f);
            spawnBand.localScale = new Vector3(5.34f, 1f, 1f);
        }

        private void FitCamera()
        {
            SamplePortrait();
            lastScreenWidth = Mathf.Max(1, Screen.width);
            lastScreenHeight = Mathf.Max(1, Screen.height);
            Rect viewport = PortraitViewport(lastScreenWidth, lastScreenHeight);
            fittedPortrait=viewport;
            arenaCamera.orthographicSize = PortraitCameraSize;
            arenaCamera.rect = new Rect(viewport.x / lastScreenWidth, viewport.y / lastScreenHeight,
                viewport.width / lastScreenWidth, viewport.height / lastScreenHeight);
        }

        private static Sprite MakeSprite(bool round, float edgeSoftness = 1f)
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                    byte alpha = round ? (byte)(255f * Mathf.Clamp01((size / 2f - distance) / edgeSoftness)) : (byte)255;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private SpriteRenderer Shape(string objectName, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
        {
            GameObject shape = new GameObject(objectName);
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = shape.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void OnDrawGizmos()
        {
            if (spawnBand == null)
                return;

            Gizmos.color = Amber;
            Gizmos.DrawLine(spawnBand.TransformPoint(Vector3.left * 0.5f), spawnBand.TransformPoint(Vector3.right * 0.5f));
        }

        private void OnDestroy()
        {
            regionMotion?.Dispose();
            if(soleShade) Destroy(soleShade);
            if(livingPlate) Destroy(livingPlate);
            if(fieldMask) Destroy(fieldMask);
            foreach(var plate in gardenPaths) if(plate) Destroy(plate);
            if(pathWall) Destroy(pathWall);
            foreach(var take in bugTakes) if(take!=null)
                foreach(var sprite in take.frames) if(sprite) Destroy(sprite);
            if (dayBarrier) Destroy(dayBarrier);
            if (fieldGround) Destroy(fieldGround);
            if (fieldProps) Destroy(fieldProps);
            Shader.SetGlobalVector("_FrontierSky", Vector4.zero);
            ReleaseContacts();
            if (elementMesh) Destroy(elementMesh);
            if (elementMaterial) Destroy(elementMaterial);
            if (cannonUsesCardFrames && cannonAimFrames != null)
                foreach (Sprite frame in cannonAimFrames) Destroy(frame);
#if UNITY_EDITOR
            StopCannonHumanRecording("playmode_exit");
#endif
            bay?.Release();
            ReleaseNightRig();
            if (mortarArcMaterial != null)
                Destroy(mortarArcMaterial);
            ReleaseDouyinAd();
            ReleaseVehiclePaint();
            Destroy(valleyBreeze);
            Destroy(galleryProjection);
            Destroy(crawlerTurn);
            if (starFrames != null) foreach (var frame in starFrames) Destroy(frame);
            Destroy(roomDusk);
            Destroy(bramOpening);
            ReleaseInterfacePalette();
            Destroy(salvageIcon);
            foreach (Material palette in enemyPalettes)
                if (palette != null)
                    Destroy(palette);
            if (hoverMaterial != null)
                Destroy(hoverMaterial);
            if (buildCarrierStride != null)
                Destroy(buildCarrierStride);
            foreach (Sprite[] frames in hordeArt.Values)
                if (frames != null)
                    foreach (Sprite frame in frames)
                        Destroy(frame);
            foreach (Material material in hordeMotionMaterials.Values)
                if (material != null)
                    Destroy(material);
            if (boarMesh) Destroy(boarMesh);
            if (hordeMesh != null)
                Destroy(hordeMesh);
            foreach (Material stride in beastStrideMaterials)
                if (stride != null)
                    Destroy(stride);
            if (nightBeamMaterial) Destroy(nightBeamMaterial);
            if (nightRingMaterial) Destroy(nightRingMaterial);
            if (impactRing != null)
            {
                Destroy(impactRing[0].texture);
                Destroy(impactRing[0]);
            }
            if (!ownsSprites)
                return;

            if (square != null)
            {
                Destroy(square.texture);
                Destroy(square);
            }
            if (circle != null)
            {
                Destroy(circle.texture);
                Destroy(circle);
            }
        }

        private void OnGUI()
        {
#if UNITY_EDITOR
            if(gardenAuditing && !(state==RunState.Choosing && Event.current.type==EventType.Repaint)) return;
#endif
            InitializeStyles();
            if (story == VillageStory.None) HandleKeyboard();
            else if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Event.current.Use();
                CloseStory();
            }
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            float scale = viewport.width / LayoutWidth;
            if (scale <= 0f)
                return;

            GetPortraitSafeInsets(viewport, scale, out float safeTop, out float safeBottom);
            Vector3 position = new Vector3(viewport.x, viewport.y, 0f);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1f));
            // Paint the table beyond the design viewport, leaving input in design space.
            bool village = story == VillageStory.None && state == RunState.Ready && ShowingVillage;
            bool picker = story==VillageStory.None && state==RunState.Ready && choosingStage &&
                          basePage==BasePage.None && !choosingCharacterGrowth;
            if (village || picker) DrawVillageBackdrop(viewport, scale, safeTop, safeBottom);
            else DrawPortraitEdges(viewport,scale,false);
            GUI.BeginGroup(new Rect(0f, 0f, LayoutWidth, LayoutHeight));
            if (story != VillageStory.None)
            {
                DrawStory(safeTop);
                GUI.EndGroup();
                GUI.matrix=previousMatrix;
                return;
            }

            RewardAd activeAd = rewardAd;
            bool wasEnabled = GUI.enabled;
            bool workshopPrompt = state == RunState.Ready && workshopSupplyRequest.HasValue;
            GUI.enabled = wasEnabled && activeAd == RewardAd.None && !DouyinAdFailed && !workshopPrompt;
#if UNITY_EDITOR
            GUI.enabled &= battleReplay == null;
#endif
            if (state == RunState.Ready)
            {
                if (!village && !picker) Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), Ink);

                DrawBase(safeTop, safeBottom);
            }
            else
            {
                if (Event.current.type == EventType.Repaint) wasOnBaseMap = false;
                DrawFieldParty(BattleHudRect(safeBottom).y);
                DrawHud(safeBottom);
                DrawBossEntrance(safeTop);
                DrawMortarHoldFeedback(viewport, scale);
                if (sniperTrialActive)
                    DrawSniperTrialAmbushWarning(safeTop, safeBottom);
                else if (mortarTrialActive)
                {
                    if (Event.current.type == EventType.Repaint && MortarTrialWarningVisible)
                        DrawTrialEntryWarning(MortarTrialWoundedScout, "左侧来敌", safeTop, safeBottom);
                }
                else if (cannonTrialActive)
                {
                    DrawCannonTrialWarning(safeTop, safeBottom);
                    DrawCannonTrialControls(safeBottom);
                }
                else if (state == RunState.Fighting && !IsWeaponReveal)
                {
                    DrawOpeningCrossfireWarning(safeTop);
                    DrawCampaignCannonCrossfireWarning(safeTop, safeBottom);
#if UNITY_EDITOR
                    DrawCampaignCannonTimingCue();
#endif
                }
                if (ManualCannonActive && !cannonTrialActive)
                    DrawCannonTrialControls(safeBottom);
                if (IsWeaponReveal && state == RunState.Fighting)
                    DrawWeaponReveal();
                if (state == RunState.BetweenWaves)
                    DrawWaveTransition();
                if (state == RunState.Paused || state == RunState.ChoosingSupport || state == RunState.ChoosingWaveControl ||
                    state == RunState.Choosing ||
                    state == RunState.Won || state == RunState.Lost)
                {
                    DrawFullShade();
                    BeginCenteredContent();
                    switch (state)
                    {
                        case RunState.Choosing: DrawUpgrades(); break;
                        case RunState.ChoosingSupport: DrawSupportUnlock(); break;
                        case RunState.ChoosingWaveControl: DrawWaveControlChoice(); break;
                        case RunState.Paused:
#if UNITY_EDITOR
                            if (campaignCannonActive)
                            {
                                DrawCampaignCannonComparisonPause();
                                break;
                            }
#endif
                            if (cannonTrialActive)
                                DrawCannonTrialPause();
                            else if (mortarTrialActive)
                                DrawMortarTrialPause();
                            else if (sniperTrialActive)
                                DrawSniperTrialPause();
                            else
                                DrawBattlePause();
                            break;
                        case RunState.Won:
                        case RunState.Lost: DrawResults(state == RunState.Won); break;
                    }
                    GUI.EndGroup();
                }
            }

            if (Event.current.type == EventType.Repaint)
            {
                visibleOffers = offeredThisFrame;
                offeredThisFrame = 0;
            }
            GUI.enabled = wasEnabled;
            if (DouyinAdFailed || (UseLiveAds && activeAd != RewardAd.None))
            {
                DrawFullShade();
                BeginCenteredContent();
                DrawDouyinAdStatus();
                GUI.EndGroup();
            }
            else if (activeAd != RewardAd.None)
            {
                Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), Ink);
                BeginCenteredContent();
                DrawAdPreview(activeAd);
                GUI.EndGroup();
            }
            else if (workshopPrompt)
            {
                DrawFullShade();
                BeginCenteredContent();
                DrawWorkshopSupplyPrompt(workshopSupplyRequest.Value);
                GUI.EndGroup();
            }

            GUI.EndGroup();
            if (state is RunState.Choosing or RunState.ChoosingSupport or RunState.ChoosingWaveControl
                or RunState.Won or RunState.Lost or RunState.Paused || workshopPrompt ||
                DouyinAdFailed || activeAd!=RewardAd.None)
                DrawPortraitEdges(viewport,scale,true);
            GUI.matrix = previousMatrix;
        }

        private void HandleKeyboard()
        {
            Event input = Event.current;
            if (input.type != EventType.KeyDown)
                return;

            if (DouyinAdFailed || (UseLiveAds && rewardAd != RewardAd.None))
            {
                if (DouyinAdFailed && input.keyCode == KeyCode.Escape)
                    DismissDouyinAdError();
                input.Use();
                return;
            }

            if (rewardAd != RewardAd.None)
            {
                if (input.keyCode == KeyCode.Escape)
                {
                    if (confirmAdExit)
                        confirmAdExit = false;
                    else
                        RequestAdClose();
                }
                input.Use();
                return;
            }

            if (state == RunState.Ready && workshopSupplyRequest.HasValue)
            {
                if (input.keyCode == KeyCode.Escape)
                    CloseWorkshopSupplyPrompt();
                input.Use();
                return;
            }

            bool pauseKey = input.keyCode == KeyCode.Escape || input.keyCode == KeyCode.P;
            if (state == RunState.Paused && pauseKey)
            {
                if (confirmingBattleRetreat)
                    confirmingBattleRetreat = false;
                else
                    ResumeBattle();
                input.Use();
            }
            else if ((state == RunState.Fighting || state == RunState.BetweenWaves) && pauseKey)
            {
                PauseBattle();
                input.Use();
            }
            else if (!AutoGarden && state == RunState.Paused && !confirmingBattleRetreat && input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)
            {
#if UNITY_EDITOR
                if (campaignCannonActive)
                    StartCampaignCannonComparison((CannonComparisonMode)(input.keyCode - KeyCode.Alpha1));
                else
#endif
                    SelectControlWeapon(input.keyCode - KeyCode.Alpha1);
                input.Use();
            }
            else if (state == RunState.ChoosingWaveControl &&
                (input.keyCode == KeyCode.Escape || (input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)))
            {
                SelectWaveControlWeapon(input.keyCode == KeyCode.Escape ? selectedWeapon : input.keyCode - KeyCode.Alpha1);
                input.Use();
            }
            else if (state == RunState.ChoosingSupport && (input.keyCode == KeyCode.Alpha1 || input.keyCode == KeyCode.Alpha2))
            {
                SelectFirstSupportWeapon(OpeningSupportOption(input.keyCode - KeyCode.Alpha1));
                input.Use();
            }
            else if (state == RunState.Choosing && input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)
            {
                int index = input.keyCode - KeyCode.Alpha1;
                if (selectedUpgradeCard >= 0)
                    AssignUpgrade(index);
                else
                    PickUpgrade(index);
                input.Use();
            }
            else if (state == RunState.Choosing && input.keyCode == KeyCode.Escape && selectedUpgradeCard >= 0)
            {
                selectedUpgradeCard = -1;
                input.Use();
            }
            else if (state == RunState.Ready && choosingCharacterGrowth && input.keyCode == KeyCode.Escape)
            {
                CloseCharacterGrowth();
                input.Use();
            }
            else if (state == RunState.Ready && basePage != BasePage.None && input.keyCode == KeyCode.Escape)
            {
                LeaveBasePage();
                input.Use();
            }
            else if (state == RunState.Ready && choosingStage && input.keyCode == KeyCode.Escape)
            {
                choosingStage = false;
                input.Use();
            }
            else if (state == RunState.Ready && showLoadout && input.keyCode == KeyCode.Escape)
            {
                showLoadout = false;
                input.Use();
            }
            else if (state == RunState.Ready && !showLoadout && !choosingStage && !choosingCharacterGrowth && basePage == BasePage.None && (input.keyCode == KeyCode.Return || input.keyCode == KeyCode.Space))
            {
                StartBattleFromBase();
                input.Use();
            }
        }

        private void InitializeStyles()
        {
            if (captionStyle != null)
                return;

            Font font = Resources.Load<Font>("GateDefenseUI");
            Font bold = Resources.Load<Font>("GateBold");
            Font display = Resources.Load<Font>("GateDisplay");
            captionStyle = new GUIStyle(GUIStyle.none)
            {
                font = font, fontSize = 19, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip
            };
            captionStyle.normal.textColor = ImguiSwatch(Vibe20.Ivory);
            statusStyle = new GUIStyle(captionStyle) { alignment = TextAnchor.MiddleRight };
            compactHudHintStyle = new GUIStyle(statusStyle) { fontSize = 16 };
            fieldHeading = new GUIStyle(captionStyle) { font = bold, fontSize = 18 };
            fieldHeading.normal.textColor = ImguiSwatch(FieldPaper);
            fieldSmall = new GUIStyle(captionStyle) { fontSize = 16 };
            fieldSmall.normal.textColor = ImguiSwatch(FieldMist);
            fieldClock = new GUIStyle(fieldHeading) { alignment = TextAnchor.MiddleCenter };
            fieldClock.normal.textColor = ImguiSwatch(FieldGold);
            fieldCount = new GUIStyle(fieldSmall) { alignment = TextAnchor.MiddleCenter };
            labelStyle = new GUIStyle(captionStyle) { fontSize = 24, font = bold };
            labelStyle.normal.textColor = ImguiSwatch(Vibe20.Ivory);
            journalStyle = new GUIStyle(captionStyle) { font = Resources.Load<Font>("GateJournal") };
            characterNameStyle = new GUIStyle(labelStyle) { font = display };
            titleStyle = new GUIStyle(characterNameStyle) { fontSize = 42 };
            waveTransitionStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUIStyle.none)
            {
                font = bold, fontSize = 23, alignment = TextAnchor.MiddleCenter
            };
            buttonStyle.normal.textColor = ImguiSwatch(Vibe20.Ivory);
            buttonStyle.hover.textColor = ImguiSwatch(Vibe20.Ivory);
            buttonStyle.active.textColor = ImguiSwatch(Vibe20.Ivory);
            weaponCardCaptionStyle = new GUIStyle(captionStyle) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            homeWeaponTitleStyle = new GUIStyle(buttonStyle) { font = display, fontSize = 28 };
            homeWeaponCaptionStyle = new GUIStyle(weaponCardCaptionStyle) { clipping = TextClipping.Overflow };
            homeWeaponStatusStyle = new GUIStyle(homeWeaponCaptionStyle) { fontSize = 18, font = bold };
            primaryButtonStyle = new GUIStyle(labelStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            primaryButtonStyle.normal.textColor = ImguiSwatch(Ink);
            homeStageTitleStyle = new GUIStyle(characterNameStyle) { fontSize = 32, clipping = TextClipping.Clip };
            InitializePanelSkins();
        }

        private void DrawBase(float safeTop, float safeBottom)
        {
            const float margin = 32f;
            const float startHeight = 80f;
            float footerY = LayoutHeight - startHeight - Mathf.Max(56f, safeBottom + 20f);
            bool showingHome = ShowingVillage;
            // Rotate only on a visible return to the map. Opening the order page
            // keeps the same guest, even when reached through the task shortcut.
            if (Event.current.type == EventType.Repaint)
            {
                bool map = showingHome;
                if (map && !wasOnBaseMap)
                {
                    if (serviceVisitStarted) serviceGuest = (serviceGuest + 1) % 3;
                    serviceVisitStarted = true;
                    serviceVisitTime = Time.unscaledTime;
                }
                wasOnBaseMap = map;
            }
            if (showingHome)
            {
                DrawGarden(safeTop, safeBottom);
                return;
            }
            if(IsGardenRoom)
            {
                DrawGardenRoom(safeTop,footerY);
                return;
            }
            if (choosingStage && basePage == BasePage.None && !choosingCharacterGrowth)
            {
                DrawStagePicker(footerY);
                return;
            }
            if(AutoGarden && (basePage==BasePage.Repairs || (basePage==BasePage.None && (showLoadout || choosingCharacterGrowth))))
            {
                DrawVillageBench(safeTop,footerY);
                return;
            }
            DrawBaseInterior(safeTop, footerY);
            if (basePage != BasePage.None)
            {
                DrawBasePage(footerY);
                return;
            }
            if (choosingCharacterGrowth)
            {
                DrawCharacterGrowth(footerY);
                return;
            }
            float workshopY = Mathf.Min(713f, footerY - 320f);
            float stageY = workshopY - 395f;

            DrawPanelSkin(new Rect(margin, stageY, 476f, 104f), hudPanelSkin);
            GUI.Label(new Rect(49f, stageY + 8f, 314f, 29f),
                $"第 {stageIndex + 1} 关  ·  {CurrentStage.Brief}  ·  {CurrentStage.Waves} 波", captionStyle);
            GUI.Label(new Rect(48f, stageY + 37f, 318f, 50f), CurrentStage.Name, homeStageTitleStyle);
            DrawButton(new Rect(378f, stageY + 25f, 113f, 57f), "选关", Mint, () =>
            {
                chapterIndex = stageIndex / ChapterSize;
                choosingStage = true;
            });

            int mainWeapon = stageIndex == 0 ? openingWeapon : requestedWeapon;
            DrawControlWeaponPicker(workshopY - 274f);
            DrawMainWeaponWorkshop(workshopY, mainWeapon);
            DrawWorkshopRow(workshopY + 164f, WorkshopUpgradeName(false),
                $"防线耐久 {Mathf.CeilToInt(MaxIntegrity)}  ·  每级 +12", progress.gateRank, false);
            DrawButton(new Rect(margin, footerY, 476, startHeight), "返回基地", Mint, () => showLoadout = false);
        }

        private void DrawMainWeaponWorkshop(float y, int weapon)
        {
            int rank = CharacterRank(weapon);
            int equipment = EquipmentRank(weapon);
            GUI.Label(new Rect(32, y, 246, 36), "主控整备", labelStyle);
            GUI.Label(new Rect(208, y, 300, 36),
                $"烬钢 {progress.salvage} 战术芯片 {progress.training}", statusStyle);

            DrawPanelSkin(new Rect(32, y + 42, 476, 114), listPanelSkin);
            Fill(new Rect(32, y + 42, 4, 114), WeaponAccent[weapon]);
            GUI.Label(new Rect(47, y + 47, 205, 35), $"{ControlWeaponName(weapon)}  Lv.{rank + 1}", characterNameStyle);
            int cost = WorkshopCost(rank);
            string upgradeDetail = rank == MaxCharacterRank ? "等级已满" : $"{cost} 烬钢 + {LeafCost(rank)} 战术芯片";
            GUI.Label(new Rect(47, y + 81, 224, 24), upgradeDetail, compactHudHintStyle);
            GUI.Label(new Rect(286, y + 50, 204, 28), equipment == 0 ? "装备未安装" :
                $"{EquipmentModeName(EquipmentMode(weapon))}  {equipment}/{MaxEquipmentRank} 级", captionStyle);
            DrawButton(new Rect(47, y + 108, 100, 42), "详情", Steel, () => OpenCharacterGrowth(weapon, false));
            DrawButton(new Rect(153, y + 108, 99, 42), "升级", Mint,
                () => UpgradeCharacter(weapon), CanUpgradeCharacter(weapon));
            DrawButton(new Rect(286, y + 102, 204, 48), "装备改造", Mint, () => OpenCharacterGrowth(weapon, true));
        }

        private void DrawStagePicker(float footerY)
        {
            int chapterCount = Mathf.CeilToInt(Stages.Length / (float)ChapterSize);
            PrepareRooms();
            DrawPatrolRoster();
            GardenFrame(new Rect(22,459,496,65),18);
            GUI.Label(new Rect(36,465,260,49), $"第 {chapterIndex + 1} 章  {RegionNames[chapterIndex]}", roomLight);
            RoomButton(new Rect(301,467,99,48), "上一章", Mint, () => chapterIndex--, chapterIndex > 0);
            RoomButton(new Rect(406,467,99,48), "下一章", Mint, () => chapterIndex++, chapterIndex < chapterCount - 1);

            int firstStage = chapterIndex * ChapterSize;
            for (int i = firstStage; i < Mathf.Min(firstStage + ChapterSize, Stages.Length); i++)
            {
                Stage stage = Stages[i];
                Rect panel = new Rect(26, 535 + (i - firstStage) * 88, 488, 81);
                bool unlocked = i <= UnlockedStage;
                bool selected = i == stageIndex;
                RoomPanel(panel);
                if(selected) GardenBox(new Rect(37,panel.y+13,6,54),Pine,3);
                RoomLabel(new Rect(55, panel.y + 9, 299, 32), $"{i + 1:00}   {stage.Name}", labelStyle);
                RoomLabel(new Rect(55, panel.y + 42, 295, 30), $"{stage.Brief}   ·   {stage.Waves} 波", captionStyle);
                string status = selected ? "当前关卡" : !unlocked ? "未解锁" : i < progress.clearedStages ? "已通关" : "可战斗";
                RoomLabel(new Rect(358, panel.y + 24, 128, 32), status, statusStyle);
                if (unlocked && GUI.Button(panel, GUIContent.none, GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    if (stageIndex != i) retryStageFromBase = -1;
                    stageIndex = i;
                }
            }

            RoomButton(new Rect(32, footerY, 173, 80), "返回", Mint, () => choosingStage = false, sound: UiSound.Back);
            RoomButton(new Rect(218, footerY, 290, 80), $"第 {stageIndex+1} 关 · 出发", Amber, () => {
                choosingStage=false;
                showLoadout=false;
                StartBattleFromBase();
            });
        }

        private void DrawWorkshopRow(float y, string name, string description, int rank, bool gun)
        {
            DrawPanelSkin(new Rect(32, y, 476, 80), listPanelSkin);
            DrawUpgradeIcon(new Rect(46, y + 15, 44, 45), gun ? Upgrade.Power : Upgrade.Mortar);
            GUI.Label(new Rect(101, y + 5, 246, 32), $"{name}  {rank}/{MaxWorkshopRank}", labelStyle);
            GUI.Label(new Rect(101, y + 35, 245, 30), description, captionStyle);
            for (int i = 0; i < MaxWorkshopRank; i++)
                Fill(new Rect(103 + i * 19, y + 66, 14, 3), i < rank ? Vibe20.Mint : Vibe20.Slate);

            int cost = WorkshopCost(rank);
            bool capped = rank >= MaxWorkshopRank;
            DrawButton(new Rect(363, y + 13, 128, 54), capped ? "已满级" : "升级",
                progress.salvage >= cost ? Mint : Amber, () => BuyWorkshopUpgrade(gun), !capped,
                drawContent: capped ? null : face => DrawSalvageAmount(face, "升级", cost, buttonStyle));
        }

        private void DrawWorkshopSupplyPrompt(bool gun)
        {
            string upgrade = WorkshopUpgradeName(gun);
            int rank = gun ? progress.gunRank : progress.gateRank;
            int missing = WorkshopCost(rank) - progress.salvage;
            DrawOverlay(new Rect(32, 330, 476, 300), Amber);
            GUI.Label(new Rect(56, 368, 428, 48), "烬钢不足", titleStyle);
            GUI.Label(new Rect(56, 425, 428, 35), $"升级{upgrade}还差 {missing} 烬钢", labelStyle);

            if (AdsAvailable && SuppliesAvailable)
            {
                Offer(RewardAd.Supplies);
                GUI.Label(new Rect(56, 470, 428, 30), $"每日补给可领取 {SupplyReward} 烬钢", captionStyle);
                DrawButton(new Rect(56, 545, 146, 54), "暂不领取", Mint, CloseWorkshopSupplyPrompt);
                DrawButton(new Rect(218, 545, 266, 54), "看广告领补给", Amber, () => OpenAd(RewardAd.Supplies));
            }
            else
            {
                GUI.Label(new Rect(56, 470, 428, 30), AdsAvailable ? "今日补给已领，战斗可获得烬钢" : "可通过基地委托和战斗获取烬钢", captionStyle);
                DrawButton(new Rect(56, 545, 428, 54), "返回备战", Mint, CloseWorkshopSupplyPrompt);
            }
        }

        private void CloseWorkshopSupplyPrompt()
        {
            workshopSupplyRequest = null;
        }

        private static float menuLeft = LayoutWidth, statusInset;
#if UNITY_WEBGL && TTSDK_MIX_ENGINE && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int Outpost_GetInsets(out Vector4 insets);
        private static Vector4 hostInsets;
        private static int hostWidth, hostHeight;
        private static float refreshInsetsAt;
#endif

        private static Rect BattleHudRect(float safeBottom) =>
            new Rect(18f, LayoutHeight - safeBottom - 6f - BattleHudHeight, LayoutWidth - 36f, BattleHudHeight);

        private void DrawOpeningCrossfireWarning(float safeTop)
        {
            if (Event.current.type != EventType.Repaint || !IsOpeningCrossfire || !FormationReady)
                return;

            float age = CrossfireTime - CrossfireWarningAt;
            if (age < 0f || age >= CrossfireWarningDuration)
                return;

            Vector3 lane = arenaCamera.WorldToViewportPoint(transform.TransformPoint(new Vector3(CrossfireLaneX, 0f, 0f)));
            float x = Mathf.Clamp(lane.x * LayoutWidth, 56f, LayoutWidth - 56f);
            float y = Mathf.Max(46f, safeTop + 16f);
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.18f, age));
            float opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, CrossfireWarningDuration, age));
            float size = Mathf.Lerp(80f, 68f, settle);
            var badge = new Rect(x - size * 0.5f, y, size, size);
            Color gold = WithOpacity(Vibe20.Gold, opacity);
            Color ink = WithOpacity(Vibe20.Ink, opacity);
            Fill(new Rect(badge.x - 3f, badge.y - 3f, size + 6f, size + 8f), ink);
            Fill(badge, gold);
            float stem = y + (size - 40f) * 0.5f;
            Fill(new Rect(x - 5f, stem, 10f, 24f), ink);
            Fill(new Rect(x - 5f, stem + 30f, 10f, 10f), ink);
            // A fixed pointer ties the cue to the entry lane; it isn't a timer.
            for (int i = 0; i < 4; i++)
                Fill(new Rect(x - 16f + i * 4f, badge.yMax + i * 4f, 32f - i * 8f, 4f), gold);
        }

        private void DrawBossEntrance(float safeTop)
        {
            if (state == RunState.Fighting && bossSpawned && Time.time - bossTitleAt < 1.65f)
                DrawImpactTitle(2, Time.time - bossTitleAt, Mathf.Max(safeTop + 160, LayoutHeight * (stageIndex == 0 ? .55f : .31f)));
        }

        private void HudPip(float x, float y, float diameter, Color tone)
        {
            var original = GUI.color;
            GUI.color = ImguiSwatch(tone);
            GUI.DrawTexture(new Rect(x-diameter*.5f,y-diameter*.5f,diameter,diameter),circle.texture);
            GUI.color = original;
        }

        private void DrawWaveRail()
        {
            float t = Mathf.Clamp01(hudWaveProgress);
            int count = WeaponTrialActive ? 1 : Mathf.Max(1, CurrentStage.Waves);
            float filled = (WeaponTrialActive ? t : Mathf.Clamp(Wave-1+t,0,count))/count;
            const float left = 25, span = 385;
            float marker = left + filled*span;
            Fill(new Rect(left,44,span,8),FieldInk);
            Fill(new Rect(left,46,span,4),new Color32(111,133,160,255));
            Fill(new Rect(left,46,span*filled,4),FieldGold);
            for (int k=0; k<=count; k++)
            {
                float x = left + span*k/count;
                bool passed = k <= filled*count;
                HudPip(x,48,15,FieldInk);
                HudPip(x,48,11,passed ? (Color)FieldGold : (Color)FieldMist);
                HudPip(x-1,46,5,passed ? (Color)FieldPaper : (Color)FieldSteel);
            }
            Fill(new Rect(marker-2,31,4,19),FieldInk);
            Fill(new Rect(marker-1,32,2,16),FieldGold);
            Fill(new Rect(marker+1,32,8,8),FieldGold);
            Fill(new Rect(marker+9,34,4,4),FieldGold);
        }

        private void DrawHud(float safeBottom)
        {
            Rect area = BattleHudRect(safeBottom);
            if (AutoGarden)
            {
                DrawGardenSkillStrip(area);
            }
            GUI.BeginGroup(area);
            const float firstRow = 7f;
            const float secondRow = 59f;
            if (pathShown)
                GardenFrame(new Rect(0,0,area.width,area.height),16);
            else
            {
                Fill(new Rect(0,5,area.width,area.height-10),FieldInk);
                Fill(new Rect(5,0,area.width-10,area.height),FieldInk);
                Fill(new Rect(3,7,area.width-6,area.height-14),FieldSteel);
                Fill(new Rect(7,3,area.width-14,area.height-6),FieldSteel);
                Fill(new Rect(9,3,area.width-18,2),FieldMist);
            }
            Fill(new Rect(11,39,412,18),new Color32(37,51,74,255));
            Fill(new Rect(197,8,1,23),WithOpacity(FieldMist,.36f));
            Fill(new Rect(318,8,1,23),WithOpacity(FieldMist,.36f));
            GUI.Label(new Rect(17,5,177,30), WeaponTrialActive ? $"{ControlWeaponName(selectedWeapon)}试验 · 无支援" :
                $"第 {stageIndex + 1} 关    第 {Wave}/{CurrentStage.Waves} 波", fieldHeading);
            DrawWaveRail();
            int seconds = Mathf.CeilToInt(WeaponTrialActive ? SniperTrialDuration - elapsed : WaveTimeLeft);
            bool forming = state == RunState.Fighting && !FormationReady;
            bool betweenWaves = state == RunState.BetweenWaves;
            GUI.Label(new Rect(198,5,119,30),
                state == RunState.Paused ? "已暂停" : betweenWaves ? "本波结束" : forming ? "阵地就位中" : seconds == 0 ? "清理剩余" :
                $"{seconds / 60:00}:{seconds % 60:00}", fieldClock);
            GUI.Label(new Rect(319,5,107,30), $"击退 {kills}", fieldCount);
            if (state == RunState.Fighting || betweenWaves)
            {
                var pause = new Rect(428,4,72,54);
                Fill(new Rect(434,9,59,48),FieldInk);
                Fill(new Rect(436,11,55,42),new Color32(72,92,121,255));
                Fill(new Rect(438,11,51,2),FieldMist);
                if (GUI.Button(pause,GUIContent.none,GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    PauseBattle();
                }
                Fill(new Rect(454,firstRow+14,6,22),FieldPaper);
                Fill(new Rect(468,firstRow+14,6,22),FieldPaper);
            }
            GUI.Label(new Rect(13,secondRow,161,30), $"防线 {Mathf.CeilToInt(integrity)}/{Mathf.CeilToInt(WeaponTrialActive ? SniperTrialGate : MaxIntegrity)}", fieldHeading);
            GUI.Label(new Rect(170,secondRow,86,30), WeaponTrialActive ? $"漏怪 {sniperTrialLeaks}" : $"构筑 {BuildRankCount}", fieldCount);
            if (!WeaponTrialActive && battleCardLevel < BattleCardLimit)
                Fill(new Rect(180,secondRow+26,66*Mathf.Clamp01(kills/(float)NextCardExperience),2),FieldGold);
            Fill(new Rect(262,64,1,20),FieldMist);
            string controlHint = waveBannerTime > 0f && state == RunState.Fighting
                ? WaveFormationName(Wave) : $"拖动{ControlWeaponName(selectedWeapon)}横移";
            if (forming)
            {
                controlHint = swapDock >= 0 ? $"{ControlWeaponName(requestedWeapon)}换到前排" :
                    deployingWeapon >= 0 ? $"{ControlWeaponName(deployingWeapon)}部署中" : "支援武器就位中";
            }
            else if (selectedWeapon == SniperWeapon)
            {
                bool validAim = sniperAiming && TrySniperDirection(out _);
                int charge = Mathf.FloorToInt(Mathf.Clamp01(sniperHeld / SniperAimDuration) * 100f);
                controlHint = sniperAiming
                    ? !validAim ? "拖向前方恢复瞄准" : charge == 100 ? "满蓄力 · 细线清场" :
                        $"松手快射 · 蓄力 {charge}%"
                    : sniperCooldown > 0f ? dragSniperAim && dragPointer != NoPointer
                        ? "装填中 · 完成后开始瞄准" : $"{ControlWeaponName(SniperWeapon)}装填 {sniperCooldown:0.0}s"
                    : "点击快射 · 按住蓄力";
            }
            else if (selectedWeapon == MortarWeapon && state == RunState.Fighting)
            {
                controlHint = mortarShotPending ? "已锁定落点 · 装填后发射" : dragPointer != NoPointer && dragMortarAim
                    ? mortarDelay > 0f ? "装填中 · 完成后开始蓄力"
                        : mortarAimHeld >= MortarChargeTime ? "蓄力完成 · 松手发射" : "蓄力中 · 可拖动选点"
                    : mortarDelay > 0f ? $"迫击炮装填 {mortarDelay:0.0}s" : "点击快射 · 按住蓄力";
            }
            else if (selectedWeapon == PrecisionCannon && state == RunState.Fighting && waveBannerTime <= 0f)
            {
                controlHint = ManualCannonActive ? (cannonTrialReloading ? "装填中 · 可以横移" :
                    CannonTrialShowFireButton ? "拖炮 · 点射击" : "左键拖炮 · 侧键点射") :
                    CannonPrecisionReady ? "已稳炮 · 对线自动破甲" : "拖动对线 · 自动直射";
            }
            if (forming && !WeaponTrialActive && swapDock<0 && deployingWeapon==selectedWeapon)
            {
                if (spare[selectedWeapon]) controlHint=ControlWeaponName(selectedWeapon)+"备用机部署中";
                else if (tunedRun[selectedWeapon]) controlHint="已校准 · 伤害 +3%";
            }
            bool loading = selectedWeapon == MortarWeapon && mortarDelay > 0f ||
                selectedWeapon == SniperWeapon && sniperCooldown > 0f;
            if (!forming && !sniperAiming && !loading && queuedControlWeapon >= 0)
                controlHint = $"下一波主控 {ControlWeaponName(queuedControlWeapon)}";
            if (state == RunState.Fighting && Time.unscaledTime < battleTechniqueUntil)
                controlHint = battleTechniqueHint;
            if (AutoGarden)
                controlHint=Deployed(BaseSite.Salvage) && elapsed<2.2f ? SmithCard.Name+"助阵 · "+SmithCard.Trait : battleCardLevel>=BattleCardLimit ? "自动守村 · 构筑完成" : $"自动守村 · 下次强化 {NextCardExperience}";
            if (ManualCannonActive && !CannonTrialShowFireButton && state == RunState.Fighting && !forming)
                DrawDesktopCannonStatus();
            else
            {
                var hintArea = new Rect(266, secondRow, 224, BattleHudLineHeight);
                GUIContent hint = new GUIContent(controlHint);
                GUI.Label(hintArea, hint, statusStyle.CalcSize(hint).x <= hintArea.width ? statusStyle : compactHudHintStyle);
            }
            bool critical = hudIntegrity < 0.3f;
            Color health = critical
                ? WithOpacity(Vibe20.Coral, 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 8f))
                : FieldJade;
            Fill(new Rect(11,90,area.width-22,14),FieldInk);
            float lifeWidth = (area.width-26)*Mathf.Clamp01(hudIntegrity);
            Fill(new Rect(13,92,lifeWidth,9),health);
            Fill(new Rect(13,92,lifeWidth,2),WithOpacity(FieldPaper,.45f));
            for (int n = 1; n < 10; n++)
                Fill(new Rect(13+n*(area.width-26)/10f,92,2,9),FieldInk);
            GUI.EndGroup();
        }

        private void DrawMortarHoldFeedback(Rect viewport, float scale)
        {
            if (state != RunState.Fighting || selectedWeapon != MortarWeapon ||
                dragPointer == NoPointer || !dragMortarAim || mortarMount == null)
                return;

            Vector3 screen = arenaCamera.WorldToScreenPoint(mortarMount.position + Vector3.up * 1.05f);
            float x = Mathf.Clamp((screen.x - viewport.x) / scale - 94f, 8f, LayoutWidth - 196f);
            float y = Mathf.Clamp((Screen.height - screen.y - viewport.y) / scale - 45f, 80f, LayoutHeight - 90f);
            bool reloading = mortarDelay > 0f;
            bool charged = !reloading && mortarAimHeld >= MortarChargeTime;
            float progress = reloading
                ? 1f - Mathf.Clamp01(mortarDelay / Mathf.Max(mortarReloadDuration, mortarDelay))
                : Mathf.Clamp01(mortarAimHeld / MortarChargeTime);
            string label = reloading ? $"装填 {mortarDelay:0.0}s · 保持按住" :
                charged ? "蓄力完成 · 松手发射" : "正在蓄力";
            Color accent = reloading ? Vibe20.Cyan : charged ? Vibe20.Mint : Vibe20.Gold;
            Fill(new Rect(x, y, 188f, 49f), WithOpacity(Vibe20.Ink, 0.94f));
            Fill(new Rect(x, y, 3f, 49f), accent);
            GUI.Label(new Rect(x + 10f, y + 5f, 174f, 28f), label, compactHudHintStyle);
            DrawBar(new Rect(x + 10f, y + 37f, 168f, 6f), progress, accent);
        }

        private string battleTechniqueHint;
        private float battleTechniqueUntil;

        private void ShowBattleTechnique(string hint)
        {
            battleTechniqueHint = hint;
            battleTechniqueUntil = Time.unscaledTime + 1.3f;
        }

        private void DrawWaveTransition()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float fadeIn = (WaveTransitionDuration - waveTransitionRemaining) / 0.18f;
            float opacity = Mathf.Clamp01(Mathf.Min(fadeIn, waveTransitionRemaining / 0.24f));
            string title = $"第 {Wave + 1} 波即将开始";
            var titleArea = new Rect(30f, LayoutHeight * 0.5f - 28f, LayoutWidth - 60f, 56f);
            Color previous = GUI.color;
            GUI.color = ImguiSwatch(WithOpacity(Vibe20.Ink, opacity));
            GUI.Label(new Rect(titleArea.position + Vector2.one * 2f, titleArea.size), title, waveTransitionStyle);
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.Label(titleArea, title, waveTransitionStyle);
            GUI.color = previous;
        }

        private void DrawBattlePause()
        {
            if (confirmingBattleRetreat)
            {
                DrawOverlay(new Rect(30, 305, 480, 345), Amber);
                GUI.Label(new Rect(55, 325, 430, 61), "返回基地整备？", titleStyle);
                GUI.Label(new Rect(55, 396, 430, 36), $"重试第 {stageIndex + 1} 关时，将从第一波开始", captionStyle);
                DrawButton(new Rect(55, 451, 430, 65), "确认返回基地", Amber, ReturnForPreparation);
                DrawButton(new Rect(55, 535, 430, 62), "留在暂停界面", Steel, () => confirmingBattleRetreat = false);
                return;
            }
            if (AutoGarden)
            {
                PrepareRooms();
                GardenFrame(new Rect(30,320,480,310),22);
                GUI.Label(new Rect(55,346,430,54),Application.productName+" · 已暂停",roomLight);
                GUI.Label(new Rect(55,395,430,40),$"{CurrentStage.Name}  ·  第 {Wave} 波",roomLight);
                RoomButton(new Rect(55,450,430,65),"继续守村",Mint,ResumeBattle);
                RoomButton(new Rect(55,534,430,60),"回村整备",Amber,()=>confirmingBattleRetreat=true);
                return;
            }
            DrawOverlay(new Rect(30, 234, 480, 546), Mint);
            GUI.Label(new Rect(55, 252, 430, 61), "战斗暂停", titleStyle);
            bool hasNextWave = Wave < CurrentStage.Waves;
            string instruction = hasNextWave ? "选择下一波的主控武器" : "本关最后一波";
            GUI.Label(new Rect(56, 313, 430, 32), instruction, captionStyle);
            int nextWeapon = queuedControlWeapon >= 0 ? queuedControlWeapon : requestedWeapon;
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                int choice = weapon;
                bool unlocked = WeaponAvailableAt(weapon, Wave);
                bool available = CanQueueControlWeapon(weapon);
                string role = hasNextWave && weapon == nextWeapon ? "下一波主控" :
                    !unlocked ? (available ? "下波可用" : "未解锁") :
                    weapon == requestedWeapon ? "本波主控" : $"支援倍率 {SupportDamageScale(weapon):0%}";
                DrawButton(new Rect(55, 358 + weapon * 83, 430, 66), $"{ControlWeaponName(weapon)}    {role}",
                    weapon == nextWeapon ? Mint : Steel, () => SelectControlWeapon(choice), available);
            }
            DrawButton(new Rect(55, 626, 430, 54), "继续战斗", Mint, ResumeBattle);
            DrawButton(new Rect(55, 697, 430, 54), "返回基地整备", Amber, () => confirmingBattleRetreat = true);
        }

        private void DrawWaveControlChoice()
        {
            DrawOverlay(new Rect(30, 234, 480, 430), Mint);
            GUI.Label(new Rect(55, 252, 430, 61), "选择本波主控", titleStyle);
            string subtitle = choosingRetryWeapon ? $"防线已修复 · 重打第 {Wave} 波" : "新武器已就位";
            GUI.Label(new Rect(56, 313, 430, 32), subtitle, captionStyle);
            int row = 0;
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                if (!WeaponAvailableAt(weapon, Wave))
                    continue;

                int choice = weapon;
                bool current = weapon == selectedWeapon;
                string label = current ? $"继续使用{ControlWeaponName(weapon)}" : $"换成{ControlWeaponName(weapon)}";
                DrawButton(new Rect(55, 356 + row * 83, 430, 66), label,
                    current ? Steel : Mint, () => SelectWaveControlWeapon(choice), true, null);
                row++;
            }
        }

        private static string ControlWeaponName(int weapon)
        {
            return weapon switch
            {
                PrecisionCannon => "赤隼",
                MortarWeapon => "坠星",
                SniperWeapon => "夜哨",
                _ => string.Empty
            };
        }

        private static string WorkshopUpgradeName(bool gun) =>
            gun ? $"{ControlWeaponName(PrecisionCannon)}火力" : "防线加固";

        private void DrawControlWeaponPicker(float y)
        {
            bool openingStage = stageIndex == 0;
            GUI.Label(new Rect(32, y, 202, 40), openingStage ? "首发武器" : "前排主控", labelStyle);
            GUI.Label(new Rect(204, y, 303, 40), $"装备 {TeamSize}/3   支援技能 {UnlockedSkills}/5", statusStyle);
            int choice = openingStage ? openingWeapon : requestedWeapon;
            for (int i = PrecisionCannon; i <= SniperWeapon; i++)
            {
                int weapon = i;
                bool chosen = choice == weapon;
                string role = !UnitOwned(i)?UnitLock(i):chosen?"当前主控":"自动支援";
                Rect card = new Rect(32 + i * 162, y + 49, 152, 218);
                Color accent = WeaponAccent[weapon];
                bool held = GUI.enabled && card.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
                Rect face = card;
                if (held)
                    face.y += 2f;
                Rect status = new Rect(face.x + 8f, face.y + 8f, face.width - 16f, 35f);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(new Rect(face.x, face.y + 4f, face.width, face.height), Vibe20.Ink);
                    Fill(face, chosen ? Vibe20.Navy : Vibe20.Steel);
                    Fill(new Rect(face.x, face.y, face.width, chosen ? 3f : 1f),
                        chosen ? accent : (Color)Vibe20.Slate);
                    Fill(status, chosen ? Vibe20.Ink : Vibe20.Steel);
                    Fill(new Rect(face.x + 13f, face.y + 130f, face.width - 26f, 1f), Vibe20.Slate);
                    DrawHomeWeaponArt(face, weapon);
                }

                if (UnitOwned(weapon) && GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    SelectControlWeapon(weapon);
                }
                GUI.Label(status, role, homeWeaponStatusStyle);
                GUI.Label(new Rect(face.x, face.y + 132f, face.width, 44f), ControlWeaponName(weapon),
                    homeWeaponTitleStyle);
                string specialty = weapon == PrecisionCannon ? "横移截击" :
                    weapon == MortarWeapon ? "范围清潮" : "蓄力斩首";
                specialty = $"Lv.{CharacterRank(weapon) + 1}  ·  {specialty}";
                GUI.Label(new Rect(face.x, face.y + 177f, face.width, 29f), specialty,
                    homeWeaponCaptionStyle);
            }
        }

        private void DrawHomeWeaponArt(Rect card, int weapon)
        {
            DrawUnitDisplay(new Rect(card.x+8,card.y+42,card.width-16,86),weapon);
        }

        private void DrawUnitDisplay(Rect artRect, int weapon, float projection = -1)
        {
            float time = Time.unscaledTime;
            float cycle = Mathf.Repeat(time + weapon * 1.37f, weapon == SniperWeapon ? 5.8f : 4.8f);
            Texture2D source = weaponShowcaseArt[weapon];
            Texture2D[] frames = homeWeaponMotion?[weapon];
            if (frames != null && frames.Length > 0)
            {
                source = frames[Mathf.Min(frames.Length - 1,
                    (int)(Mathf.Repeat(time, 4.8f) / 4.8f * frames.Length))];
            }
            Texture art = frames != null && frames.Length > 0 ? source : PaintedWeaponPreview(source, weapon);
            if (art == null)
                return;

            if (projection >= 0 && galleryProjection)
            {
                float aspect = artRect.width * art.height / (artRect.height * art.width);
                galleryProjection.SetVector(ProjectionPhase,new Vector4(time,projection,
                    Mathf.Max(1,aspect)*1.06f,Mathf.Max(1,1/aspect)*1.06f));
                Graphics.DrawTexture(artRect,art,galleryProjection);
                return;
            }
            float recoil = (frames == null || frames.Length == 0) && weapon == PrecisionCannon && cycle > 3.2f && cycle < 3.5f
                ? Mathf.Sin((cycle - 3.2f) / 0.3f * Mathf.PI) * 4f : 0f;
            artRect.y += recoil * artRect.height / 86f;
            GUI.DrawTexture(artRect, art, ScaleMode.ScaleToFit, true);
        }

        private void DrawSupportUnlock()
        {
            DrawOverlay(new Rect(30, 260, 480, 416), Mint);
            GUI.Label(new Rect(55, 281, 430, 61), "选择支援武器", titleStyle);
            GUI.Label(new Rect(56, 347, 430, 34), "通关第 3、7 关扩充阵容", captionStyle);
            for (int index = 0; index < 2; index++)
            {
                int choice = OpeningSupportOption(index);
                Color accent = WeaponAccent[choice];
                Rect card = new Rect(55f + index * 222f, 399f, 208f, 230f);
                DrawButton(card, string.Empty, Mint, () => SelectFirstSupportWeapon(choice), true, null, face =>
                {
                    Fill(new Rect(face.x + 12f, face.y + 12f, face.width - 24f, 3f), accent);
                    DrawHomeWeaponArt(face, choice);
                    GUI.Label(new Rect(face.x, face.y + 139f, face.width, 42f), ControlWeaponName(choice), homeWeaponTitleStyle);
                    string specialty = choice == PrecisionCannon ? "快速直射 · 连续压制" :
                        choice == MortarWeapon ? "全场抛射 · 范围清群" : "贯穿弹道 · 一枪清线";
                    GUI.Label(new Rect(face.x, face.y + 185f, face.width, 33f), specialty, homeWeaponCaptionStyle);
                });
            }
        }

        private string VictoryUnlock() => !firstClear ? "构筑本局有效" : (stageIndex+1) switch
        {
            1=>"开放工匠工坊与首个伙伴位", 2=>"开放方糖仓库", 3=>"开放草莓温室",
            4=>"开放训练场与第 2 个伙伴位", 5=>"开放瞭望塔", 7=>"开放委托邮局，"+KeeperName+"可助阵",
            9=>"开放第 3 个伙伴位", 14=>"开放第 4 个伙伴位",
            _=>"构筑本局有效"
        };

        private void DrawResults(bool won)
        {
            Color accent = won ? Mint : Coral;
            if(pathShown)
            {
                PrepareRooms();
                GardenFrame(new Rect(30,250,480,500),23);
            }
            else DrawOverlay(new Rect(30, 250, 480, 500), accent);
            if (!pathShown && !WeaponTrialActive && wearSettled)
                GUI.Label(new Rect(55,708,430,34), ServiceSummary(),homeWeaponStatusStyle);
            if (pathShown && won && firstClear && stageIndex == 0)
                GUI.Label(new Rect(55,708,430,34),"又是三声……有人在花园那头。",roomLight);
            DrawImpactTitle(won ? 0 : 1, Time.unscaledTime - resultTitleAt, 323);
            GUI.Label(new Rect(55, 371, 430, 42), $"{CurrentStage.Name}   ·   第 {Wave}/{CurrentStage.Waves} 波", labelStyle);
            string rewardLabel = won ? (firstClear ? "首通方糖" : "重打方糖") : "方糖";
            GUI.Label(new Rect(55, 427, 430, 40), $"击倒 {kills}     构筑 {BuildRankCount}     {rewardLabel} +{runReward * (bonusClaimed ? 2 : 1)}", captionStyle);
            if (won)
                GUI.Label(new Rect(55, 467, 430, 28), $"绿叶 +{(firstClear ? 2 : 1)}  ·  {VictoryUnlock()}", captionStyle);

            bool canGrow=pathShown && !won && progress.clearedStages>0 &&
                (GetBaseSite(BaseSite.Salvage).level==0 || CanUpgradeCharacter(PrecisionCannon) ||
                (EquipmentRank(PrecisionCannon)<MaxEquipmentRank && progress.salvage>=EquipmentCost(EquipmentRank(PrecisionCannon))));
            bool suggestPreparation = !won && (IsChapterFinale || canGrow);
            int available = !won && progress.baseOperations != null ? BaseRewardCount(BaseNow, SupplyDay) : 0;
            if (!won && (available > 0 || suggestPreparation))
            {
                string guide = canGrow ? (GetBaseSite(BaseSite.Salvage).level==0 ? "回村建工坊，邀请"+SmithName+"助阵" : "工坊可升级"+ScoutName+"或强化装备") : available > 0 ? $"基地有 {available} 项可领，整备后再挑战" : "回村调整队伍或升级装备";
                GUI.Label(new Rect(55, 467, 430, 28), guide, captionStyle);
            }

            if (won && stageIndex == 0 && GetBaseSite(BaseSite.Salvage).level == 0)
                DrawButton(new Rect(55, 496, 430, 67), "回村建工坊 · 邀请"+SmithName, Mint, OpenFirstWorkshop);
            else if (won && stageIndex < UnlockedStage)
                DrawButton(new Rect(55, 496, 430, 67), "下一关 · 调整队伍", Mint, StartNextStage);
            else if (suggestPreparation)
                DrawButton(new Rect(55, 496, 430, 67), canGrow ? "回村 · 工匠工坊" : "回村整备", Mint, () => {
                    ReturnForPreparation();
                    if(canGrow) EnterGardenSite(BaseSite.Salvage);
                });
            else
                DrawButton(new Rect(55, 496, 430, 67), "再战一局", Mint, ResetRun);

            if (won && AdsAvailable && !bonusClaimed) Offer(RewardAd.DoubleVictory);
            if (CanRetryWave) Offer(RewardAd.RetryWave);
            if (won && AdsAvailable)
                DrawButton(new Rect(55, 575, 430, 58), bonusClaimed ? "双倍奖励已领" : "观看广告 · 双倍方糖",
                    Amber, () => OpenAd(RewardAd.DoubleVictory), !bonusClaimed);
            else if (CanRetryWave)
                DrawButton(new Rect(55, 575, 430, 58), $"看广告重打本波 · 耐久 {RetryWaveIntegrityScale:0%}",
                    Amber, () => OpenAd(RewardAd.RetryWave));

            if (won)
                DrawButton(new Rect(55, AdsAvailable ? 650 : 575, 430, 58), "返回备战", Amber, ReturnToBase, sound: UiSound.Back);
            else
                DrawButton(new Rect(55, CanRetryWave ? 650 : 580, 430, 58),
                    suggestPreparation ? "直接重试" : "回村整备", Steel,
                    suggestPreparation ? (System.Action)ResetRun : ReturnForPreparation);

        }

        private void DrawDouyinAdStatus()
        {
            DrawOverlay(new Rect(30, 325, 480, 310), Amber);
            string title = DouyinAdFailed ? "广告未加载" : douyinAdShowing ? "正在播放广告" : "正在加载广告";
            GUI.Label(new Rect(55, 349, 430, 65), title, titleStyle);
            if (DouyinAdFailed)
            {
                GUI.Label(new Rect(55, 414, 430, 36), "本次没有领取奖励", captionStyle);
                DrawButton(new Rect(55, 464, 430, 60), "重试", Mint, RetryDouyinAd);
                DrawButton(new Rect(55, 545, 430, 58), "关闭", Amber, DismissDouyinAdError, sound: UiSound.Back);
            }
            else
            {
                DrawButton(new Rect(55, 481, 430, 62), "退出广告", Amber, CancelDouyinAd, sound: UiSound.Back);
            }
        }

        private void DrawAdPreview(RewardAd placement)
        {
            GUI.Label(new Rect(28, 28, 310, 34), "广告 · 演示素材", captionStyle);
            DrawButton(new Rect(408, 26, 102, 44), "关闭", Amber, RequestAdClose, !confirmAdExit, UiSound.Back);

            if (adElapsed < AdLoadDuration)
            {
                GUI.Label(new Rect(48, 378, 444, 70), "正在加载广告", titleStyle);
                DrawBar(new Rect(48, 475, 444, 10), adElapsed / AdLoadDuration, Mint);
            }
            else
            {
                float playingTime = adElapsed - AdLoadDuration;
                float progress = Mathf.Clamp01(playingTime / AdVideoDuration);
                Color backdrop = Vibe20.Steel;
                Fill(new Rect(28, 120, 484, 586), backdrop);
                for (int i = 0; i < 6; i++)
                {
                    float x = 44f + i * 70f;
                    float y = 310f + Mathf.Sin(playingTime * 3f + i * 0.9f) * 48f;
                    Fill(new Rect(x, y, 49, 49), i % 2 == 0 ? Mint : Amber);
                }

                string headline = playingTime < 2f ? "轨道快递" : playingTime < 4f ? "穿越风暴" : "把补给准时送到";
                GUI.Label(new Rect(48, 460, 444, 76), headline, titleStyle);
                GUI.Label(new Rect(49, 552, 444, 42), "虚构广告 · 仅供流程演示", captionStyle);
                DrawBar(new Rect(28, 735, 484, 10), progress, Mint);

                int amount = placement == RewardAd.Supplies ? SupplyReward : runReward;
                int seconds = Mathf.CeilToInt(Mathf.Max(0f, AdVideoDuration - playingTime));
                string status = placement == RewardAd.RetryWave
                    ? AdFinished ? "播放完成，关闭可重打本波" : $"剩余 {seconds} 秒 · 完整观看可重打本波"
                    : AdFinished ? $"播放完成，关闭可领 {amount} 烬钢" : $"剩余 {seconds} 秒 · 完整观看可领 {amount} 烬钢";
                if (placement == RewardAd.BaseCrystals)
                    status = AdFinished ? $"播放完成，关闭可领 {AdCrystalReward} 辉晶" : $"剩余 {seconds} 秒 · 完整观看可领奖";
                if (placement == RewardAd.ServiceRush)
                    status = AdFinished ? "播放完成，关闭后完成保养" : $"剩余 {seconds} 秒 · 完整观看完成保养";
                if (placement == RewardAd.Drone || placement == RewardAd.Offline)
                {
                    string extra = placement == RewardAd.Drone ? $"{PatrolSteel} 烬钢" : BaseRewardText(promisedCargo,promisedCargo/4);
                    status = AdFinished ? "关闭可领 " + extra : $"剩余 {seconds} 秒 · 额外 {extra}";
                }
                GUI.Label(new Rect(28, 772, 484, 46), status, captionStyle);
            }

            if (!confirmAdExit)
                return;

            Fill(new Rect(0f, 0f, LayoutWidth, ContentHeight), WithOpacity(Vibe20.Ink, 0.74f));
            DrawOverlay(new Rect(30, 310, 480, 322), Amber);
            GUI.Label(new Rect(55, 330, 430, 66), "提前退出广告？", titleStyle);
            GUI.Label(new Rect(55, 392, 430, 35), "退出后不会获得本次奖励", captionStyle);
            DrawButton(new Rect(55, 453, 430, 58), "继续观看", Mint, () => confirmAdExit = false);
            DrawButton(new Rect(55, 532, 430, 58), "确认退出", Amber, CancelAd, sound: UiSound.Back);
        }

        private void StartNextStage()
        {
            if (state != RunState.Won || stageIndex >= UnlockedStage)
                return;

            int next = stageIndex + 1;
            ReturnToBase();
            stageIndex = next;
            GardenAdventure();
        }

        private void DrawUpgrades()
        {
            if (AutoGarden) { DrawGardenDraft(); return; }
            DrawOverlay(new Rect(30, 234, 480, 546), Mint);
            if (selectedUpgradeCard >= 0)
            {
                DrawUpgradeRecipient(choices[selectedUpgradeCard]);
                return;
            }

            GUI.Label(new Rect(55, 252, 430, 61), "选择战斗构筑", titleStyle);
            GUI.Label(new Rect(56, 313, 430, 30), $"第 {battleCardLevel + 1} 次强化 · 本局有效", captionStyle);

            for (int i = 0; i < Mathf.Min(choices.Length, eligibleUpgrades.Count); i++)
            {
                Rect card = new Rect(55, 365 + i * 108, 430, 93);
                Upgrade upgrade = choices[i];
                bool focused = card.Contains(Event.current.mousePosition);
                UpgradeKind kind = GetUpgradeKind(upgrade);
                Color panel = kind is UpgradeKind.Mechanic or UpgradeKind.Tradeoff ? Vibe20.Plum :
                    kind == UpgradeKind.Repair ? Vibe20.Forest : Vibe20.Navy;
                Color accent = kind == UpgradeKind.Tradeoff ? Vibe20.Gold : kind == UpgradeKind.Mechanic ? Vibe20.Coral :
                    kind == UpgradeKind.Repair ? Vibe20.Mint : Vibe20.Cyan;
                Fill(new Rect(card.x + 2f, card.y + 4f, card.width, card.height), Vibe20.Ink);
                Fill(card, focused ? Color.Lerp(panel, Vibe20.Ivory, 0.12f) : panel);
                Fill(new Rect(card.x + 5f, card.y + 12f, 3f, card.height - 24f), accent);
                Fill(new Rect(card.xMax - 108f, card.y + 12f, 96f, 30f), Vibe20.Ink);
                DrawUpgradeIcon(new Rect(card.x + 27, card.y + 17, 54, 58), upgrade);
                GUI.Label(new Rect(card.x + 98, card.y + 8, 215, 38), $"{i + 1}   {UpgradeName(upgrade)}", labelStyle);
                GUI.Label(new Rect(card.xMax - 102f, card.y + 12f, 84f, 30f), UpgradeKindName(kind), compactHudHintStyle);
                GUI.Label(new Rect(card.x + 98, card.y + 49, 308, 28), UpgradeDescription(upgrade), captionStyle);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    PickUpgrade(i);
                    break;
                }
            }
            DrawButton(new Rect(55, 694, 430, 55), battleRefreshUsed ? "刷新已用完" : "免费刷新一次",
                Steel, RefreshBattleCards, !battleRefreshUsed);

        }

        private static string UpgradeKindName(UpgradeKind kind) => kind switch
        {
            UpgradeKind.Support => "自动支援",
            UpgradeKind.Mechanic => "机制改造",
            UpgradeKind.Repair => "应急修复",
            UpgradeKind.Tradeoff => "双向改造",
            _ => "数值强化"
        };

        private void DrawUpgradeRecipient(Upgrade upgrade)
        {
            GUI.Label(new Rect(55, 252, 430, 61), "装配" + UpgradeName(upgrade), titleStyle);
            string detailLine = GetUpgradeKind(upgrade) == UpgradeKind.Tradeoff ? UpgradeDescription(upgrade) :
                $"{UpgradeKindName(GetUpgradeKind(upgrade))} · 支援位也生效";
            GUI.Label(new Rect(56, 313, 430, 30), detailLine, captionStyle);
            int owner = UpgradeWeapon(upgrade);
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                int recipient = weapon;
                bool allowed = CanAssignUpgrade(upgrade, weapon);
                string detail = !WeaponAvailableAt(weapon, Wave) ? "未解锁" :
                    !allowed ? (owner >= 0 && owner != weapon ? "不兼容" : "已满级") :
                    weapon == selectedWeapon ? "当前主控" : "自动支援";
                var row = new Rect(55, 358 + weapon * 83, 430, 66);
                DrawButton(row, $"{ControlWeaponName(weapon)}    {detail}", Mint,
                    () => AssignUpgrade(recipient), allowed, null);
            }
            DrawButton(new Rect(55, 626, 430, 54), "返回强化列表", Steel, () => selectedUpgradeCard = -1);
        }

        private static int UpgradeUnlockStage(Upgrade upgrade)
        {
            if (upgrade >= Upgrade.ArcRelay || upgrade <= Upgrade.Mortar || GetUpgradeKind(upgrade) == UpgradeKind.Tradeoff)
                return 1;
            if (upgrade <= Upgrade.ArmorBreaker)
                return 4;
            return upgrade <= Upgrade.MortarRim ? 7 : 10;
        }

        private static int UpgradeWeapon(Upgrade upgrade)
        {
            if (upgrade == Upgrade.Power || upgrade == Upgrade.Rate || upgrade == Upgrade.Chill ||
                upgrade == Upgrade.Mortar || upgrade == Upgrade.Twin)
                return -1;
            if (upgrade == Upgrade.HeavyBreech)
                return PrecisionCannon;
            if (upgrade == Upgrade.WideMortar)
                return MortarWeapon;
            if (upgrade >= Upgrade.SniperFocus && upgrade <= Upgrade.SniperStagger)
                return SniperWeapon;
            if (upgrade == Upgrade.Blast ||
                (upgrade >= Upgrade.MortarCycle && upgrade <= Upgrade.MortarRim))
                return MortarWeapon;
            return PrecisionCannon;
        }

        private static int UpgradeRankLimit(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.HeavyBreech:
                case Upgrade.WideMortar: return 1;
                case Upgrade.ArmorBreaker: return 4;
                case Upgrade.Twin: return 4;
                case Upgrade.MuzzleVelocity:
                case Upgrade.MortarChill:
                case Upgrade.SniperFocus:
                case Upgrade.SniperReload:
                case Upgrade.SniperStagger: return 5;
                default: return upgrade > Upgrade.Mortar ? 6 : int.MaxValue;
            }
        }

        private static string UpgradeName(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.ArcRelay: return "连锁雷电";
                case Upgrade.IceBloom: return "寒霜绽放";
                case Upgrade.GravityWell: return "引力旋涡";
                case Upgrade.OrbitRay: return "轨道光束";
                case Upgrade.MechSwarm: return "机械蜂群";
                case Upgrade.Power: return "重型弹";
                case Upgrade.Rate: return "加速供弹";
                case Upgrade.Twin: return "双列射击";
                case Upgrade.Blast: return "落点震爆";
                case Upgrade.Chill: return "低温弹";
                case Upgrade.Mortar: return "增强药包";
                case Upgrade.MuzzleVelocity: return "高速导轨";
                case Upgrade.Shockwave: return "冲击扩散";
                case Upgrade.BlastPressure: return "余震增压";
                case Upgrade.ArmorBreaker: return "破甲弹芯";
                case Upgrade.MortarCycle: return "连发装填";
                case Upgrade.MortarCenter: return "集中爆点";
                case Upgrade.MortarChill: return "寒霜爆圈";
                case Upgrade.MortarRim: return "外圈破片";
                case Upgrade.SniperFocus: return "快速聚焦";
                case Upgrade.SniperHunter: return "巨兽猎手";
                case Upgrade.SniperFinish: return "压线终结";
                case Upgrade.SniperReload: return "滑轨装填";
                case Upgrade.SniperStagger: return "遏制射击";
                case Upgrade.RepairGate: return "修复防线";
                case Upgrade.HeavyBreech: return "重炮装填";
                case Upgrade.WideMortar: return "扩圈爆破";
                default: return string.Empty;
            }
        }

        private string UpgradeDescription(Upgrade upgrade)
        {
            if(upgrade>=Upgrade.ArcRelay && EvolutionHint(upgrade) is string hint)return hint;
            switch (upgrade)
            {
                case Upgrade.ArcRelay: return "电弧跳跃至多 5 个目标";
                case Upgrade.IceBloom: return "范围冰冻，首领仅减速";
                case Upgrade.GravityWell: return "向中心聚怪，坍缩时造成伤害";
                case Upgrade.OrbitRay: return "光束横扫目标所在区域";
                case Upgrade.MechSwarm: return "三架机械蜂轮流追击前排";
                case Upgrade.Power: return "提高所选武器每发的基础伤害";
                case Upgrade.Rate: return "供弹加快 · 坠星 12%，其余 24%";
                case Upgrade.Twin: return "先后双发 · 可横移换线 · 副弹 52% 起";
                case Upgrade.Blast: return "迫击炮爆炸半径 +0.12，伤害 +2";
                case Upgrade.Chill: return "命中减速 52% · 首级 1.35 秒";
                case Upgrade.Mortar: return "所选武器每发基础伤害 +5";
                case Upgrade.MuzzleVelocity: return "直射弹每级增加 16% 基础弹速";
                case Upgrade.Shockwave: return "直射命中余波半径 +0.08";
                case Upgrade.BlastPressure: return "直射余波伤害每级增加 18%";
                case Upgrade.ArmorBreaker: return "直射弹对带甲壳的变种更有效";
                case Upgrade.MortarCycle: return $"缩短{ControlWeaponName(MortarWeapon)}发射间隔，上限 6 级";
                case Upgrade.MortarCenter: return "强化落点中心的伤害，上限 6 级";
                case Upgrade.MortarChill: return $"{ControlWeaponName(MortarWeapon)}爆炸附带减速，上限 5 级";
                case Upgrade.MortarRim: return "提高爆炸外圈伤害，上限 6 级";
                case Upgrade.SniperFocus: return "瞄准范围收束更快，上限 5 级";
                case Upgrade.SniperHunter: return "狙击大型目标增伤，上限 6 级";
                case Upgrade.SniperFinish: return "对血量低于 30% 的敌人增伤";
                case Upgrade.SniperReload: return $"{ControlWeaponName(SniperWeapon)}换弹更快，上限 5 级";
                case Upgrade.SniperStagger: return $"{ControlWeaponName(SniperWeapon)}命中短暂减速，上限 5 级";
                case Upgrade.RepairGate: return "立即回满防线耐久";
                case Upgrade.HeavyBreech: return $"大型直击 +{(HeavyBreechLargeHitScale - 1f) * 100f:0}% · 间隔 +{(HeavyBreechIntervalScale - 1f) * 100f:0}%";
                case Upgrade.WideMortar: return $"爆炸半径 +{(WideMortarRadiusScale - 1f) * 100f:0}% · 伤害 -{(1f - WideMortarDamageScale) * 100f:0}%";
                default: return string.Empty;
            }
        }

        private void DrawButton(Rect area, string text, Color color, System.Action action, bool available = true,
            UiSound? sound = UiSound.Click, System.Action<Rect> drawContent = null)
        {
            if (pathShown && (state == RunState.Won || state == RunState.Lost) && rewardAd == RewardAd.None && drawContent == null)
            {
                RoomButton(area,text,color,action,available,sound);
                return;
            }
            PanelSkin skin = !available ? PanelSkin.Disabled : color == Mint ? actionPanelSkin : color == Amber ? PanelSkin.Warm : PanelSkin.Secondary;
            bool held = available && GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face = area;
            if (held)
            {
                face.y += 2f;
            }
            DrawPanelSkin(face, skin);

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && available;
            if (GUI.Button(area, drawContent == null ? text : string.Empty, buttonStyle))
            {
                if (sound.HasValue)
                    PlayUiSound(sound.Value);
                action();
            }
            GUI.enabled = wasEnabled;
            drawContent?.Invoke(face);
        }

        private static void BeginCenteredContent()
        {
            GUI.BeginGroup(new Rect(0f, modalTop, LayoutWidth, ContentHeight));
        }

        private static void DrawFullShade()
        {
            Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), WithOpacity(Vibe20.Ink, 0.74f));
        }

        private void DrawOverlay(Rect panel, Color accent)
        {
            DrawPanelSkin(panel, overlayPanelSkin);
            Fill(new Rect(panel.x + 55, panel.y + 16, panel.width - 110, 2), accent);
        }

        private void DrawBar(Rect area, float fraction, Color fill)
        {
            Fill(area, Vibe20.Steel);
            float width = (area.width - 4f) * Mathf.Clamp01(fraction);
            if (width > 0f)
                Fill(new Rect(area.x + 2f, area.y + 2f, width, area.height - 4f), fill);
        }

        private static Color ImguiSwatch(Color srgb)
        {
#if UNITY_WEBGL && TTSDK_MIX_ENGINE && !UNITY_EDITOR
            // The Douyin WebGL player encodes IMGUI vertex colors on output.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                return srgb.linear;
#endif
            return srgb;
        }

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = ImguiSwatch(color);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
