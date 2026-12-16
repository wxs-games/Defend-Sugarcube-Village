using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private enum PanelSkin { List, Hud, Action, Overlay, Secondary, Disabled, Primary, Warm }
        private const PanelSkin listPanelSkin = PanelSkin.List;
        private const PanelSkin hudPanelSkin = PanelSkin.Hud;
        private const PanelSkin actionPanelSkin = PanelSkin.Action;
        private const PanelSkin overlayPanelSkin = PanelSkin.Overlay;
        private Texture2D[] upgradeIcons;
        private Texture2D salvageIcon;
        private RenderTexture[] upgradePaletteViews;
        private Texture2D[] weaponShowcaseArt;
        private Texture2D[][] homeWeaponMotion;
        private float hudIntegrity;
        private float hudWaveProgress;
        private float waveBannerTime;
        private int hudWave;

        private void ResetHudMotion()
        {
            hudIntegrity = 1f;
            hudWaveProgress = 0f;
            hudWave = 0;
            waveBannerTime = 0f;
        }

        private void UpdateHudMotion(float delta)
        {
            if (state == RunState.Ready)
                return;

            if (state == RunState.Fighting && hudWave != Wave && FormationReady)
            {
                hudWave = Wave;
                hudWaveProgress = 0f;
                waveBannerTime = 1.35f;
            }
            waveBannerTime = Mathf.Max(0f, waveBannerTime - delta);
            float easing = 1f - Mathf.Exp(-12f * delta);
            hudIntegrity = Mathf.Lerp(hudIntegrity, integrity / (WeaponTrialActive ? SniperTrialGate : MaxIntegrity), easing);
            float waveProgress = WeaponTrialActive ? elapsed / SniperTrialDuration : 1f - WaveTimeLeft / WaveDuration;
            hudWaveProgress = Mathf.Lerp(hudWaveProgress, waveProgress, easing);
        }

        private void DrawPrimaryAction(Rect area, string label, System.Action action)
        {
            bool held = GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face = area;
            if (held)
                face.y += 3f;
            if (Event.current.type == EventType.Repaint)
            {
                DrawPanelSkin(face,PanelSkin.Primary);
            }
            if (GUI.Button(area, GUIContent.none, GUIStyle.none))
            {
                PlayUiSound(UiSound.Click);
                action();
            }
            GUI.Label(face, label, primaryButtonStyle);
        }

        private void InitializePanelSkins()
        {
            salvageIcon = CreateSalvageIcon();
            PrepareInterfacePalette();
            upgradeIcons = new[]
            {
                LoadComponent("UpgradePower"), LoadComponent("UpgradeRate"), LoadComponent("UpgradeTwin"),
                LoadComponent("UpgradeBlast"), LoadComponent("UpgradeChill"), LoadComponent("UpgradeRepair")
            };
            if (interfacePalette != null)
                upgradePaletteViews = new RenderTexture[upgradeIcons.Length];
            weaponShowcaseArt = new[]
            {
                Resources.Load<Texture2D>("DefenseArena/CardIdleCannon/Idle_00"),
                starFrames != null ? starFrames[7].texture : Resources.Load<Texture2D>("DefenseArena/MortarAim/Aim_07"),
                Resources.Load<Texture2D>("DefenseArena/CardIdleSniper/Idle_00")
            };
            homeWeaponMotion = new Texture2D[3][];
            string[] motionFolders = { "CardIdleCannon", "CardIdleMortar", "CardIdleSniper" };
            for (int i = 0; i < motionFolders.Length; i++)
            {
                if (i == MortarWeapon && starFrames != null)
                {
                    homeWeaponMotion[i] = new Texture2D[56];
                    for (int j=0;j<56;j++)
                    {
                        int pose = Mathf.RoundToInt(7 + 7 * Mathf.Sin(j * Mathf.PI / 28));
                        homeWeaponMotion[i][j] = starFrames[pose].texture;
                    }
                    continue;
                }
                homeWeaponMotion[i] = Resources.LoadAll<Texture2D>("DefenseArena/" + motionFolders[i]);
                System.Array.Sort(homeWeaponMotion[i], (a, b) => string.CompareOrdinal(a.name, b.name));
            }
        }

        private static Texture2D CreateSalvageIcon()
        {
            const int size = 64;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Salvage hex nut",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f);
                float rim = Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.x) * 0.5f + Mathf.Abs(point.y) * 0.866f);
                if (rim > 0.82f)
                    continue;

                float bore = point.sqrMagnitude;
                bool lit = point.y > point.x * 0.35f;
                pixels[y * size + x] = rim > 0.76f || bore < 0.081f ? Vibe20.Ink :
                    bore < 0.168f ? lit ? Vibe20.Rust : Vibe20.Sand :
                    rim > 0.60f ? lit ? Vibe20.Ivory : Vibe20.Rust : Vibe20.Gold;
            }
            icon.SetPixels32(pixels);
            icon.Apply(false, true);
            return icon;
        }

        private void DrawSalvageAmount(Rect area, string label, int amount, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            const float iconSize = 25f;
            const float gap = 5f;
            string value = amount.ToString();
            float labelWidth = style.CalcSize(new GUIContent(label)).x;
            float valueWidth = style.CalcSize(new GUIContent(value)).x;
            float width = labelWidth + valueWidth + iconSize + gap * 2f;
            float x = area.center.x - width * 0.5f;

            GUI.Label(new Rect(x, area.y, labelWidth, area.height), label, style);
            x += labelWidth + gap;
            GUI.DrawTexture(new Rect(x, area.center.y - iconSize * 0.5f, iconSize, iconSize), salvageIcon);
            GUI.Label(new Rect(x + iconSize + gap, area.y, valueWidth, area.height), value, style);
        }

        private void DrawWeaponReveal()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float t = Mathf.Clamp01(weaponRevealAge / WeaponRevealTime);
            float opacity = Mathf.Min(Mathf.Clamp01(t*15),Mathf.Clamp01((1-t)*8));
            float y = LayoutHeight*.47f;
            Color previous = GUI.color;
            Fill(new Rect(0,0,540,LayoutHeight),WithOpacity(new Color32(17,23,40,255),opacity));
            GUI.color = new Color(1,1,1,opacity);
            if (bay != null) GUI.DrawTexture(new Rect(0,y-540,540,1080),bay.target);
            float slide = Mathf.SmoothStep(0,1,(t-.28f)*4);
            float x = 28 - 185*(1-slide);
            GUI.color = new Color(1,1,1,opacity*slide);
            float row=y+Mathf.Min(225,LayoutHeight*.23f);
            Fill(new Rect(0,row,540,LayoutHeight-row),WithOpacity(new Color32(17,23,40,255),.91f*slide*opacity));
            Fill(new Rect(0,row,116*slide,4),WithOpacity(WeaponAccent[deployingWeapon],opacity));
            GUI.Label(new Rect(x,row+6,300,64),ControlWeaponName(deployingWeapon),titleStyle);
            GUI.Label(new Rect(x,row+65,465,34),deployingWeapon==0?"横移对线，优先截击快怪":deployingWeapon==1?
                "预判兽群落点，轰炸成团目标":"按住蓄力，松手贯穿一线",captionStyle);
            GUI.Label(new Rect(324,row+19,184,40),"0"+(deployingWeapon+1)+"   /   03",statusStyle);
            GUI.color = previous;
        }

        private static Texture2D LoadComponent(string name)
        {
            return Resources.Load<Texture2D>("DefenseUI/Components/" + name);
        }

        private Texture2D supportGlyphs;
        private void DrawUpgradeIcon(Rect rect, Upgrade upgrade)
        {
            if(upgrade>=Upgrade.ArcRelay)
            {
                int k=(int)upgrade-(int)Upgrade.ArcRelay;
                if(!supportGlyphs)supportGlyphs=Resources.Load<Texture2D>("DefenseUI/SupportGlyphs");
                if(supportGlyphs)GUI.DrawTextureWithTexCoords(rect,supportGlyphs,new Rect(.2f*k,0,.2f,1));
                return;
            }
            Upgrade art = upgrade;
            if (upgrade == Upgrade.RepairGate)
                art = Upgrade.Mortar;
            else if (upgrade > Upgrade.Mortar)
            {
                int weapon = UpgradeWeapon(upgrade);
                art = weapon == MortarWeapon ? Upgrade.Blast : weapon == SniperWeapon ? Upgrade.Twin : Upgrade.Power;
            }
            int index = (int)art;
            Texture icon = upgradeIcons[index];
            if (icon != null && upgradePaletteViews != null && Event.current.type == EventType.Repaint)
            {
                RenderTexture themed = upgradePaletteViews[index];
                if (themed == null)
                {
                    themed = new RenderTexture(Mathf.Min(128, icon.width), Mathf.Min(128, icon.height),
                        0, RenderTextureFormat.ARGB32);
                    upgradePaletteViews[index] = themed;
                }
                if (!themed.IsCreated())
                    RecolorInterfaceArt(icon, themed, new Rect(0f, 0f, 1f, 1f));
                icon = themed;
            }
            if (icon != null)
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
        }

        private static Color WithOpacity(Color color, float opacity)
        {
            color.a = opacity;
            return color;
        }

        private static readonly GUIStyle[] fieldSkins = new GUIStyle[8];
        private Texture2D fieldLining;

        private static Texture2D FieldArt(string name) => Resources.Load<Texture2D>("DefenseUI/Field/"+name);

        private static void DrawPanelSkin(Rect rect, PanelSkin skin)
        {
            if(Event.current.type!=EventType.Repaint) return;
            int id=(int)skin;
            var style=fieldSkins[id];
            if(style==null || !style.normal.background)
            {
                style=new GUIStyle { border=new RectOffset(16,16,16,16) };
                style.normal.background=FieldArt("Skin"+id);
                fieldSkins[id]=style;
            }
            style.Draw(rect,GUIContent.none,false,false,false,false);
        }
    }
}
