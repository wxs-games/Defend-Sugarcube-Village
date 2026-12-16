using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Tools/mortar_tracks.py renders 15 aim poses, 8 tread phases, then 16 jack poses.
        private Sprite[] starFrames;
        private Transform starShadow;
        private readonly Transform[] starFootShadows = new Transform[2];
        // Contact points of the re-baked 320 x 256 silhouette.
        private const float StarFootX = 109f / 256 * 1.9375f * FormationArtScale;
        private const float StarFootY = -113f / 256 * 1.875f * FormationArtScale;
        private const float StarDrive = .48f;
        private const float StarContact = StarDrive + (1-StarDrive)*11/16;
        private const float StarWidth = 320f/256;
        private void StarLanding(float age,float delta,float duration)
        {
            float hit=duration*StarContact;
            if (age < hit || age-delta >= hit) return;
            Vector2 origin=mortarMount.localPosition;
            for (int side=-1;side<=1;side+=2)
                PlayBattleEffect(mortarMuzzleSmoke,origin+new Vector2(side*StarFootX,StarFootY),
                    .34f,31f,new Vector2(side*.75f,.08f));
            PlayBattleSound(arrivalLockClips[MortarWeapon] ?? casingTick,ref nextDeploymentSound,.12f,.43f);
        }

        private float ApproachFraction(int weapon) =>
            weapon == PrecisionCannon ? CrawlerTravelFraction :
            weapon == MortarWeapon && starFrames != null ? StarDrive : DockApproachFraction;

        private void PrepareStarCrawler()
        {
            Texture2D[] art = Resources.LoadAll<Texture2D>("DefenseArena/StarCrawler");
            if (art.Length != 39) return;
            System.Array.Sort(art,(a,b)=>string.CompareOrdinal(a.name,b.name));
            starFrames = new Sprite[art.Length];
            for (int i=0;i<art.Length;i++)
                starFrames[i] = Sprite.Create(art[i],new Rect(0,0,art[i].width,art[i].height),
                    Vector2.one*.5f,128,0,SpriteMeshType.FullRect);
            mortarAimFrames = new Sprite[15];
            System.Array.Copy(starFrames,mortarAimFrames,15);
            starShadow = Shape("Star contact",circle,Vector2.zero,new Vector2(.94f,.19f),
                new Color(.03f,.07f,.16f,.48f),1).transform;
            starShadow.SetParent(mortarMount,false);
            starShadow.localPosition = Vector3.down*.455f;
            for(int i=0;i<2;i++)
            {
                var shade=Shape("Star pad shadow",circle,Vector2.zero,new Vector2(.22f,.083f),
                    new Color(.03f,.07f,.16f,.5f),1).transform;
                shade.SetParent(mortarMount,false);
                shade.localPosition=new Vector3((i*2-1)*StarFootX,StarFootY,0);
                starFootShadows[i]=shade;
            }
        }

        // Projection of the top ring in the generator's 256px camera.
        private static Vector2 StarTip(int pose)
        {
            float yaw=(7-pose)*Mathf.PI/28;
            const float radius = 115*.84f*.63f-5;
            float y=192-.835f*(93+115*.84f*.7766f)-.55f*radius*Mathf.Cos(yaw);
            return new Vector2(.5f+radius*Mathf.Sin(yaw)/320,1-y/256);
        }

        private void SyncStarCrawler()
        {
            if (starFrames == null || !mortarMount.gameObject.activeSelf) return;
            float progress=1;
            float distance=weaponDeploymentOffset;
            if (IsDeploying(MortarWeapon)) progress=weaponDeploymentAge/WeaponDeploymentTime;
            else if (selectedWeapon != MortarWeapon)
            {
                int slot=System.Array.IndexOf(supportWeapons,MortarWeapon);
                if (slot>=0 && supportArrival[slot]>=0)
                {
                    progress=supportArrival[slot]/SupportArrivalTime;
                    distance=mortarMount.localPosition.y-SupportY;
                }
            }
            int frame=mortarAimFrameIndex;
            if (progress<StarDrive)
            {
                const float pitch=(288+44*Mathf.PI)/32/256*1.875f*FormationArtScale;
                frame=15+Mathf.FloorToInt(Mathf.Repeat(distance/pitch,1)*8)%8;
            }
            else if (progress<1)
            {
                float extension=Mathf.InverseLerp(StarDrive,1,progress);
                frame=22+Mathf.Clamp(Mathf.FloorToInt(extension*16),0,15);
                if (frame==22) frame=15;
            }
            float contact=Mathf.SmoothStep(0,1,Mathf.InverseLerp(StarDrive+(1-StarDrive)*.5f,StarContact,progress));
            foreach(var shade in starFootShadows)
                shade.localScale=new Vector3(.22f*contact,.083f*contact,1);
            mortarCarriageArt.sprite=starFrames[frame];
        }
    }
}
