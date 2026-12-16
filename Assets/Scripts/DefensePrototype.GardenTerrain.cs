using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Top-down normalized coordinates in thousandths of each painted plate.
        // A pair of piecewise linear solid contours; our crowd solver owns motion
        // (including knockback), so these contacts don't depend on Rigidbody2D.
        static readonly Vector3[][] GardenBanks={
            new[]{new Vector3(0,283,287),new Vector3(100,192,187),new Vector3(185,159,83),new Vector3(280,149,83),new Vector3(370,116,91),new Vector3(520,100,96),new Vector3(700,83,77),new Vector3(1000,138,112)},
            new[]{new Vector3(0,302,265),new Vector3(83,270,239),new Vector3(158,189,186),new Vector3(225,164,177),new Vector3(313,135,104),new Vector3(385,113,93),new Vector3(500,90,85),new Vector3(1000,80,80)},
            new[]{new Vector3(0,319,308),new Vector3(64,260,284),new Vector3(146,194,268),new Vector3(205,170,139),new Vector3(305,139,127),new Vector3(412,86,106),new Vector3(490,82,81),new Vector3(1000,80,80)},
            new[]{new Vector3(0,294,293),new Vector3(66,213,205),new Vector3(140,182,184),new Vector3(211,153,113),new Vector3(325,112,80),new Vector3(450,81,80),new Vector3(1000,80,80)},
            new[]{new Vector3(0,237,302),new Vector3(90,228,217),new Vector3(172,178,145),new Vector3(248,131,124),new Vector3(340,86,88),new Vector3(445,103,93),new Vector3(585,88,87),new Vector3(765,84,90),new Vector3(1000,125,134)},
            new[]{new Vector3(0,263,318),new Vector3(80,234,262),new Vector3(156,197,198),new Vector3(228,161,142),new Vector3(322,118,142),new Vector3(409,113,97),new Vector3(550,85,80),new Vector3(1000,80,80)}
        };
        readonly Vector2[] bankSamples = new Vector2[257];
        int bankChapter=-1, recovery;
        Vector2 fieldCentre;
        Material livingPlate;
        Texture2D fieldMask;
        static readonly int WindTime=Shader.PropertyToID("_WindTime");
        float gustTime;

#if UNITY_EDITOR
        bool compareFlatField;
#endif
        bool GardenDepth => stageIndex>=0 && stageIndex<Stages.Length && GardenField
#if UNITY_EDITOR
            && !compareFlatField
#endif
            ;
        public const float GardenTaper=.17f;
        bool bankDepth;
        // Map a painted coordinate toward the vanishing point. LivingPlate
        // inverts the same piecewise mapping before reading wind and colour.
        static float ProjectBank(float x,float depth)
        {
            float a=GardenTaper*Mathf.Clamp01(1-depth/.72f);
            float u=Mathf.Abs(x);
            return Mathf.Sign(x)*(u<=.4f ? u*(1-a) : u-4*a*(.5f-u));
        }

        int Restoration(int chapter)
        {
            int clears=Mathf.Clamp(progress.clearedStages-chapter*ChapterSize,0,ChapterSize);
            int sites=0;
            foreach(var site in JoinOrder) if(GetBaseSite(site).level>0) sites++;
            // A newly reached area always starts damaged. Completed sites matter
            // on revisits; all chapters can be restored without paying or waiting.
            if(clears==0) return 0;
            if(clears==ChapterSize && sites>=Mathf.Min(2+chapter,7)) return 3;
            return clears>=3 && sites>0 ? 2 : 1;
        }

        void SetGardenTerrain(int chapter)
        {
            recovery=Restoration(chapter);
            fieldCentre=transform.InverseTransformPoint(battlefieldArt.transform.position);
            if(bankChapter!=chapter || bankDepth!=GardenDepth)
            {
                bankChapter=chapter;
                bankDepth=GardenDepth;
                Vector3[] contour=GardenBanks[chapter];
                int j=1;
                for(int i=0;i<=256;i++)
                {
                    float depth=i*(1000f/256);
                    while(j<contour.Length-1 && contour[j].x<depth) j++;
                    var p=Vector3.Lerp(contour[j-1],contour[j],Mathf.InverseLerp(contour[j-1].x,contour[j].x,depth));
                    float l=p.y*.001f-.5f, r=.5f-p.z*.001f;
                    if(bankDepth){l=ProjectBank(l,depth*.001f);r=ProjectBank(r,depth*.001f);}
                    bankSamples[i]=new Vector2(l,r)*BattlefieldSize.x+Vector2.one*fieldCentre.x;
                }
                BuildWindMask(chapter,ref fieldMask);
            }
            if(!livingPlate)
            {
                var shader=Resources.Load<Shader>("MiniGarden/LivingPlate");
                if(shader && shader.isSupported) livingPlate=new Material(shader);
            }
            if(livingPlate)
            {
                livingPlate.SetTexture("_FieldMask",fieldMask);
                livingPlate.SetFloat("_Taper",bankDepth?GardenTaper:0f);
                livingPlate.SetFloat("_Ruin",1-recovery/3f);
                livingPlate.SetFloat(WindTime,gustTime);
                battlefieldArt.sharedMaterial=livingPlate;
            }
        }

        Vector2 BankSpan(float y)
        {
            float f=Mathf.Clamp((.5f+(fieldCentre.y-y)/BattlefieldSize.y)*256,0,256);
            int i=Mathf.Min((int)f,255);
            return Vector2.LerpUnclamped(bankSamples[i],bankSamples[i+1],f-i);
        }

        Vector2 FreeLane(Enemy e,float y,out float scale)
        {
            // FreeLane's scale drives both projected step length and the sprite.
            float perspective=bankDepth ? Mathf.Lerp(1.09f,.94f,Mathf.InverseLerp(GateY,PortraitCameraSize,y)) : 1f;
            float size=e.BugWidth*perspective;
            float lift=e.Type==EnemyType.Moonwing?.56f:0;
            float anchor=e.Type==EnemyType.Colossus?-.18f*e.Body.transform.localScale.y:0;
            float centre=y+anchor;
            Vector2 span=BankSpan(centre+.34f*size+lift);
            // Sweep the footprint and the next section of the lane to steer
            // before a protruding leaf, pot rim or bridge bank.
            float low=centre-.31f*size-.18f;
            var ahead=BankSpan(low);
            span.x=Mathf.Max(span.x,ahead.x);
            span.y=Mathf.Min(span.y,ahead.y);
            // Include the widest part of an obstacle between the two samples.
            if(size>1.15f)
            {
                var middle=BankSpan(centre);
                span.x=Mathf.Max(span.x,middle.x);
                span.y=Mathf.Min(span.y,middle.y);
            }
            float radius=size*(e.Type==EnemyType.Moonwing?.47f:.418f);
            scale=Mathf.Min(1,Mathf.Max(.001f,span.y-span.x-.054f)/(2*radius));
            float inset=radius*scale+.024f;
            scale*=perspective;
            return new Vector2(span.x+inset,span.y-inset);
        }

        Vector2 SolidContact(Enemy e,Vector2 p)
        {
            if(!pathShown || !e.GardenBug || !e.GardenBug.enabled) return p;
            Vector2 span=FreeLane(e,p.y,out _);
            p.x=Mathf.Clamp(p.x,span.x,span.y);
            return p;
        }

        // Anchored foliage lobes: centre + radii on the original texture,
        // measured from its top left. The green channel stores surface wear.
