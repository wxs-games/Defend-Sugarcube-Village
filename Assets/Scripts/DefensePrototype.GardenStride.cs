using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Tile widths are measured in world units. Step is the distance travelled
        // during one full tripod cycle, projected by the 36 degree ortho camera.
        sealed class BugTake
        {
            public readonly Sprite[] frames;
            public readonly float step,scale,wingHz;
            public BugTake(string name,int count,float stride,float scale,float camera=4.84f,float wingHz=0)
            {
                var page=Resources.Load<Texture2D>("MiniGarden/Stride"+name);
                this.scale=scale;
                this.wingHz=wingHz;
                step=stride*Mathf.Sin(36*Mathf.Deg2Rad)/camera;
                frames=new Sprite[count];
                int tile=page.width/8;
                for(int i=0;i<count;i++)
                {
                    var rect=new Rect(i%8*tile,page.height-(1+i/8)*tile,tile,tile);
                    frames[i]=Sprite.Create(page,rect,Vector2.one*.5f,tile,0,SpriteMeshType.FullRect);
                }
            }
        }
        readonly BugTake[] bugTakes=new BugTake[4+TrailCount+4];

        void PrepareGardenStrides()
        {
            bugTakes[0]??=new BugTake("Ant",32,2.1f,1.23f);
            bugTakes[1]??=new BugTake("Beetle",32,1.72f,1.13f);
            bugTakes[2]??=new BugTake("Lady",32,1.26f,1.16f);
            bugTakes[3]??=new BugTake("Wing",16,0,1.36f,5.65f,MoonwingWingbeat);
        }

        void BindGardenBug(Enemy e)
        {
            bool trail=AutoGarden && (stageIndex>=ChapterSize || e.Type==EnemyType.BuildCarrier);
            bool replace=pathShown;
            e.Body.forceRenderingOff=replace;
            if(e.HordeRenderer) e.HordeRenderer.forceRenderingOff=replace;
            if(e.GardenBug) e.GardenBug.enabled=replace;
            e.GroundShadow.forceRenderingOff=replace && e.Type!=EnemyType.Moonwing;
            if(!replace) return;
            e.BugKind=trail ? TrailKey(e.Variant?.ArtKey ?? e.Type.ToString()) : e.Type switch
            {
                EnemyType.Moonwing=>3,
                EnemyType.Colossus or EnemyType.Boss=>2,
                EnemyType.Heavy or EnemyType.BoneOgre or EnemyType.Grunt or EnemyType.Stonekin=>1,
                _=>0
            };
            if(IsChapterFinale && (e.Type is EnemyType.Colossus or EnemyType.Boss)
#if UNITY_EDITOR
                && !catalogueTrails
#endif
                )
            {
                int extra=(stageIndex/ChapterSize) switch {1=>0,2=>1,3=>2,5=>3,_=>-1};
                if(extra>=0)
                {
                    e.BugKind=4+TrailCount+extra;
                    bugTakes[e.BugKind]??=extra switch
                    {
                        0=>new BugTake("DewQueen",24,1.49f,1.19f,5.6f),
                        1=>new BugTake("FrostHorn",24,1.18f,1.31f,5.6f),
                        2=>new BugTake("CrumbKing",24,1.37f,1.2f,5.6f),
                        _=>new BugTake("CandyCrown",24,1.56f,1.16f,5.6f)
                    };
                }
            }
            var take=bugTakes[e.BugKind]??=LoadTrail(e.BugKind);
            if(!e.GardenBug)
            {
                e.GardenBug=Shape("Garden insect",take.frames[0],Vector2.zero,Vector2.one,Color.white,e.Body.sortingOrder);
                var pivot=new GameObject("Garden aspect correction").transform;
                pivot.SetParent(e.Body.transform,false);
                e.GardenBug.transform.SetParent(pivot,false);
            }
            e.GardenBug.sortingOrder=e.Body.sortingOrder;
            e.GardenBug.flipX=e.Position.x>0;
            e.BugPhase=Mathf.Repeat(e.Position.x*.483f+e.Position.y*.232f+enemies.Count*.38197f,1);
            e.BugWidth=e.Body.transform.localScale.x*take.scale;
            e.BugHeading=0;
            e.BugFrame=-1;
            if(e.Type==EnemyType.Moonwing)
            {
                e.GroundShadow.transform.localScale=new Vector3(.63f,.2f,1);
                e.GroundShadow.color=new Color(.12f,.045f,.015f,.29f);
            }
            else if(e.GroundShadow.color.a<.4f)
                e.GroundShadow.color=new Color(.044f,.02f,.056f,.5f);
        }

        // Called only by movement, never from repaint or hit/death callbacks.
        void StepGardenBug(Enemy e,float delta)
        {
            if(!e.GardenBug || !e.GardenBug.enabled) return;
            Vector2 travel=e.Position-e.BugOrigin;
            if(e.IceTime>0) return;
            float advance=Mathf.Max(0,-travel.y);
            float limit=e.Type==EnemyType.Moonwing?14:e.Type is EnemyType.Colossus or EnemyType.Boss?4:7;
            float lateral=Mathf.Sign(travel.x)*Mathf.Max(0,Mathf.Abs(travel.x)-.035f*delta);
            float turn=Mathf.Atan2(lateral,Mathf.Max(.001f,advance))*Mathf.Rad2Deg;
            e.BugHeading=Mathf.Lerp(e.BugHeading,Mathf.Clamp(turn,-limit,limit),1-Mathf.Exp(-8*delta));
            if(e.Type==EnemyType.Moonwing)
                e.BugPhase=Mathf.Repeat(e.BugPhase+delta*bugTakes[e.BugKind].wingHz*(e.SlowTime>0?.76f:1),1);
            else
            {
                // Freeze the gait during a stall. Crowd corrections must not force a half-step.
                float distance=Mathf.Sqrt(advance*advance+travel.x*travel.x);
                if(distance>.0002f && travel.y<=.0002f)
                {
                    FreeLane(e,e.Position.y,out float fit);
                    float step=bugTakes[e.BugKind].step*e.BugWidth*fit;
                    e.BugPhase=Mathf.Repeat(e.BugPhase+Mathf.Min(distance/step,delta*3.5f),1);
                }
            }
        }

        void PoseGardenBug(Enemy e)
        {
            var insect=e.GardenBug;
            var take=bugTakes[e.BugKind];
            int index=Mathf.RoundToInt(take.frames.Length*e.BugPhase)%take.frames.Length;
            if(index!=e.BugFrame)
            {
                insect.sprite=take.frames[index];
                e.BugFrame=index;
            }
            float fade=e.DeathAge>0 && e.DeathDuration>0?Mathf.Clamp01(1-e.DeathAge/e.DeathDuration):1;
            // Cancel the legacy body aspect BEFORE rotating. Hit displacement
            // is already applied to the parent and must not squash the shell.
            var pivot=insect.transform.parent;
            Vector3 scale=e.Body.transform.localScale;
            pivot.localScale=new Vector3(1/Mathf.Max(.0001f,scale.x),1/Mathf.Max(.0001f,scale.y),1);
            pivot.localPosition=Vector3.up*(e.Type==EnemyType.Colossus?-.18f:0);
            float fit=1;
            if(pathShown) FreeLane(e,e.Position.y,out fit);
            float size=e.BugWidth*fade*fit;
            insect.transform.localScale=new Vector3(size,size,1);
            insect.transform.localPosition=Vector3.zero;
            insect.transform.localRotation=Quaternion.Euler(0,0,e.BugHeading);
            insect.color=e.FlashTime>0?new Color(1,.66f,.52f):e.FrostTintTime>0?new Color(.65f,.9f,1):Color.white;
        }
    }
}
