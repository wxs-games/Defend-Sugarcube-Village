using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Generated from the high-poly model with Tools/nightwatch_hero.py --game.
        private const int NightAngles = 41, NightBands = 14, NightColumns = 12;
        private const int NightPageSize = NightColumns * NightColumns;
        private readonly Sprite[] nightPoses = new Sprite[NightAngles * NightBands];
        private readonly Texture2D[] nightSheets = new Texture2D[4];
        private SpriteRenderer nightView, nightLink;

        private void PrepareNightRig()
        {
            // Touch regions do not change as the feathers open.
            sniperDeck = Shape("Nightwatch feet input",square,SniperOrigin,new Vector2(120,72)*NightScale,Color.clear,6);
            sniperCarriage = Shape("Nightwatch body input",square,SniperOrigin,new Vector2(168,107)*NightScale,Color.clear,8);
            nightMask = Shape("Nightwatch head input",square,SniperOrigin,new Vector2(128,100)*NightScale,Color.clear,9);
            nightView = Shape("Nightwatch HD",square,SniperOrigin,Vector2.one * NightScale,Color.white,8);
            nightLink = Shape("Nightwatch light",square,SniperOrigin,Vector2.one,Color.clear,7);
            nightLink.enabled = nightView.enabled = false;
        }

        private Sprite NightFrame(int index)
        {
            if (nightPoses[index]) return nightPoses[index];
            int page = index / NightPageSize, cell = index % NightPageSize;
            if (!nightSheets[page])
                nightSheets[page] = Resources.Load<Texture2D>("DefenseArena/NightwatchHD/Pose" + page);
            var sheet = nightSheets[page];
            float w = sheet.width / (float)NightColumns, h = sheet.height / (float)NightColumns;
            var rect = new Rect(cell % NightColumns * w, (NightColumns - 1 - cell / NightColumns) * h, w, h);
            return nightPoses[index] = Sprite.Create(sheet, rect, Vector2.one * .5f,
                h / 276f, 0, SpriteMeshType.FullRect);
        }

        private void DrawNightRig()
        {
            if (!nightView || !nightView.enabled) return;
            int col = Mathf.Clamp(Mathf.RoundToInt(nightTurn / 4f) + 20, 0, NightAngles-1);
            float spread = Mathf.Lerp(nightBrace,nightFan,.43f);
            int band = Mathf.Clamp(Mathf.RoundToInt(spread * (11f + 2f * nightKick)),0,NightBands-1);
            nightView.sprite = NightFrame(band * NightAngles + col);
            bool pulse = sniperTracerAge > 0f;
            nightLink.enabled = sniperAimLine.enabled || pulse;
            if (nightLink.enabled)
            {
                Vector2 end = pulse ? sniperTracerStart : SniperMuzzle(sniperFacing);
                Vector2 start = (Vector2)sniperDeck.transform.localPosition;
                start = Vector2.Lerp(start, end, .32f);
                DrawSniperLine(nightLink,start,end,pulse ? .045f : .017f,
                    pulse ? WithOpacity(Color.white,Mathf.Clamp01(sniperTracerAge / SniperTracerDuration)) :
                    nightReadyPlayed ? new Color(1f,.66f,.12f,.95f) : new Color(.19f,.87f,1f,.8f));
            }
        }

        private void ReleaseNightRig()
        {
            foreach (var frame in nightPoses) if (frame) Destroy(frame);
        }
    }
}
