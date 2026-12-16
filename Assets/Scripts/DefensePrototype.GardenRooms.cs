using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        Texture2D roomsA, roomsB, roomKit;
        GUIStyle rosterTitle,roomSignature;
        GUIStyle roomTitle, roomHeading, roomBody, roomRight, roomSmall, roomCenter, roomLight, roomDark;
        static readonly string[] RoomNames={"村庄大厅","工匠工坊","瓶盖训练场","方糖仓库","瞭望塔","草莓温室","委托邮局"};
        static readonly Rect[] RoomIcons={
            new Rect(94,1026,199,207),new Rect(382,1010,201,231),
            new Rect(648,1008,181,234),new Rect(902,1014,282,215)
        };
        static readonly Rect PaperSrc=new Rect(18,30,1219,451);
        static readonly Rect GreenSrc=new Rect(7,509,1240,233);
        static readonly Rect GoldSrc=new Rect(7,747,1240,231);

        void PrepareRooms()
        {
            if(!roomKit) roomKit=Resources.Load<Texture2D>("MiniGarden/roomKit");
            if(!roomsA) roomsA=Resources.Load<Texture2D>("MiniGarden/roomsA");
            if(!roomsB) roomsB=Resources.Load<Texture2D>("MiniGarden/roomsB");
            if(roomTitle!=null) return;
            GUIStyle Text(GUIStyle basis,int size,Color color,TextAnchor align)
            {
                var style=new GUIStyle(basis){fontSize=size,alignment=align,clipping=TextClipping.Clip,wordWrap=false};
                style.normal.textColor=ImguiSwatch(color);
                return style;
            }
            Color cream=new Color32(255,247,211,255);
            rosterTitle=Text(captionStyle,15,Pine,TextAnchor.MiddleCenter);
            roomSignature=Text(captionStyle,17,new Color32(255,221,156,255),TextAnchor.MiddleLeft);
            roomTitle=Text(labelStyle,28,cream,TextAnchor.MiddleLeft);
            roomHeading=Text(labelStyle,23,Pine,TextAnchor.MiddleLeft);
            roomBody=Text(captionStyle,18,Bark,TextAnchor.MiddleLeft);
            roomRight=Text(labelStyle,18,Bark,TextAnchor.MiddleRight);
            roomSmall=Text(captionStyle,16,Bark,TextAnchor.MiddleLeft);
            roomCenter=Text(labelStyle,17,Bark,TextAnchor.MiddleCenter);
            roomLight=Text(labelStyle,21,cream,TextAnchor.MiddleCenter);
            roomDark=Text(labelStyle,21,Bark,TextAnchor.MiddleCenter);
        }

        // Preserve the curved corners and leather seams at every control width.
        void RoomSlice(Rect r,Rect src,float edge)
        {
            if(Event.current.type!=EventType.Repaint) return;
            float border=src.y<100?100:87;
            edge=Mathf.Min(edge,Mathf.Min(r.height,r.width)*.46f);
            for(int j=0;j<3;j++)
            for(int i=0;i<3;i++)
            {
                float x=i==0?r.x:i==1?r.x+edge:r.xMax-edge;
                float y=j==0?r.y:j==1?r.y+edge:r.yMax-edge;
                float u=i==0?src.x:i==1?src.x+border:src.xMax-border;
                float v=j==0?src.y:j==1?src.y+border:src.yMax-border;
                float w=i==1?src.width-border*2:border,h=j==1?src.height-border*2:border;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,i==1?r.width-2*edge:edge,j==1?r.height-2*edge:edge),
                    roomKit,new Rect(u/1254,1-(v+h)/1254,w/1254,h/1254));
            }
        }

        void RoomPanel(Rect r,PanelSkin skin=PanelSkin.List)
        {
            if(r.width<90)
            {
                GardenBox(r,skin==PanelSkin.Action?Honey:skin==PanelSkin.Disabled?
                    new Color32(215,199,165,255):new Color32(248,218,156,255),9);
                return;
            }
            RoomSlice(r,PaperSrc,r.height<100?13:18);
        }

        void RoomIcon(Rect r,int index)
        {
            Rect s=RoomIcons[index];
            GUI.DrawTextureWithTexCoords(r,roomKit,new Rect(s.x/1254,1-s.yMax/1254,s.width/1254,s.height/1254));
        }

        // The village has its own display names. All rewards still use the same ledger.
        static string RoomCopy(string s) => s.Replace("烬钢精炼","方糖加工").Replace("烬钢","方糖")
            .Replace("战术芯片","绿叶").Replace("辉晶","蜜滴").Replace("回收工坊","工匠工坊").Replace("基地设施","村庄设施").Replace("基地精力","村庄精力")
            .Replace("指挥中心","村庄大厅").Replace("基地事务","委托邮局").Replace("物资仓库","方糖仓库")
            .Replace("回收旧城废料","运回方糖").Replace("整理训练资料","整理训练笔记")
            .Replace("无人机空投","空投包裹").Replace("工程队","搬运队");

        void RoomLabel(Rect r,string value,GUIStyle style)
        {
            var ink=style==labelStyle?roomHeading:style==statusStyle?roomRight:
                style==homeWeaponStatusStyle?roomCenter:style==compactHudHintStyle?roomSmall:roomBody;
            string copy=RoomCopy(value);
            var original=ink.fontSize;
            ink.fontSize=Mathf.Min(original,Mathf.Max(14,(int)(r.width/Mathf.Max(1,copy.Length))));
            GUI.Label(r,copy,ink);
            ink.fontSize=original;
        }

        void RoomButton(Rect r,string value,Color color,System.Action action,bool available=true,UiSound? sound=UiSound.Click)
        {
            bool down=available && GUI.enabled && r.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face=r;
            if(down) face.y+=2;
            if(!available)
            {
                GardenBox(face,new Color32(148,110,71,255),15);
                GardenBox(new Rect(face.x+2,face.y+2,face.width-4,face.height-5),new Color32(225,205,164,255),14);
            }
            else RoomSlice(face,color==Mint?GreenSrc:GoldSrc,Mathf.Min(23,r.height*.39f));
            string label=RoomCopy(value);
            var style=available && color==Mint?roomLight:roomDark;
            style.fontSize=Mathf.Min(r.width>300?24:21,Mathf.Max(14,(int)((r.width-18)/Mathf.Max(1,label.Length))));
            GUI.Label(face,label,style);
            style.fontSize=21;
#if UNITY_EDITOR
            if(roomProbe && available && Event.current.type==EventType.Repaint && r.Contains(probePoint))
                probeClick=action;
#endif
            if(available && GUI.Button(r,GUIContent.none,GUIStyle.none))
            {
                if(sound.HasValue) PlayUiSound(sound.Value);
                action();
            }
        }

        void RoomMeter(Rect r,float value)
        {
            GardenBox(r,new Color32(189,146,95,255),r.height/2);
            r.width*=Mathf.Clamp01(value);
            if(r.width>0) GardenBox(r,new Color32(19,148,110,255),r.height/2);
        }

        bool IsGardenRoom => basePage is BasePage.Construction or BasePage.Tasks or BasePage.Operations
            or BasePage.Activity or BasePage.Achievements or BasePage.Notice;

        void DrawGardenRoom(float safeTop,float footer)
        {
            PrepareRooms();
            BaseSite site=basePage==BasePage.Notice?NoticeRoom:basePage==BasePage.Construction?selectedBaseSite:basePage==BasePage.Activity?
                BaseSite.Crops:basePage==BasePage.Operations?BaseSite.Post:BaseSite.Lookout;
            var data=GetBaseSite(site);
            if(Event.current.type==EventType.Repaint)
            {
                for(int y=0;y<LayoutHeight;y+=296)
                    GUI.DrawTextureWithTexCoords(new Rect(0,y,540,296),roomsB,new Rect(.504f,.006f,.49f,.487f));
                GardenBox(new Rect(16,325,508,footer-341),new Color32(255,237,195,235),20);
                DrawRoomScene(site,safeTop,data.level>0);
                if(basePage==BasePage.Notice) NoticeAtmosphere(0,292);
            }
            GardenFrame(new Rect(13,295,514,70),22);
            GUI.Label(new Rect(34,298,206,36),RoomNames[(int)site],roomTitle);
            GUI.Label(new Rect(35,333,204,25),Resident(site).Card,roomSignature);
            GUI.Label(new Rect(239,300,118,59),data.level>0?$"Lv.{data.level} / 3":"待建造",roomLight);
            if(basePage is BasePage.Construction or BasePage.Notice)
            {
                LoadGardenPlots();
                GardenBuilding(site,Mathf.Max(data.level,1),new Rect(409,300,65,58));
            }
            else if(data.level<BaseMaxSiteLevel)
                RoomButton(new Rect(369,306,142,48),data.level==0?"建造":data.upgradeAt>0?"施工进度":"升级",Amber,
                    ()=>{selectedBaseSite=site;basePage=BasePage.Construction;});
            else
            {
                RoomIcon(new Rect(379,313,33,34),0);
                GUI.Label(new Rect(418,304,87,51),progress.salvage.ToString(),roomLight);
            }
            DrawBasePage(footer);
            if (site == BaseSite.Storage && basePage==BasePage.Construction) DrawWarehouseTransfer();
#if UNITY_EDITOR
            if(roomProbe && Event.current.type==EventType.Repaint)
            {
                HudPip(probePoint.x,probePoint.y,32,new Color(1,.95f,.64f,.65f));
                HudPip(probePoint.x,probePoint.y,18,Pine);
            }
#endif
        }
    }
}
