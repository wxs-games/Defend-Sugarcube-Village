using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Pixel insets in top, bottom, left, right order. The active playfield
        // remains centred so screen (bottom-up) and IMGUI (top-down) agree.
        static Vector4 portraitInsets;
        static float capsuleBottom, capsuleLeft;
        static Rect fittedPortrait;
        static float modalTop=ContentTop;
#if UNITY_EDITOR
        static Vector2 previewSurface;
        static Vector4 previewInsets;
        static Vector2 previewMenu;
#endif
        static Vector2 PortraitSurface()
        {
#if UNITY_EDITOR
            if(previewSurface.x>0) return previewSurface;
#endif
            return new Vector2(Screen.width,Screen.height);
        }

        static Rect FitPortrait(float w,float h,Vector4 inset,float menuBottom)
        {
            // The title starts at 70, the first full-width panel at 137.
            float halfW=Mathf.Max(1,w*.5f-Mathf.Max(inset.z,inset.w));
            float s=Mathf.Min(halfW*2/LayoutWidth,h/LayoutHeight);
            s=Mathf.Min(s,(h*.5f-inset.x)/(LayoutHeight*.5f-64));
            s=Mathf.Min(s,(h*.5f-inset.y)/(LayoutHeight*.5f-56));
            s=Mathf.Min(s,(h*.5f-menuBottom)/(LayoutHeight*.5f-124));
            if(!(s>0)) s=Mathf.Min(w/LayoutWidth,h/LayoutHeight);
            return new Rect((w-LayoutWidth*s)*.5f,(h-LayoutHeight*s)*.5f,LayoutWidth*s,LayoutHeight*s);
        }

        static void SamplePortrait()
        {
            int w=Screen.width,h=Screen.height;
            Rect a=Screen.safeArea;
            portraitInsets=a.width>0 && a.height>0 ?
                new Vector4(h-a.yMax,a.yMin,a.xMin,w-a.xMax) : Vector4.zero;
            capsuleLeft=w;
            capsuleBottom=0;
#if UNITY_EDITOR
            if(previewSurface.x>0)
            {
                portraitInsets=previewInsets;
                capsuleLeft=previewMenu.x;
                capsuleBottom=previewMenu.y;
            }
#elif UNITY_WEBGL && TTSDK_MIX_ENGINE
            if(hostWidth!=w || hostHeight!=h || Time.unscaledTime>=refreshInsetsAt)
            {
                hostWidth=w;
                hostHeight=h;
                int result=Outpost_GetInsets(out Vector4 metrics);
                if(result>0) hostInsets=metrics;
                else if(hostInsets.z<=0) hostInsets=new Vector4(.06f,0,.12f,.72f);
                refreshInsetsAt=Time.unscaledTime+(result==2?10f:1f);
            }
            portraitInsets.x=Mathf.Max(portraitInsets.x,h*hostInsets.x);
            portraitInsets.y=Mathf.Max(portraitInsets.y,h*hostInsets.y);
            capsuleLeft=w*hostInsets.w;
            capsuleBottom=h*hostInsets.z;
#endif
        }

        static Rect PortraitViewport(float width,float height)
        {
            if(width!=Screen.width || height!=Screen.height)
                return FitPortrait(width,height,Vector4.zero,0);
            var surface=PortraitSurface();
            var v=FitPortrait(surface.x,surface.y,portraitInsets,capsuleBottom);
            v.center=new Vector2(width*.5f,height*.5f);
            return v;
        }

        static void GetPortraitSafeInsets(Rect viewport,float scale,out float safeTop,out float safeBottom)
        {
            Vector2 size=PortraitSurface();
            float x=(size.x-viewport.width)*.5f, y=(size.y-viewport.height)*.5f;
            statusInset=Mathf.Max(0,(portraitInsets.x-y)/scale);
            safeBottom=Mathf.Max(0,(portraitInsets.y-y)/scale);
            menuLeft=capsuleBottom>y ? Mathf.Clamp((capsuleLeft-x)/scale,0,LayoutWidth) : LayoutWidth;
            safeTop=Mathf.Max(statusInset,capsuleBottom>y ? (capsuleBottom-y)/scale+6 : 0);
            modalTop=Mathf.Clamp(ContentTop+(safeTop-safeBottom)*.5f,safeTop,LayoutHeight-safeBottom-ContentHeight);
        }

        // Draw only the outer bands. No change to the camera's world footprint,
        // spawning, or the coordinate system used by the battle input handlers.
        void DrawPortraitEdges(Rect view,float scale,bool shade)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Vector2 size=PortraitSurface();
            float dx=(size.x-view.width)*.5f/scale,dy=(size.y-view.height)*.5f/scale;
            if(dx<.01f && dy<.01f) return;
            bool field=story==VillageStory.Echo || (story==VillageStory.None && state!=RunState.Ready);
            if(!shade && !field)
            {
                PrepareRooms();
                DrawTableBands(dx,dy);
                return;
            }
            Texture2D tex=null;
            if(!shade)
                tex=story==VillageStory.None && pathShown && pathGround ? pathGround.texture : GardenPlate(0).texture;
            void Strip(Rect r,Rect uv)
            {
                if(shade) Fill(r,WithOpacity(Vibe20.Ink,.74f));
                else if(tex) GUI.DrawTextureWithTexCoords(r,tex,uv);
                else Fill(r,Pine);
            }
            if(dy>.01f)
            {
                float v=Mathf.Min(.15f,dy/LayoutHeight);
                Strip(new Rect(0,-dy,LayoutWidth,dy),new Rect(0,1,1,-v));
                Strip(new Rect(0,LayoutHeight,LayoutWidth,dy),new Rect(0,v,1,-v));
            }
            if(dx>.01f)
            {
                if(shade)
                {
                    Strip(new Rect(-dx,-dy,dx,LayoutHeight+2*dy),default);
                    Strip(new Rect(LayoutWidth,-dy,dx,LayoutHeight+2*dy),default);
                    return;
                }
                // Frame the active field with the same wooden trim as room panels.
                PrepareRooms();
                DrawTableBands(dx,dy,false);
                var tint=new Color(.16f,.07f,.02f,.28f);
                Fill(new Rect(-dx,-dy,dx,LayoutHeight+2*dy),tint);
                Fill(new Rect(LayoutWidth,-dy,dx,LayoutHeight+2*dy),tint);
                float lip=Mathf.Min(3,dx);
                Fill(new Rect(-lip,0,lip,LayoutHeight),Bark);
                Fill(new Rect(LayoutWidth,0,lip,LayoutHeight),Bark);
            }
        }

        // Match the wood atlas tile used by rooms and the roster at y=0.
        // Continue its grain into the safe area without repeating village props.
        void DrawTableBands(float dx,float dy,bool caps=true)
        {
            Rect uv=new Rect(.504f,.006f,.49f,.487f);
            for(float y=-Mathf.Ceil(dy/296)*296;y<LayoutHeight+dy;y+=296)
            {
                float lo=Mathf.Max(-dy,y),hi=Mathf.Min(LayoutHeight+dy,y+296);
                float v=uv.y+(y+296-hi)*uv.height/296;
                float h=(hi-lo)*uv.height/296;
                if(dx>.01f)
                {
                    float u=uv.width*Mathf.Min(dx/LayoutWidth,1);
                    GUI.DrawTextureWithTexCoords(new Rect(-dx,lo,dx,hi-lo),roomsB,new Rect(uv.x+u,v,-u,h));
                    GUI.DrawTextureWithTexCoords(new Rect(LayoutWidth,lo,dx,hi-lo),roomsB,new Rect(uv.xMax,v,-u,h));
                }
                if(caps && (lo<0 || hi>LayoutHeight))
                {
                    float start=lo<0 ? lo : Mathf.Max(lo,LayoutHeight);
                    float end=lo<0 ? Mathf.Min(hi,0) : hi;
                    GUI.DrawTextureWithTexCoords(new Rect(0,start,LayoutWidth,end-start),roomsB,
                        new Rect(uv.x,uv.y+(y+296-end)*uv.height/296,uv.width,(end-start)*uv.height/296));
                }
            }
        }
    }
}
