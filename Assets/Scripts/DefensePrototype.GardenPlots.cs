using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        Texture2D gardenHouses,gardenYards;

        // Rows follow the persisted site IDs. Each rectangle has its own ground pivot.
        static readonly Rect[,] PlotArt = {
            {new Rect(45,59,294,329),new Rect(372,48,332,341),new Rect(726,4,349,386)},
            {new Rect(39,1135,291,237),new Rect(365,1118,328,257),new Rect(717,1053,355,328)},
            {new Rect(22,92,367,313),new Rect(424,93,389,316),new Rect(842,40,405,385)},
            {new Rect(50,810,271,225),new Rect(390,801,285,238),new Rect(715,755,368,297)},
            {new Rect(82,446,202,301),new Rect(429,433,220,316),new Rect(769,395,258,357)},
            {new Rect(36,567,331,172),new Rect(428,529,388,215),new Rect(836,460,405,292)},
            {new Rect(30,868,346,300),new Rect(412,850,393,326),new Rect(834,822,413,364)}
        };
        static readonly Rect[] Lots = {
            new Rect(192,116,465,532),new Rect(491,610,402,286),
            new Rect(31,946,345,263),new Rect(22,626,350,265),
            new Rect(670,240,213,343),new Rect(595,935,266,164),
            new Rect(460,1114,424,306)
        };

        void LoadGardenPlots()
        {
            if(!gardenHouses) gardenHouses=Resources.Load<Texture2D>("MiniGarden/houses");
            if(!gardenYards) gardenYards=Resources.Load<Texture2D>("MiniGarden/yards");
        }

        void GardenBuilding(BaseSite site,int level,Rect target)
        {
            bool yard=site is BaseSite.Training or BaseSite.Crops or BaseSite.Post;
            Rect src=PlotArt[(int)site,level-1];
            float w=yard?1254:1086,h=yard?1254:1448;
            GUI.DrawTextureWithTexCoords(target,yard?gardenYards:gardenHouses,
                new Rect(src.x/w,1-src.yMax/h,src.width/w,src.height/h));
        }

        Rect BuildingBounds(BaseSite site,int level)
        {
            Rect r=Lots[(int)site];
            float scale=level==1?.81f:level==2?.94f:1;
            float height=r.height*scale;
            if(site==BaseSite.Crops && level<3) height*=.78f;
            if(site==BaseSite.Salvage && level<3) height*=.89f;
            return new Rect(r.center.x-r.width*scale/2,r.yMax-height,r.width*scale,height);
        }

        void GroundOval(Rect r,float opacity)
        {
            var previous=GUI.color;
            GUI.color=ImguiSwatch(new Color(.31f,.12f,.02f,opacity));
            GUI.DrawTexture(r,circle.texture);
            GUI.color=previous;
        }

        void DrawGardenPlots(float t)
        {
            LoadGardenPlots();
            for(int i=0;i<Lots.Length;i++)
            {
                BaseSite site=(BaseSite)i;
                int level=GetBaseSite(site).level;
                Rect r=Lots[i];
                if(level==0)
                {
                    // Empty sites retain just four pairs of survey marks on bare wood.
                    float y=r.yMax-r.height*.32f;
                    for(int j=0;j<4;j++)
                    {
                        float dx=j%2==0?1:-1,dy=j<2?1:-1;
                        float x=r.center.x-dx*r.width*.36f, z=y-dy*54;
                        Vector2 p=GardenRect(x,z,0,0).position;
                        MapLine(p,GardenRect(x+dx*29,z,0,0).position,2,Bark);
                        MapLine(p,GardenRect(x,z+dy*22,0,0).position,2,Bark);
                    }
                    continue;
                }
                r=BuildingBounds(site,level);
                float age=site==builtSite?t-builtAt:10;
                float appear=Mathf.Clamp01(age/.5f);
                float bounce=1+Mathf.Sin(appear*6.28f)*.11f*(1-appear);
                r.yMin=r.yMax-r.height*bounce*Mathf.SmoothStep(.1f,1,appear*2.2f);
                for(int j=0;j<3;j++)
                {
                    float half=r.width*(.48f-j*.07f);
                    GroundOval(GardenRect(r.center.x-half+5,r.yMax-69+j*7,2*half,75-j*12),.15f);
                }
                GardenBuilding(site,level,GardenRect(r.x,r.y,r.width,r.height));
                if(age<.72f)
                    for(int j=0;j<10;j++)
                    {
                        float u=age/.72f;
                        float x=r.center.x+((j%2==0)?1:-1)*r.width*(.23f+.3f*u);
                        float size=(1-u)*16;
                        GardenBox(GardenRect(x,r.yMax-12-j%5*34-60*u,size,size),Honey,5);
                    }
            }
        }

        int Occupied(BaseSite site) => site==builtSite && Time.unscaledTime-builtAt<.43f ? 0 : GetBaseSite(site).level;

        void OpenGardenService(BaseSite site)
        {
            if(site==BaseSite.Lookout) { guidePage=-1; basePage=BasePage.Tasks; }
            if(site==BaseSite.Crops) EnterSupply(0);
            if(site==BaseSite.Post) basePage=BasePage.Operations;
        }

        void DrawGardenHeader(BaseSite site,float height)
        {
            LoadGardenPlots();
            int level=Mathf.Max(1,GetBaseSite(site).level);
            Rect src=PlotArt[(int)site,level-1];
            float w=Mathf.Min(320,height*src.width/src.height);
            GardenBuilding(site,level,new Rect(270-w/2,274-height,w,height));
        }
    }
}
