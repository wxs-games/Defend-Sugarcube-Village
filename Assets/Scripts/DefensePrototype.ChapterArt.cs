using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private static class Vibe20
        {
            // Original sRGB swatches from SpicyGame's CC0 VIBE-20 palette.
            public static readonly Color32 Ink = new Color32(28, 22, 45, 255);
            public static readonly Color32 Plum = new Color32(102, 11, 97, 255);
            public static readonly Color32 Red = new Color32(218, 36, 36, 255);
            public static readonly Color32 Coral = new Color32(255, 115, 115, 255);
            public static readonly Color32 Sand = new Color32(255, 208, 156, 255);
            public static readonly Color32 Ivory = new Color32(255, 238, 229, 255);
            public static readonly Color32 Yellow = new Color32(254, 231, 97, 255);
            public static readonly Color32 Gold = new Color32(255, 183, 0, 255);
            public static readonly Color32 Orange = new Color32(247, 118, 34, 255);
            public static readonly Color32 Rust = new Color32(185, 79, 56, 255);
            public static readonly Color32 Maroon = new Color32(132, 36, 15, 255);
            public static readonly Color32 Steel = new Color32(62, 74, 109, 255);
            public static readonly Color32 Slate = new Color32(90, 112, 136, 255);
            public static readonly Color32 Silver = new Color32(150, 163, 176, 255);
            public static readonly Color32 Mint = new Color32(7, 229, 160, 255);
            public static readonly Color32 Cyan = new Color32(0, 153, 219, 255);
            public static readonly Color32 Navy = new Color32(18, 78, 137, 255);
            public static readonly Color32 Forest = new Color32(0, 122, 73, 255);
            public static readonly Color32 Green = new Color32(67, 189, 53, 255);
            public static readonly Color32 Lime = new Color32(167, 255, 25, 255);
        }

        [Header("Chapter Grounds")]
        [SerializeField] private SpriteRenderer battlefieldArt;
        [SerializeField] private Sprite[] chapterGrounds;

        private static readonly Vector2 BattlefieldSize = new Vector2(
            2f * PortraitCameraSize * LayoutWidth / LayoutHeight, 2f * PortraitCameraSize) +
            Vector2.one * (2f * MaximumImpactCameraOffset + 0.02f);
        private Material interfacePalette;
        private static readonly int InterfaceSourceRect = Shader.PropertyToID("_SourceRect");
        [SerializeField] private SpriteRenderer blastWallFace;
        [SerializeField] private SpriteRenderer gunEmplacement;
        private RegionMotion regionMotion;
        private Material fieldGround, fieldProps;
        private Sprite dayBarrier;
        private Texture2D dayRoad;
        private bool DayRoadActive => dayRoad && fieldGround && stageIndex / ChapterSize == 0;
        private void FitDayBarrier()
        {
            if (!blastWallFace || !blastWallFace.sprite) return;
            var sheet = Resources.Load<Texture2D>("DefenseArena/Daylight/Barrier");
            if (!sheet) return;
            var size = blastWallFace.sprite.bounds.size;
            // Preserve the serialized wall's world bounds and breach animation anchors.
            var crop = new Rect(0, sheet.height * 248f/724f, sheet.width, sheet.height * 214f/724f);
            dayBarrier = Sprite.Create(sheet,crop,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            blastWallFace.sprite = dayBarrier;
            var target = dayBarrier.bounds.size;
            var wall = blastWallFace.transform;
            wall.localScale = Vector3.Scale(wall.localScale,new Vector3(size.x/target.x,size.y/target.y,1));
        }
        private void BindFieldProps()
        {
            if (!fieldGround) return;
            fieldProps = new Material(fieldGround);
            fieldProps.EnableKeyword("FIELD_PROP");
            if (nightView) nightView.sharedMaterial = fieldProps;
            if (blastWallFace) blastWallFace.sharedMaterial = fieldProps;
            if (wallBreachView) wallBreachView.sharedMaterial = fieldProps;
            if (gatePanels != null)
                foreach (var panel in gatePanels)
                    if (panel) panel.sharedMaterial = fieldProps;
        }
        private static readonly Vector4[] FieldSkies =
        {
            new Vector4(.38f,.51f,.65f,1), new Vector4(.29f,.43f,.61f,1),
            new Vector4(.54f,.72f,.77f,1), new Vector4(.76f,.43f,.32f,1),
            new Vector4(.32f,.56f,.63f,1), new Vector4(.52f,.39f,.69f,1)
        };
        private static readonly Color32 FieldInk = new Color32(22,29,46,255);
        private static readonly Color32 FieldSteel = new Color32(48,64,87,255);
        private static readonly Color32 FieldGold = new Color32(239,184,107,255);
        private static readonly Color32 FieldJade = new Color32(112,206,178,255);
        private static readonly Color32 FieldMist = new Color32(170,192,211,255);
        private static readonly Color32 FieldPaper = new Color32(237,231,212,255);
        private static readonly string[] RegionNames = { "村口花园", "雨后窗台", "蓝莓冰盘", "饼干烤盘", "荷塘竹桥", "糖果盒" };
        private readonly Material[] enemyPalettes = new Material[(int)EnemyType.Stonekin + 1];

        private void PrepareBattlePalette()
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/BattlePalette");
            if (shader == null || !shader.isSupported)
                return;

            foreach (EnemyType type in new[] { EnemyType.Critter, EnemyType.EmberRunner, EnemyType.BoneOgre,
                         EnemyType.Boss, EnemyType.Colossus })
            {
                var material = new Material(shader) { name = "VIBE-20 " + type };
                ApplyCreaturePalette(material, type);
                enemyPalettes[(int)type] = material;
            }
        }

        private void PrepareChapterGrounds()
        {
            if (battlefieldArt != null && battlefieldArt.sprite != null)
            {
                FitBattlefieldArt();
                gardenMaterial = battlefieldArt.sharedMaterial;
                regionMotion = new RegionMotion(battlefieldArt);
                var groundShader = Resources.Load<Shader>("DefenseArena/FrontierGround");
                if (groundShader && groundShader.isSupported)
                {
                    fieldGround = new Material(groundShader);
                    battlefieldArt.sharedMaterial = fieldGround;
                    dayRoad = Resources.Load<Texture2D>("DefenseArena/Daylight/Road");
                    if (dayRoad) fieldGround.SetTexture("_DayRoad",dayRoad);
                }
            }
        }

        private void PrepareDefenseDepth()
        {
            Sprite wall = blastWallFace == null ? Resources.Load<Sprite>("DefenseArena/BlastWall") : null;
            if (wall != null)
            {
                blastWallFace = Shape("Blast wall facing", wall, new Vector2(0f, GateY - 0.20f * FormationArtScale),
                    new Vector2(5.58f / wall.bounds.size.x, 0.85f * FormationArtScale / wall.bounds.size.y), Color.white, 2);
                Shape("Blast wall contact shadow", square, new Vector2(0f, GateY - 0.52f * FormationArtScale),
                    new Vector2(5.65f, 0.32f * FormationArtScale), new Color(0.03f, 0.07f, 0.17f, 0.45f), 1);
            }

            FitDayBarrier();
            Sprite platform = gunEmplacement == null ? Resources.Load<Sprite>("DefenseArena/GunEmplacement") : null;
            if (platform != null)
            {
                Vector2 origin = ShotOrigin;
                Shape("Gun emplacement contact shadow", circle, origin + Vector2.down * (0.61f * HeavyCannonArtScale),
                    new Vector2(2.52f, 0.54f) * HeavyCannonArtScale, new Color(0.03f, 0.07f, 0.17f, 0.50f), 1);
                gunEmplacement = Shape("Gun emplacement", platform, origin + Vector2.down * (0.27f * FormationArtScale),
                    new Vector2(2.34f / platform.bounds.size.x, 1.48f / platform.bounds.size.y), Color.white, 5);
            }
        }

        private void SelectChapterGround()
        {
            if (battlefieldArt == null)
                return;

            int chapter = stageIndex / ChapterSize;
            Shader.SetGlobalVector("_FrontierSky", FieldSkies[Mathf.Clamp(chapter,0,FieldSkies.Length-1)]);
            if (!GardenField && (chapterGrounds == null || chapter >= chapterGrounds.Length || chapterGrounds[chapter] == null))
                return;

            if (fieldGround) fieldGround.SetFloat("_Daylight",DayRoadActive ? 1f : 0f);
            SetGardenField();
            Sprite ground = pathShown ? pathGround : chapterGrounds[chapter];
            battlefieldArt.sprite = ground;
            // Edit-mode preview is torn down before Awake. Do not depend on
            // the serialized startup list or editor visibility surviving reload.
            battlefieldArt.enabled = true;
            battlefieldArt.forceRenderingOff = false;
            if(pathShown) SetGardenTerrain(chapter);
            regionMotion?.SetRegion(chapter, ground.bounds, pathShown, recovery);
            FitBattlefieldArt();
        }

        private void FitBattlefieldArt()
        {
            Vector2 bounds = battlefieldArt.sprite.bounds.size;
            battlefieldArt.transform.localScale = new Vector3(
                BattlefieldSize.x / bounds.x, BattlefieldSize.y / bounds.y, battlefieldArt.transform.localScale.z);
        }

        private void PrepareInterfacePalette()
        {
            Shader shader = Resources.Load<Shader>("DefenseUI/InterfacePalette");
            if (shader == null || !shader.isSupported)
                return;

            interfacePalette = new Material(shader) { name = "VIBE-20 interface art" };
            Color[] colors =
            {
                Vibe20.Ink, Vibe20.Steel, Vibe20.Slate, Vibe20.Silver, Vibe20.Navy, Vibe20.Cyan,
                Vibe20.Maroon, Vibe20.Rust, Vibe20.Orange, Vibe20.Gold, Vibe20.Sand, Vibe20.Ivory, Vibe20.Yellow,
                Vibe20.Forest, Vibe20.Mint
            };
            var swatches = new Vector4[colors.Length];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < swatches.Length; i++)
                swatches[i] = linear ? colors[i].linear : colors[i];
            interfacePalette.SetVectorArray("_Swatches", swatches);
        }

        private void RecolorInterfaceArt(Texture source, RenderTexture destination, Rect uv)
        {
            interfacePalette.SetVector(InterfaceSourceRect, new Vector4(uv.width, uv.height, uv.x, uv.y));
            RenderTexture previous = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            try
            {
                GL.sRGBWrite = destination.sRGB;
                Graphics.Blit(source, destination, interfacePalette);
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgbWrite;
            }
        }

        private void ReleaseInterfacePalette()
        {
            Destroy(interfacePalette);
            if (upgradePaletteViews != null)
                foreach (RenderTexture view in upgradePaletteViews)
                    Destroy(view);
        }
    }
}