#if UNITY_EDITOR
        public static Vector2 EditorFieldSize => BattlefieldSize;
        public static float EditorMiloSize => ThrowSize*2*PortraitCameraSize/LayoutHeight;
        public Vector3 EditorMiloPosition => transform.TransformPoint(HeroFoot);
        public static Texture2D EditorGardenMask(int chapter)
        {
            Texture2D mask=null;
            BuildWindMask(chapter,ref mask);
            return mask;
        }
#endif
        internal static void BuildWindMask(int chapter,ref Texture2D fieldMask)
        {
            const int w=128,h=256;
            if(!fieldMask) fieldMask=new Texture2D(w,h,TextureFormat.RGBA32,false,true)
                {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var map=new Color32[w*h];
            void Brush(int cx,int cy,int rx,int ry,bool wear=false)
            {
                for(int y=Mathf.Max(0,(cy-ry)*h/1000);y<Mathf.Min(h,(cy+ry)*h/1000+1);y++)
                for(int x=Mathf.Max(0,(cx-rx)*w/1000);x<Mathf.Min(w,(cx+rx)*w/1000+1);x++)
                {
                    float u=((x+.5f)*1000/w-cx)/rx,v=((y+.5f)*1000/h-cy)/ry;
                    float a=Mathf.SmoothStep(0,1,Mathf.Clamp01((1-u*u-v*v)*1.48f));
                    int i=(h-1-y)*w+x;
                    if(wear) map[i].g=(byte)Mathf.Max(map[i].g,a*255);
                    else map[i].r=(byte)Mathf.Max(map[i].r,a*255);
                }
            }
            switch(chapter)
            {
                case 0:
                    Brush(137,53,185,88);Brush(40,136,90,56);Brush(54,233,100,130,true);
                    Brush(57,436,86,98);Brush(970,343,98,136);Brush(952,240,68,56);
                    Brush(49,892,133,159);Brush(968,940,101,144);Brush(38,583,60,80);break;
                case 1:
                    Brush(150,66,140,79);Brush(347,16,140,59);Brush(66,153,115,70);
                    Brush(42,252,106,78);Brush(900,215,110,73);Brush(967,365,77,65);
                    Brush(61,432,87,44);Brush(935,39,100,62);Brush(190,57,96,52,true);break;
                case 2:
                    Brush(83,35,115,47);Brush(933,395,101,53);Brush(26,452,53,62);
                    Brush(75,98,120,93,true);Brush(977,57,80,71,true);Brush(17,266,86,82,true);break;
                case 3:Brush(43,137,135,96,true);Brush(953,195,101,98,true);break;
                case 4:
                    Brush(73,52,114,65);Brush(966,172,99,63);Brush(973,257,81,81);
                    Brush(52,262,68,66);Brush(17,461,92,101);Brush(974,508,82,103);
                    Brush(48,721,71,95);Brush(950,853,80,92);Brush(75,68,80,60,true);break;
                case 5:
                    Brush(64,19,134,43);Brush(718,16,94,43);Brush(65,119,122,108,true);
                    Brush(909,50,137,86,true);Brush(31,282,76,80,true);break;
            }
            fieldMask.SetPixels32(map);
            fieldMask.Apply(false);
        }
    }
}
