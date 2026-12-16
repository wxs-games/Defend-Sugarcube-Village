using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Sprite[] cannonAimFrames;
        private Material crawlerTurn;
        private const float CrawlerTravelFraction = .52f;
        private static readonly int CrawlerPose = Shader.PropertyToID("_Pose");
        private static readonly int CrawlerTile = Shader.PropertyToID("_Tile");

        private void SyncCrawlerTurn()
        {
            if (!crawlerTurn) return;
            float progress = 1;
            if (IsDeploying(PrecisionCannon))
                progress = weaponDeploymentAge / WeaponDeploymentTime;
            else if (selectedWeapon != PrecisionCannon)
            {
                int slot = System.Array.IndexOf(supportWeapons, PrecisionCannon);
                if (slot >= 0 && supportArrival[slot] >= 0)
                    progress = supportArrival[slot] / SupportArrivalTime;
            }
            float turn = Mathf.SmoothStep(0,1,Mathf.InverseLerp(CrawlerTravelFraction, .98f, progress));
            // Tools/crawler_pivot.py: 20 quarter-turn frames, then two six-frame belt loops.
            int frame = Mathf.RoundToInt(turn * 19);
            if (frame == 0 || frame == 19)
            {
                bool side = frame == 19;
                float distance = side ? cannonMount.localPosition.x : weaponDeploymentOffset;
                if (!side && !IsDeploying(PrecisionCannon))
                    distance = cannonMount.localPosition.y - SupportY;
                float pitch = (256 + 36 * Mathf.PI) / 44 / 256 * 2.46f * HeavyCannonArtScale;
                int phase = Mathf.FloorToInt(Mathf.Repeat(distance / pitch, 1f) * 6) % 6;
                frame = (side ? 26 : 20) + phase;
            }
            crawlerTurn.SetVector(CrawlerPose,new Vector4(frame%8,frame/8,0,0));
            crawlerTurn.SetVector(CrawlerTile,new Vector4(cannonAimIndex%5*192,cannonAimIndex/5*148,0,0));
        }

        private int cannonAimIndex = 7;
        private bool cannonUsesCardFrames;
        private static readonly float[] CardCannonAngles =
        {
            0f, 0f, -3.3f, -12.7f, -21.8f, -28.1f, -33.7f, -36.5f,
            -36f, -36f, -36f, -34.4f, -27f, -11.1f, 3.7f, 15.1f,
            26f, 29.8f, 30.2f, 30.2f, 30.2f, 26.8f, 19.8f, 7.4f
        };
        // Muzzle tips measured in the 256 x 256 card frames (image origin at top left).
        private static readonly Vector2[] CardCannonTips =
        {
            new Vector2(128, 12), new Vector2(128, 12), new Vector2(121, 12), new Vector2(100.5f, 13),
            new Vector2(80, 15), new Vector2(65, 17), new Vector2(52, 21), new Vector2(45, 23),
            new Vector2(46, 22), new Vector2(46, 22), new Vector2(46, 22), new Vector2(50, 21),
            new Vector2(68, 17), new Vector2(104, 13), new Vector2(136, 12), new Vector2(161, 13),
            new Vector2(186, 16), new Vector2(195, 18), new Vector2(196, 18), new Vector2(196, 18),
            new Vector2(196, 18), new Vector2(188, 16), new Vector2(171.5f, 14), new Vector2(144, 12)
        };
        private static readonly Vector2[] CannonFootUv =
        {
            new Vector2(.514f, .077f), new Vector2(.515f, .080f),
            new Vector2(.514f, .083f), new Vector2(.513f, .086f),
            new Vector2(.511f, .089f), new Vector2(.510f, .091f),
            new Vector2(.508f, .094f), new Vector2(.499f, .095f),
            new Vector2(.489f, .092f), new Vector2(.487f, .089f),
            new Vector2(.486f, .089f), new Vector2(.485f, .086f),
            new Vector2(.484f, .083f), new Vector2(.483f, .080f),
            new Vector2(.483f, .079f)
        };

        private Vector3 CannonDockAlignment()
        {
            if (cannonUsesCardFrames)
            {
                return Vector3.up * ((0.5f - 0.095f) * (2.232f - 1.86f) * HeavyCannonArtScale);
            }
            if (cannonAimFrames == null || cannonAimFrames.Length != CannonFootUv.Length)
                return Vector3.zero;
            Vector2 drift = CannonFootUv[cannonAimIndex] - CannonFootUv[7];
            Vector3 size = Vector3.Scale(heavyTravelArt.sprite.bounds.size, heavyTravelArt.transform.localScale);
            // Keep the bottom of the enlarged hull at its existing dock height.
            float sizeCompensation = (0.5f - CannonFootUv[7].y) * (2.232f - 1.86f) * HeavyCannonArtScale;
            return new Vector3(-drift.x * size.x, -drift.y * size.y + sizeCompensation, 0f);
        }
        private static readonly Vector2[] CannonMuzzleUv =
        {
            new Vector2(.322f, .921f), new Vector2(.348f, .923f),
            new Vector2(.373f, .924f), new Vector2(.397f, .927f),
            new Vector2(.422f, .929f), new Vector2(.447f, .930f),
            new Vector2(.472f, .930f), new Vector2(.499f, .930f),
            new Vector2(.540f, .930f), new Vector2(.564f, .929f),
            new Vector2(.585f, .929f), new Vector2(.608f, .927f),
            new Vector2(.631f, .926f), new Vector2(.654f, .923f),
            new Vector2(.678f, .921f)
        };

        private void PrepareCannonAimFrames()
        {
            var cardTextures = Resources.LoadAll<Texture2D>("DefenseArena/CardIdleCannon");
            System.Array.Sort(cardTextures, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (heavyTravelArt != null && cardTextures.Length == CardCannonAngles.Length)
            {
                cannonAimFrames = new Sprite[cardTextures.Length];
                for (int i = 0; i < cardTextures.Length; i++)
                    cannonAimFrames[i] = Sprite.Create(cardTextures[i], new Rect(0, 0, cardTextures[i].width, cardTextures[i].height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                cannonUsesCardFrames = true;
                cannonAimIndex = 0;
                heavyTravelArt.sprite = cannonAimFrames[0];
                var shader = Resources.Load<Shader>("DefenseArena/CrawlerTurn");
                var layers = Resources.Load<Texture2D>("DefenseArena/CrawlerTop");
                var pivot = Resources.Load<Texture2D>("DefenseArena/CrawlerPivot");
                if (shader && shader.isSupported && layers && pivot)
                {
                    crawlerTurn = new Material(shader);
                    crawlerTurn.SetTexture("_Layers",layers);
                    crawlerTurn.SetTexture("_Pivot",pivot);
                    heavyTravelArt.sharedMaterial = crawlerTurn;
                    if (platformShadow != null)
                    {
                        // The baked tracks sit higher than the previous floating carriage.
                        shadowRest.y = cannonRest.y - .27f * HeavyCannonArtScale;
                        platformShadow.localPosition = shadowRest;
                        platformShadow.localScale = Vector3.Scale(platformShadow.localScale,
                            new Vector3(.78f,.72f,1));
                    }
                }
                else heavyTravelArt.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                heavyTravelArt.SetPropertyBlock(null);
                Vector3 cardSize = heavyTravelArt.sprite.bounds.size;
                heavyTravelArt.transform.localScale = new Vector3(2.46f / cardSize.x, 2.232f / cardSize.y, 1f) * HeavyCannonArtScale;
                return;
            }
            cannonAimFrames = Resources.LoadAll<Sprite>("DefenseArena/CannonAim");
            System.Array.Sort(cannonAimFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (cannonAimFrames.Length != CannonMuzzleUv.Length || heavyTravelArt == null)
                return;
            cannonAimIndex = 7;
            heavyTravelArt.sprite = cannonAimFrames[cannonAimIndex];
            heavyTravelArt.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            heavyTravelArt.SetPropertyBlock(null);
            Vector3 size = heavyTravelArt.sprite.bounds.size;
            heavyTravelArt.transform.localScale = new Vector3(2.46f / size.x, 2.232f / size.y, 1f) * HeavyCannonArtScale;
        }

        private bool UpdateCannonAimFrame(float yaw)
        {
            if (cannonUsesCardFrames)
            {
                cannonBarrelYaw = Mathf.Clamp(yaw, -36f, 30f);
                float best = float.MaxValue;
                for (int i = 0; i < CardCannonAngles.Length; i++)
                {
                    float delta = Mathf.Abs(CardCannonAngles[i] - cannonBarrelYaw);
                    if (delta < best) { best = delta; cannonAimIndex = i; }
                }
                heavyTravelArt.sprite = cannonAimFrames[cannonAimIndex];
                return true;
            }
            if (cannonAimFrames == null || cannonAimFrames.Length != CannonMuzzleUv.Length)
                return false;
            cannonBarrelYaw = Mathf.Clamp(yaw, -35f, 35f);
            cannonAimIndex = Mathf.RoundToInt(Mathf.InverseLerp(-35f, 35f, cannonBarrelYaw) * 14f);
            heavyTravelArt.sprite = cannonAimFrames[cannonAimIndex];
            return true;
        }
    }
}
