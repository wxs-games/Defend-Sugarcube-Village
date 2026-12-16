using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // The rooms share two panoramic atlases, with 3px guard bands at the seams.
        static readonly int[] RoomTiles={0,1,4,2,3,5,6};

        void DrawRoomScene(BaseSite site,float safeTop,bool staffed)
        {
            int tile=RoomTiles[(int)site];
            float top=Mathf.Clamp(safeTop,0,105);
            GUI.DrawTextureWithTexCoords(new Rect(0,0,540,309),tile<4?roomsA:roomsB,
                new Rect(.002f+tile%2*.5f,.503f-(tile%4/2)*.5f,.496f,.493f));
            // Keep residents and their contact points in the same scenery coordinates.
            var old=GUI.matrix;
            var oldTop=gardenTop;
            var oldScale=gardenScale;
            gardenTop=0;
            gardenScale=540f/910;
            GUI.matrix=old*Matrix4x4.Scale(new Vector3(1,309f/304,1));
            try
            {
                if(!staffed)
                {
                    LoadGardenPlots();
                    GardenBox(new Rect(0,0,540,304),new Color(.24f,.11f,.02f,.39f),0);
                    DrawGardenHeader(site,Mathf.Min(182,254-top));
                    return;
                }
                switch(site)
                {
                    case BaseSite.Command:
                        DrawKeeper(0,true);
                        break;
                    case BaseSite.Salvage:
                        bool working=ProductionAt(site,BaseNow).Running;
                        DrawCraft(true,442,469,315,working,true);
                        int sugar=SiteStock(site,BaseNow);
                        GroundOval(new Rect(368,259,107,17),.32f);
                        RoomIcon(new Rect(375,224,95,53),3);
                        for(int i=0;i<Mathf.Min(sugar,3);i++)
                            RoomIcon(new Rect(387+i*23,215,24,26),0);
                        break;
                    case BaseSite.Storage:
                        DrawWarehouseBram();
                        break;
                    case BaseSite.Training:
                        DrawPractice(0,true,BaseNow);
                        break;
                    case BaseSite.Lookout:
                        DrawWatch(0,true);
                        break;
                    case BaseSite.Crops:
                        DrawCraft(false,407,482,315,true,true);
                        break;
                    case BaseSite.Post:
                        DrawMail(true,BaseNow);
                        break;
                }
            }
            finally { GUI.matrix=old; gardenTop=oldTop; gardenScale=oldScale; }
        }
    }
}
