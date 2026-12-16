using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        Texture2D bloomSheet,briarSheet;
        readonly AudioClip[] bloomSounds=new AudioClip[7];
        static readonly string[] BloomCues={"Fall","Bees","Briar","Rain","Gust","Cast","Thud"};
        void LoadBloomArt()
        {
            if(bloomSheet) return;
            bloomSheet=Resources.Load<Texture2D>("MiniGarden/BloomArt");
            for(int i=0;i<BloomCues.Length;i++)
            {
                bloomSounds[i]=Resources.Load<AudioClip>("MiniGarden/Bloom"+BloomCues[i]);
                AudioReady(bloomSounds[i]);
            }
        }

        void GardenSound(int cue)
        {
            LoadBloomArt();
            if(uiAudio && !AudioListener.pause && AudioReady(bloomSounds[cue]))
            {
                float gain=cue==5?.21f:cue==6?.32f:.43f;
#if UNITY_EDITOR
                TraceSound(bloomSounds[cue],gain);
#endif
                uiAudio.PlayOneShot(bloomSounds[cue],gain);
            }
        }

        void BloomSlice(Rect dest,float x,float y,float w,float h)
        {
            GUI.DrawTextureWithTexCoords(dest,bloomSheet,new Rect(x/512,1-(y+h)/256,w/512,h/256));
        }

        void Glyph(int id,Vector2 c,float size,float angle=0,float ratio=1,float alpha=1)
        {
            if(size<=0 || alpha<=0) return;
            var m=GUI.matrix;
            var color=GUI.color;
            GUI.color=new Color(color.r,color.g,color.b,color.a*alpha);
            if(angle!=0)
                GUI.matrix=m*Matrix4x4.TRS(c,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-c);
            BloomSlice(new Rect(c.x-size/2,c.y-size*ratio/2,size,size*ratio),128*(id%4)+1,128*(id/4)+1,126,126);
            GUI.matrix=m;
            GUI.color=color;
        }

        Texture2D scoutThrow,scoutLeft,scoutTurn,scoutReady,soleShade;
        readonly float[] pushTrack=new float[180];
        float readyTime;

        void FootShade(float x,float y,float width,float height,float opacity)
        {
            if(!soleShade)
            {
                const int n=64;
                soleShade=new Texture2D(n,n,TextureFormat.RGBA32,false)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name="Soft sole contact"};
                var pixels=new Color32[n*n];
                for(int j=0;j<n;j++)
                for(int k=0;k<n;k++)
                {
                    float u=(k+.5f)*2/n-1,v=(j+.5f)*2/n-1;
                    float a=Mathf.Max(0,1-u*u-v*v);
                    pixels[j*n+k]=new Color32(68,36,29,(byte)(255*a*a));
                }
                soleShade.SetPixels32(pixels);
                soleShade.Apply(false,true);
            }
            Color old=GUI.color;
            GUI.color=new Color(1,1,1,old.a*opacity);
            GUI.DrawTexture(new Rect(x-width*.5f,y-height*.5f,width,height),soleShade);
            GUI.color=old;
        }
        // Left release XY, then left throw, right-to-left and left-to-right sole samples.
        readonly float[] turnTrack=new float[362];
        readonly float[] throwTrack=new float[9];
        const float ThrowSize=184;
        Vector2 HeroFoot => new Vector2(0,GateY-1.95f);
        bool depthThrow;
        void LoadThrow()
        {
            bool depth=GardenDepth;
            if(scoutThrow && depth==depthThrow) return;
            string prefix=depth?"MiniGarden/Depth":"MiniGarden/";
            scoutThrow=Resources.Load<Texture2D>(prefix+"ScoutThrow");
            var data=Resources.Load<TextAsset>(prefix+"ScoutThrowTrack");
            if(!data || data.bytes.Length!=36 || !scoutThrow)
                throw new System.InvalidOperationException("Missing Scout throw animation or palm track");
            System.Buffer.BlockCopy(data.bytes,0,throwTrack,0,36);
            scoutReady=Resources.Load<Texture2D>(prefix+"ScoutReady");
            var push=Resources.Load<TextAsset>(prefix+"ScoutPushTrack");
            if(!scoutReady || !push || push.bytes.Length!=pushTrack.Length*4)
                throw new System.InvalidOperationException("Missing Milo stance animation");
            System.Buffer.BlockCopy(push.bytes,0,pushTrack,0,pushTrack.Length*4);
            scoutLeft=Resources.Load<Texture2D>(prefix+"ScoutLeft");
            scoutTurn=Resources.Load<Texture2D>(prefix+"ScoutTurn");
            var steps=Resources.Load<TextAsset>(prefix+"ScoutTurnTrack");
            if(!scoutLeft || !scoutTurn || !steps || steps.bytes.Length!=turnTrack.Length*4)
                throw new System.InvalidOperationException("Missing facing or step animation");
            System.Buffer.BlockCopy(steps.bytes,0,turnTrack,0,turnTrack.Length*4);
            depthThrow=depth;
        }

        // Frame 13 of the transparent Cycles take is the first empty palm.
        Vector2 ReleasePoint()
        {
            LoadThrow();
            float x=throwLeft?turnTrack[0]:throwTrack[2],y=throwLeft?turnTrack[1]:throwTrack[3];
            return HeroFoot+new Vector2(x-throwTrack[0],throwTrack[1]-y)
                *(ThrowSize*2*PortraitCameraSize/LayoutHeight);
        }

        Vector2 FieldPixel(Vector2 p)
        {
            Vector3 v=arenaCamera.WorldToViewportPoint(transform.TransformPoint(p));
            return new Vector2(v.x*LayoutWidth,(1-v.y)*LayoutHeight);
        }

        void DrawThrowPose()
        {
            LoadThrow();
            Vector2 foot=FieldPixel(HeroFoot);
            float u=throwPeriod>0 ? throwClock/throwPeriod : 0;
            int frame=u<.42f ? Mathf.FloorToInt(throwTrack[4]*u/.42f)
                : Mathf.FloorToInt(throwTrack[4]+(30-throwTrack[4])*(u-.42f)/.58f);
            frame=Mathf.Clamp(frame,0,29);
            DrawThrowFrame(foot,ThrowSize,frame,throwLeft,turningThrow);
        }

        void DrawThrowFrame(Vector2 foot,float size,int frame,bool left,bool turning=false)
        {
            // The first 15 samples include the pivot and the release. The last
            // two are baked in the same stance as the destination throw.
            bool step=turning && frame<15;
            int tile=step && !left ? frame+15 : frame;
            var page=step ? scoutTurn : left ? scoutLeft : scoutThrow;
            bool rest=throwClock==0 && readyTime>0;
            int contact=(step || left?2:0)+6*(step?30+tile:frame);
            var soles=step || left?turnTrack:pushTrack;
            float load=rest?.5f+.5f*Mathf.Cos(readyTime*Mathf.PI):0;
            // Diffuse shade extends away from the sun. The contact cores follow
            // the two projected tread positions through toe rolls and turns.
            FootShade(foot.x+size*.042f,foot.y-size*.009f,size*.56f,size*.194f,.26f);
            FootShade(foot.x+size*.11f,foot.y+size*.012f,size*.46f,size*.141f,.14f);
            for(int j=0;j<2;j++)
            {
                int i=contact+3*j;
                float weight=soles[i+2];
                float cx=foot.x+size*(soles[i]-.5f),cy=foot.y+size*(soles[i+1]-throwTrack[1]);
                FootShade(cx,cy+size*.005f,size*.227f,size*.084f,.37f*weight);
                FootShade(cx,cy+size*.01f,size*(.095f+.070f*weight),size*.046f,(.62f+.045f*load)*weight*weight);
            }
            if(rest)
            {
                int sample=(left?24:0)+Mathf.FloorToInt(readyTime*12)%24;
                GUI.DrawTextureWithTexCoords(new Rect(foot.x-size*.5f,foot.y-size*throwTrack[1],size,size),
                    scoutReady,new Rect(sample%8/8f,(5-sample/8)/6f,1f/8,1f/6));
                return;
            }
            GUI.DrawTextureWithTexCoords(new Rect(foot.x-size*.5f,foot.y-size*throwTrack[1],size,size),
                page,new Rect((tile%6)/6f,(4-tile/6)/5f,1f/6,1f/5));
        }

        void DrawGardenMagic()
        {
            LoadBloomArt();
            foreach(var b in blossoms)
            {
                if(b.age<0) continue;
                float t=Mathf.Clamp01(b.age/b.flight);
                Vector2 end=FieldPixel(b.point),start=FieldPixel(b.start);
                float arc=Mathf.Sin(t*Mathf.PI);
                Vector2 p=Vector2.Lerp(start,end,t);
                float fade=Mathf.Clamp01((b.life-b.age)/.18f);
                float size=b.radius*LayoutHeight/PortraitCameraSize;
                float after=Mathf.Max(0,b.age-b.flight);
                if(b.kind==Bloom.Wind)
                {
                    // Lift loose leaves through an open column of wind.
                    for(int n=0;n<7;n++)
                    {
                        float h=Mathf.Repeat(b.age*1.34f+n*.373f,1);
                        float angle=b.age*8+n*2.4f;
                        float k=Mathf.Sin(h*Mathf.PI)*t;
                        Vector2 spot=end+new Vector2(Mathf.Cos(angle)*size*(.12f+.21f*h),22-104*h+Mathf.Sin(angle)*9);
                        if(n%2==0) Emblem(19,spot,(60+60*h)*k,Mathf.Sin(angle)*22,.92f*fade,.57f);
                        else Emblem(1,spot,23*k,angle*74,fade);
                    }
                }
                else if(b.kind==Bloom.Vine)
                {
                    float u=Mathf.Clamp01(b.age/b.life);
                    bool second=b.point.y>b.start.y;
                    int style=(b.index+(second?2:0))%3;
                    float twist=b.index*2.37f+(second?1.24f:0);
                    float width=(second?74:83)+9*Mathf.Sin(twist);
                    if(b.index==0 && !second) width=92;
                    float alpha=Mathf.Min(1,Mathf.Min(b.age*24,(b.life-b.age)*16));
                    var root=end+new Vector2(6*Mathf.Sin(twist),16+11*Mathf.Cos(twist));
                    root.x=Mathf.Clamp(root.x,width*.42f,LayoutWidth-width*.42f);
                    FootShade(root.x,root.y,width*.72f,14,.40f*alpha);
                    BriarFrame(style*36+Mathf.Min(35,(int)(u*36)),root-Vector2.up*(width*55/160),width,alpha);
                }
                else if(!b.landed)
                {
                    bool seed=b.kind==Bloom.Seed;
                    float width=seed?18:b.kind==Bloom.Acorn?(b.radius>2?92:54):b.kind==Bloom.Dew?31:39;
                    if(seed) p.y-=arc*61;
                    if(b.kind==Bloom.Bee)
                    {
                        p.x+=arc*56*Mathf.Sin(9*t+b.index);
                        p.y+=arc*26*Mathf.Cos(10*t+b.index);
                    }
                    Vector2 tail=(start-end).normalized;
                    if(seed) AcornWake(start,end,t);
                    else MapLine(p,p+tail*38*arc,5,new Color(1,.94f,.65f,.62f));
                    Glyph(seed?0:(int)b.kind,p,width,seed?t*480:b.kind==Bloom.Acorn?145+t*70:12*Mathf.Sin(15*t));
                }
                else
                {
                    DrawGardenContact(b,end,after);
                }
            }
            foreach(var enemy in enemies)
            {
                if(enemy.BriarTime<=0 || enemy.Health<=0 || !enemy.GardenBug || !enemy.GardenBug.enabled) continue;
                var bounds=enemy.GardenBug.bounds;
                var foot=FieldPixel(transform.InverseTransformPoint(bounds.center-Vector3.up*(bounds.extents.y*.54f)));
                float width=Mathf.Clamp(bounds.size.x*LayoutHeight/(PortraitCameraSize*2)*1.18f,38,109);
                float grip=Mathf.Clamp01(Mathf.Min(enemy.BriarAge/.16f,enemy.BriarTime/.21f));
                BriarFrame(108+Mathf.RoundToInt(grip*11),foot,width,Mathf.Min(1,grip*3));
            }
        }

        void BriarFrame(int id,Vector2 centre,float width,float opacity)
        {
            if(!briarSheet) briarSheet=Resources.Load<Texture2D>("MiniGarden/WildBriar");
            if(!briarSheet || opacity<=0) return;
            float height=width*184/160;
            var old=GUI.color;
            GUI.color=new Color(1,1,1,old.a*opacity);
            GUI.DrawTextureWithTexCoords(new Rect(centre.x-width*.5f,centre.y-height*.5f,width,height),
                briarSheet,new Rect((id%12)/12f,(9-id/12)/10f,1f/12,.1f));
            GUI.color=old;
        }

        void DrawGardenContact(Blossom b,Vector2 hit,float age)
        {
            float f=Mathf.Clamp01(age/(b.life-b.flight));
            if(f>=1) return;
            bool dew=b.kind==Bloom.Dew, heavy=b.kind==Bloom.Acorn, bee=b.kind==Bloom.Bee;
            float width=heavy?(b.radius>2?120:77):dew?43:bee?29:35;
            float travel=f*(2-f),fade=1-f*f;
            float tilt=(b.index%3-1)*11f;
            if(dew)
                Emblem(18,hit-Vector2.up*(width*.34f*travel),width*Grow(f*6),tilt,fade,1.15f);
            else
            {
                if(heavy)
                {
                    for(int s=-1;s<=1;s+=2)
                        Emblem(17,hit+new Vector2(s*travel*width*.48f,-8),width*(.4f+.46f*travel),s*12,fade,.64f);
                }
                Glyph(6,hit,width*(1-Grow(f*2.35f)),tilt+40*f,1,fade);
            }
            // Small material fragments follow unequal ballistic paths, never a circular perimeter.
            int count=heavy?11:dew?5:bee?3:4;
            for(int n=0;n<count;n++)
            {
                float seed=n*7.31f+hit.x*.043f+hit.y*.091f;
                float vx=Mathf.Sin(seed)*.84f;
                float speed=.52f+.31f*Mathf.Cos(seed*2.28f);
                float y=1.22f*f*f-2.05f*speed*f;
                Vector2 chip=hit+new Vector2(vx*(.09f+travel),y)*width;
                float z=width*(.095f+.092f*speed)*fade;
                if(dew) Glyph(3,chip,z*1.23f,vx*58+f*90,.98f,fade);
                else if(bee) Emblem(3,chip,z*2,seed*51+f*180,fade,.55f);
                else Emblem(16,chip,z*(heavy?1.15f:1.46f),seed*37+vx*245*f,fade);
            }
        }

        void DrawGardenSkillStrip(Rect area)
        {
            if(Event.current.type!=EventType.Repaint) return;
            LoadBloomArt();
            int slot=0;
            for(int k=0;k<5;k++)
            {
                int rank=gardenRanks[k];
                if(rank==0) continue;
                // Keep the middle lane and the resident row clear.
                float x=36+slot%2*468,y=area.y-150-62*(slot/2);
                slot++;
                GardenFrame(new Rect(x-27,y-27,54,56),16);
                Glyph(k,new Vector2(x,y-3),42);
                float ready=1-Mathf.Clamp01(bloomWait[k]/(bloomPeriod[k]-.18f*(rank-1)));
                GardenBox(new Rect(x-18,y+16,36*ready,4),Honey,2);
                for(int j=0;j<rank;j++) GardenBox(new Rect(x-3*rank+6*j,y-24,5,4),Honey,2);
            }
        }

        void DrawFocusDraft()
        {
            GUI.Label(new Rect(46,217,448,47),"选择本局专精",roomLight);
            int preferred=FocusPlan();
            for(int i=0;i<3;i++)
            {
                float y=275+136*i;
                Rect r=new Rect(37,y,466,125);
                RoomPanel(r);
                Glyph(i,new Vector2(94,y+65),85);
                RoomLabel(new Rect(151,y+5,185,36),FocusNames[i],labelStyle);
                RoomLabel(new Rect(326,y+6,153,34),FocusRoles[i],statusStyle);
                RoomLabel(new Rect(151,y+42,335,30),FocusEffects[i],captionStyle);
                RoomLabel(new Rect(151,y+74,335,27),FocusHigh[i],compactHudHintStyle);
                for(int j=0;j<5;j++)
                    GardenBox(new Rect(153+j*36,y+105,30,6),j<gardenRanks[i]?Pine:j==gardenRanks[i]?new Color32(231,132,33,255):new Color32(202,163,110,255),3);
                if(i==preferred) DrawDraftTag(y+93);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    PickGardenSkill(i);
                    return;
                }
            }
            GUI.Label(new Rect(35,680,470,45),"对应技能升一级 · 三选一，仅本局有效",roomLight);
        }

        void DrawDraftTag(float y)
        {
            GardenBox(new Rect(385,y,94,25),Pine,7);
            int oldSize=roomLight.fontSize;
            roomLight.fontSize=15;
            GUI.Label(new Rect(385,y-1,94,25),"本波优选",roomLight);
            roomLight.fontSize=oldSize;
        }

        void DrawGardenDraft()
        {
            LoadBloomArt();
            PrepareRooms();
            GardenFrame(new Rect(23,207,494,536),22);
            if(FocusDraft) { DrawFocusDraft();return; }
            string heading=gardenFocus==Bloom.Seed?"选择本局技能":FocusNames[(int)gardenFocus]+"  ·  "+ShortBloom[(int)gardenFocus]+" Lv."+gardenRanks[(int)gardenFocus];
            GUI.Label(new Rect(46,220,448,45),heading,roomLight);
            int recommended=GardenPlan();
            for(int i=0;i<3;i++)
            {
                int k=gardenOffer[i],rank=gardenRanks[k];
                float y=281+136*i;
                Rect r=new Rect(37,y,466,124);
                RoomPanel(r);
                Glyph(k,new Vector2(96,y+62),88);
                RoomLabel(new Rect(151,y+4,193,35),BloomNames[k],labelStyle);
                RoomLabel(new Rect(352,y+4,128,35),rank==0?"新技能":$"Lv.{rank} → {rank+1}",statusStyle);
                RoomLabel(new Rect(151,y+39,339,29),BloomDescriptions[k,rank],captionStyle);
                for(int j=0;j<5;j++)
                    GardenBox(new Rect(153+j*40,y+104,34,6),j<rank?Pine:j==rank?new Color32(231,132,33,255):new Color32(202,163,110,255),3);
                RoomLabel(new Rect(151,y+69,339,29),CardGuide(k),compactHudHintStyle);
                if(i==recommended) DrawDraftTag(y+90);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) { PickGardenSkill(i);return; }
            }
            GUI.Label(new Rect(45,684,450,43),GardenAdvice(),roomLight);
        }
    }
}
