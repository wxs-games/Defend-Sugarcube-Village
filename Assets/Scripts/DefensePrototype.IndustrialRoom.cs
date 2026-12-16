using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private static readonly Color BayWall = new Color32(43,53,80,255);
        private static void BayPlate(float x,float y,float w,float h,Color face)
        {
            Fill(new Rect(x-2,y-2,w+4,h+5),Ink);
            Fill(new Rect(x,y,w,h),face);
            Fill(new Rect(x,y,w,2),Color.Lerp(face,Vibe20.Ivory,.32f));
            Fill(new Rect(x,y+h-3,w,3),Color.Lerp(face,Ink,.55f));
        }

        private Texture2D interiorArt, roomBackdrop;
        private Material roomDusk;

        private static readonly int RoomPartRect = Shader.PropertyToID("_PartRect");
        private static readonly int RoomAtlasRect = Shader.PropertyToID("_AtlasRect");
        private static readonly int RoomLightState = Shader.PropertyToID("_RoomLight");

        private void RoomSlice(Rect target,float x,float y,float w,float h)
        {
            Rect uv = new Rect(x/1254,1-(y+h)/1254,w/1254,h/1254);
            if (!roomDusk)
            {
                GUI.DrawTextureWithTexCoords(target,interiorArt,uv);
                return;
            }
            roomDusk.SetVector(RoomPartRect,new Vector4(target.x,target.y,target.width,target.height));
            roomDusk.SetVector(RoomAtlasRect,new Vector4(uv.x,uv.y,uv.width,uv.height));
            Graphics.DrawTexture(target,interiorArt,uv,0,0,0,0,roomDusk);
        }

        private void DrawIndustrialRoom(bool warehouse,float inset)
        {
            long now=BaseNow;
            if (!interiorArt) interiorArt=Resources.Load<Texture2D>("Outpost/RoomParts");
            if (!roomBackdrop)
            {
                roomBackdrop=Resources.Load<Texture2D>("Outpost/RoomArt");
                Shader shader=Resources.Load<Shader>("DefenseUI/RoomDusk");
                if (shader && shader.isSupported) roomDusk=new Material(shader);
            }
            Matrix4x4 saved=GUI.matrix;
            float scale=Mathf.Clamp((270-inset)/230f,.76f,1);
            if(scale<1)
            {
                Fill(new Rect(0,0,540,298),BayWall);
                GUI.matrix=saved*Matrix4x4.TRS(new Vector3(270,270,0),Quaternion.identity,new Vector3(scale,scale,1))
                    *Matrix4x4.Translate(new Vector3(-270,-270,0));
            }
            // Sample inside the seam so mip filtering cannot bleed between rooms.
            Rect area = new Rect(0,0,540,298);
            Rect uv = warehouse ? new Rect(0,.504f,1,.496f) : new Rect(0,0,1,.499f);
            var parts=ProductionAt(BaseSite.Salvage,now);
            float t=!warehouse && parts.Running ? Mathf.Repeat(Time.unscaledTime,3.2f) : 0;
            float stroke=MotionStep(t,1.65f,2.1f)-MotionStep(t,2.47f,3.04f);
            float head=129+stroke*41;
            if (roomDusk)
            {
                roomDusk.SetVector(RoomPartRect,Vector4.zero);
                roomDusk.SetVector(RoomLightState,new Vector4(warehouse?1:0,head,stroke,0));
                Graphics.DrawTexture(area,roomBackdrop,uv,0,0,0,0,roomDusk);
            }
            else GUI.DrawTextureWithTexCoords(area,roomBackdrop,uv);
            if(warehouse)
            {
                DrawStockRack(50,294,parts,false);
                DrawStockRack(382,122,ProductionAt(BaseSite.Training,now),true);
            }
            else DrawProductionLine(parts,t,head);
            GUI.matrix=saved;
        }

        private void DrawStockRack(int x,int width,ProductionState run,bool training)
        {
            for(int row=0;row<4;row++)
            {
                int y=260-row*48;
                int columns = run.Capacity/4 + (row < run.Capacity%4 ? 1 : 0);
                for(int col=0;col<columns;col++)
                {
                    int index=row*(run.Capacity/4)+Mathf.Min(row,run.Capacity%4)+col;
                    float cx=x+8+(width-16)*(col+.5f)/columns;
                    if(index>=run.Stock) continue;
                    float w=Mathf.Min(48,(width-16f)/columns-2);
                    DrawGroundShadow(new Rect(cx-w*.55f,y-6,w*1.1f,9));
                    RoomSlice(new Rect(cx-w*.5f,y-w*.8f-2,w,w*.8f),training?654:53,77,548,433);
                }
            }
            string name=training?"战术芯片":"烬钢";
            float center=training?430:x+width*.5f;
            Fill(new Rect(center-90,269,180,26),Ink);
            DrawCurrencyIcon(new Rect(center-86,270,24,24),training?1:0);
            GUI.Label(new Rect(center-61,268,150,26),$"{name} {run.Stock}/{run.Capacity}",homeWeaponStatusStyle);
        }

        private void DrawProductionLine(ProductionState run,float t,float head)
        {
            // A stroke machines a component. Only the production clock awards a batch.
            float travel=MotionStep(t,0,1.6f);
            Color light=run.Running?Mint:Vibe20.Gold;
            // Die meets the billet at y=203, then forms the flange over the last 5 units.
            float compression=Mathf.Clamp01((head+38-203)/5);
            for(int i=-1;i<5;i++)
            {
                float x=54+(i+travel)*108;
                bool pressed=i>=2 || (i==1 && t>=2.1f);
                float forming=pressed ? 1 : i==1 ? compression : 0;
                float width=62+7*forming;
                float height=27-5*forming;
                DrawGroundShadow(new Rect(x-width*.58f,222,width*1.16f,14));
                Rect part=new Rect(x-width/2,230-height,width,height);
                if(pressed) RoomSlice(part,642,994,545,208);
                else RoomSlice(part,87,996,484,206);
            }

            for(int i=0;i<2;i++)
            {
                float x=228+i*66;
                BayPlate(x,104,18,head-98,Vibe20.Slate);
                Fill(new Rect(x+3,105,5,head-102),Vibe20.Silver);
            }
            BayPlate(250,104,40,head-99,Steel);
            Fill(new Rect(255,105,7,head-100),Vibe20.Silver);
            BayPlate(219,103,102,13,Vibe20.Slate);
            RoomSlice(new Rect(199,head,142,40),52,586,1146,328);
            BayPlate(207,245,126,38,BayWall);
            GUI.Label(new Rect(207,245,126,29),run.Running?"生产中":run.Stock>=run.Capacity?"满仓停机":"已完成",homeWeaponStatusStyle);
            if(t>2.07f && t<2.45f)
            {
                float age=(t-2.07f)/.38f;
                for(int i=0;i<14;i++)
                {
                    float side=i%2==0?1:-1;
                    Vector2 origin=new Vector2(270+side*27,207);
                    Vector2 delta=new Vector2(side*(22+i*3),-12-(i*17%48));
                    Vector2 tip=origin+delta*age+Vector2.up*age*age*23;
                    MapLine(tip-delta*.17f,tip,2,i%3==0?Vibe20.Ivory:Vibe20.Gold);
                }
            }

            Fill(new Rect(217,274,106,5),Ink);
            float fraction=run.Running?Mathf.Clamp01((BaseNow-run.BatchStart)/(float)SiteBatchSeconds(BaseSite.Salvage)):1;
            Fill(new Rect(217,274,106*fraction,5),light);
        }
    }
}
