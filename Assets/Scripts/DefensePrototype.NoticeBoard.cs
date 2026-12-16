using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        static readonly int[] Weights={6,3,5,2,4,7};
        static readonly int[] AttackLanes={1,0,2,2,0,1,2,1,0,2};
        static readonly Vector2[] Leaks={new(132,601),new(397,765),new(270,676),new(394,582),new(138,766)};
        static readonly Vector2 PatchDock=new(270,874);
        static readonly Rect FieldRect=new(42,513,456,407);
        static Vector2 Plate(int i)=>new(123+147*(i%3),581+129*(i/3));
        static float Lane(int lane)=>151+119*lane;
        static Rect Centred(Vector2 p,float size)=>new(p.x-size*.5f,p.y-size*.5f,size,size);
        Texture2D noticeBoard,noticePath,noticeMilo,noticeStand;
        AudioClip[] noticeCues=new AudioClip[3];
        static readonly string[] CueNames={"NoticeSling","NoticePatch","NoticePack"};
        int hitAnt=-1;
        float shotAt=-100,overweightUntil;
        Vector2 shotPoint,patchPoint;
        bool draggingPatch;
        void Piece(int i,Vector2 p,float size)
        {
            GUI.DrawTextureWithTexCoords(Centred(p,size),noticeBoard,new Rect(.25f*i,0,.25f,.2f));
        }
        void NoticeSound(int i)
        {
            if(!noticeCues[i])noticeCues[i]=Resources.Load<AudioClip>("MiniGarden/"+CueNames[i]);
            if(uiAudio && AudioReady(noticeCues[i]) && !AudioListener.pause)uiAudio.PlayOneShot(noticeCues[i],.36f);
        }
        static float AntStart(int i)=>.96f*i;
        static Vector2 AntLocation(int i,float u)=>new(Lane(AttackLanes[i])+9*Mathf.Sin(u*6+i),Mathf.Lerp(547,808,u));

        // All controls and the editor's recorded gestures use the same logical coordinates.
        void NoticeInput(VillageNotice n,Vector2 pointer,EventType gesture)
        {
            long now=NoticeNow;
            if(!InNotice(n)||n.started==0||n.Finished(now)||n.rules!=1)return;
            float t=n.Elapsed(now);
            bool down=gesture==EventType.MouseDown;
            int id=-1;
            if(n.kind==0)
            {
                if(!down || t-shotAt<.55f)return;
                int lane=Mathf.Clamp(Mathf.RoundToInt((pointer.x-151)/119),0,2);
                for(int i=0;i<10;i++)
                {
                    float age=t-AntStart(i);
                    if(AttackLanes[i]!=lane || age<0 || age>=n.Window || (n.hits&(1<<i))!=0)continue;
                    id=i;
                    hitAnt=i;
                    shotAt=t;
                    shotPoint=AntLocation(i,(age+.42f)/n.Window);
                    break;
                }
                if(id<0)return;
            }
            else if(n.kind==1)
            {
                if(down)draggingPatch=Centred(PatchDock,103).Contains(pointer);
                if(!draggingPatch)return;
                patchPoint=pointer;
                if(gesture!=EventType.MouseUp)return;
                draggingPatch=false;
                for(int i=0;i<Leaks.Length;i++)
                    if((n.hits&(1<<i))==0 && Vector2.Distance(pointer,Leaks[i])<64){id=i;break;}
                if(id<0)return;
                noticeBurst=Leaks[id];
            }
            else
            {
                if(!down||t>=n.Duration-5)return;
                for(int i=0;i<Weights.Length;i++)
                    if(Centred(Plate(i),120).Contains(pointer)){id=i;break;}
                if(id<0)return;
                if((n.hits&(1<<id))==0 && n.Load+Weights[id]>10)
                {
                    overweightUntil=t+.95f;
                    PlayUiSound(UiSound.Back);
                    return;
                }
                overweightUntil=0;
                noticeBurst=Plate(id);
            }
            n.hits^=1<<id;
            if(n.kind!=0)noticeHitTime=GardenClock;
            NoticeSound(n.kind);
            SaveProgress();
        }
        void DrawNoticeRound(VillageNotice n,long now,float footer)
        {
            float t=n.Elapsed(now);
            var ev=Event.current;
            if(ev.type==EventType.Ignore)draggingPatch=false;
            if(GUI.enabled && ev.button==0 &&
               ((ev.type==EventType.MouseDown && FieldRect.Contains(ev.mousePosition)) ||
                (draggingPatch && ev.type is EventType.MouseDrag or EventType.MouseUp)))
            {
                NoticeInput(n,ev.mousePosition,ev.type);
                ev.Use();
            }
            if(ev.type!=EventType.Repaint)return;
            if(!noticeBoard)noticeBoard=Resources.Load<Texture2D>("MiniGarden/NoticeBoard");
            if(!noticePath)noticePath=Resources.Load<Texture2D>("MiniGarden/GardenPath");
            string hint=n.kind==2 && t>=n.Duration-5 ? (n.Load>0?"布朗正在把蛋糕运回仓库":"装箱时间已到，货箱空着") : NoticeHint[n.kind];
            GUI.Label(new Rect(24,455,492,49),hint,roomCenter);
            GardenFrame(new Rect(36,507,468,419),13);
            if(n.kind==1)
            {
                GUI.DrawTextureWithTexCoords(FieldRect,noticeBoard,new Rect(0,.2f,1,.8f));
                DrawLeakingRoof(n,t);
            }
            else
            {
                GUI.DrawTextureWithTexCoords(FieldRect,noticePath,new Rect(0,.49f,1,.5f));
                if(n.kind==0)DrawNoticeGuard(n,t);
                else DrawPacking(n,t);
            }
            float pulse=(float)(GardenClock-noticeHitTime)*2.8f;
            if(pulse>=0 && pulse<1)
            {
                for(int j=0;j<9;j++)
                {
                    float angle=j*2.4f;
                    Vector2 v=noticeBurst+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*(11+42*pulse);
                    HudPip(v.x,v.y+31*pulse*pulse,10*(1-pulse),j%2==0?Honey:Pine);
                }
            }
            GardenFrame(new Rect(48,933,444,43),15);
            string score=n.kind==2 && t<n.Duration-5 ? (t<overweightUntil?"装不下了，换一块试试":$"装箱 {n.Load}/10     {Mathf.CeilToInt(n.Duration-5-t)} 秒后出发") : $"得分  {n.Score(now)} / 10";
            GUI.Label(new Rect(52,934,436,40),score,roomLight);
        }
        void DrawNoticeGuard(VillageNotice n,float t)
        {
            if(!noticeMilo)noticeMilo=Resources.Load<Texture2D>("MiniGarden/ScoutThrow");
            if(!noticeStand)noticeStand=Resources.Load<Texture2D>("MiniGarden/ScoutReady");
            float age=t-shotAt;
            for(int lane=0;lane<3;lane++)
            {
                float x=Lane(lane);
                if(lane<2)for(int y=544;y<806;y+=22)
                    GardenBox(new Rect(x+58,y,3,11),new Color(.54f,.25f,.09f,.42f),1);
                GardenBox(new Rect(x-57,811,114,12),Bark,4);
                GardenBox(new Rect(x-55,812,110,6),Honey,3);
                for(int j=-1;j<=1;j++)
                {
                    GardenBox(new Rect(x+42*j-5,800,10,32),Bark,4);
                    GardenBox(new Rect(x+42*j-3,800,6,27),Honey,2);
                }
            }
            for(int i=0;i<10;i++)
            {
                bool pending=i==hitAnt && age<.42f;
                float u=(t-AntStart(i))/n.Window;
                if(u<0 || (!pending && (u>=1 || (n.hits&(1<<i))!=0)))continue;
                NoticeIcon(Centred(AntLocation(i,u),78),0,u*261/20);
            }
            GroundOval(new Rect(232,890,76,17),.38f);
            Rect hero=new Rect(209,790,122,122);
            if(age<.59f && hitAnt>=0)
            {
                int f=Mathf.Min(29,(int)(age*50));
                GUI.DrawTextureWithTexCoords(hero,noticeMilo,new Rect(f%6/6f,(4-f/6)/5f,1f/6,.2f));
                float u=(age-.21f)/.21f;
                if(u>=0 && u<1)
                {
                    var p=Vector2.Lerp(new Vector2(289,824),shotPoint,u);
                    p.y-=Mathf.Sin(u*Mathf.PI)*32;
                    Piece(2,p,30);
                }
                if(age>=.42f)
                {
                    noticeBurst=shotPoint;
                    noticeHitTime=GardenClock-age+.42;
                }
            }
            else
            {
                int f=(int)(t*12)%24;
                GUI.DrawTextureWithTexCoords(hero,noticeStand,new Rect(f%8/8f,(5-f/8)/6f,.125f,1f/6));
            }
        }
        void DrawLeakingRoof(VillageNotice n,float t)
        {
            for(int i=0;i<Leaks.Length;i++)
            {
                Vector2 p=Leaks[i];
                if((n.hits&(1<<i))!=0){Piece(1,p,97);continue;}
                Piece(0,p,101);
                float u=Mathf.Repeat(t*1.55f+i*.37f,1);
                NoticeIcon(Centred(p+Vector2.up*(11+66*u*u),31-9*u),1,0);
            }
            for(int i=0;i<40;i++)
            {
                float u=Mathf.Repeat(t*(1+i%3*.23f)+i*.734f,1);
                GardenBox(new Rect(45+Mathf.Repeat(i*137-u*33,449),517+u*372,2,19),new Color(.8f,.97f,1,.49f),1);
            }
            GardenFrame(new Rect(201,828,138,88),21);
            if(n.hits!=31)Piece(1,draggingPatch?patchPoint:PatchDock,88);
            else GUI.Label(new Rect(201,828,138,88),"修补完成",roomLight);
        }

        void DrawPacking(VillageNotice n,float t)
        {
            float trip=t-(n.Duration-5);
            if(trip<0)
            {
                for(int i=0;i<Weights.Length;i++)
                {
                    Vector2 p=Plate(i);
                    bool selected=(n.hits&(1<<i))!=0;
                    Piece(3,p,121);
                    if(selected)Piece(1,p,69);
                    else NoticeIcon(Centred(p-Vector2.up*9,54+Weights[i]*5),2,0);
                    Rect tag=new Rect(p.x-32,p.y+29,64,30);
                    GardenFrame(tag,12);
                    GUI.Label(tag,$"{Weights[i]} 格",roomLight);
                }
            }
            if(n.Load==0)return;
            var route=millRoute??=new BramRoute("Bram");
            if(route.track==null)return;
            int tick=Mathf.Clamp((int)(trip*38),0,179);
            if(trip>=0)FreightFoley(tick,0);
            int k=tick*9;
            var a=route.track;
            float scale=trip<0?.48f:.89f;
            float x=trip<0?88:15,y=trip<0?761:540;
            if(trip>=0)
            {
                float u=Mathf.SmoothStep(0,1,trip/.65f);
                scale=Mathf.Lerp(.48f,.89f,u);
                x=Mathf.Lerp(88,15,u);
                y=Mathf.Lerp(761,540,u);
            }
            for(int j=0;j<9;j+=3)
            {
                float w=j==6?102:44;
                GroundOval(new Rect(x+scale*(a[k+j]-w*.5f),y+scale*(a[k+j+1]-8),scale*w,scale*16),.27f);
            }
            var crop=route.crops[tick];
            Rect r=crop.pixels;
            GUI.DrawTextureWithTexCoords(new Rect(x+scale*r.x,y+scale*r.y,r.width*scale,r.height*scale),route.pages[tick/36],crop.uv);
            var tagPos=new Vector2(x+scale*(a[k+6]-27),y+scale*(a[k+7]-23-59.6f*a[k+8]));
            NoticeIcon(Centred(tagPos,33*scale),2,0);
            if(trip<0)
            {
                GUI.Label(new Rect(280,807,166,35),"已装箱",roomDark);
                RoomMeter(new Rect(283,856,160,17),n.Load*.1f);
            }
        }
    }
}
