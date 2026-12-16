using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Both cameras render the same rig. Each has its own ground projection.
        sealed class BramRoute
        {
            public readonly Texture2D[] pages = new Texture2D[5];
            public AtlasCrop[] crops;
            public float[] track;
            public readonly Texture2D[] departure = new Texture2D[1];
            public AtlasCrop[] exitCrops;
            public BramRoute(string name)
            {
                LoadCraftPages(pages, name);
                var data = Resources.Load<TextAsset>("MiniGarden/" + name + "Track");
                if (!data || data.bytes.Length != 180 * 9 * sizeof(float) ||
                    !LoadLayout(name, pages, 36, 320, 180, out crops))
                {
                    Debug.LogError("Missing or invalid delivery animation " + name);
                    return;
                }
                track = new float[180 * 9];
                System.Buffer.BlockCopy(data.bytes, 0, track, 0, track.Length * sizeof(float));
                LoadCraftPages(departure, name + "Depart");
                if (!LoadLayout(name + "Depart", departure, 45, 320, 180, out exitCrops))
                    Debug.LogError("Missing porter departure " + name);
                else DoublePixels(exitCrops);
                DoublePixels(crops);
            }

            static void DoublePixels(AtlasCrop[] crops)
            {
                // Crops are at half resolution. Track, step length and pivots all use 640x360.
                for (int i = 0; i < crops.Length; i++)
                {
                    Rect r = crops[i].pixels;
                    crops[i].pixels = new Rect(r.position * 2, r.size * 2);
                }
            }
        }

        BramRoute millRoute, trainingRoute;
        readonly Texture2D[] ledgerPage = new Texture2D[1];
        AtlasCrop[] ledgerCrops;
        AudioClip bramLift, bramStep, bramSet;
        long soundingDispatch;
        int previousFreightTick = -1, lastFreightPaint = -1;

        void DrawLedgerClerk(int frame, float centre, float foot, float scale)
        {
            if (!ledgerPage[0])
            {
                LoadCraftPages(ledgerPage, "BramLedger");
                if (!LoadLayout("BramLedger", ledgerPage, 30, 640, 360, out ledgerCrops))
                    Debug.LogError("Missing or invalid warehouse ledger");
            }
            if (ledgerCrops == null) return;
            var crop = ledgerCrops[frame];
            Rect r = crop.pixels, uv = crop.uv;
            float x = centre + scale * 221.665f, y = foot - scale * 283.16f;
            GroundOval(GardenRect(centre - 48*scale, foot - 9*scale, 94*scale, 24*scale), .22f * GUI.color.a);
            GroundOval(GardenRect(centre - 34*scale, foot - 11*scale, 42*scale, 12*scale), .36f * GUI.color.a);
            GroundOval(GardenRect(centre - 6*scale, foot + 2*scale, 43*scale, 12*scale), .41f * GUI.color.a);
            GUI.DrawTextureWithTexCoords(GardenRect(x - scale*r.xMax, y + scale*r.y,
                scale*r.width, scale*r.height), ledgerPage[0], new Rect(uv.xMax,uv.y,-uv.width,uv.height));
        }

        bool WarehouseClerkPresent => !dockActive || DockSecondsLeft() == 0;

        void DrawWarehouseBram()
        {
            if (craftRoomActive) StopCraftLoop();
            long now = BaseNow;
            bool carrying = !WarehouseClerkPresent;
            for (int row = 0; row < 2; row++)
            {
                BaseSite site = row == 0 ? BaseSite.Salvage : BaseSite.Training;
                var run = ProductionAt(site, now);
                // The economy still owns the goods at source until collection.
                // Don't also display the moving consignment on the shelf.
                int stored = run.Stock - (carrying && dockSource == site ? GetBaseSite(site).shipment : 0);
                int slots = run.Capacity > 0 ? Mathf.CeilToInt(6f * stored / run.Capacity) : 0;
                for (int i = 0; i < slots; i++)
                    RoomIcon(new Rect(110 + i*33, 69 + row*60, 32, 38), row);
            }
            // There is one porter. While he is visible on the road he cannot
            // already be behind the counter inspecting the same consignment.
            if (carrying) return;
            var old = GUI.color;
            if (dockActive)
            {
                // Only reveal the incoming goods at the actual UTC deadline.
                float reveal = Mathf.SmoothStep(0, 1, (FreightTime() - TruckClearAt) / .22f);
                GUI.color = new Color(old.r, old.g, old.b, old.a * reveal);
                GroundOval(new Rect(143, 252, 149, 19), .33f * reveal);
                RoomIcon(new Rect(151, 177, 127, 94), 3);
                // The shelf shows capacity. The tag shows the exact consignment
                // instead of adding more loose items on top of the shelf count.
                Rect ticket = new Rect(179, 212, 71, 37);
                GardenBox(ticket, Bark, 7);
                GardenBox(new Rect(181,214,67,33), new Color32(255,234,180,255), 6);
                RoomIcon(new Rect(184,217,26,27), dockSource == BaseSite.Salvage ? 0 : 1);
                RoomLabel(new Rect(210,214,35,32), GetBaseSite(dockSource).shipment.ToString(), homeWeaponStatusStyle);
            }
            DrawLedgerClerk(WarehouseLedgerFrame, 646, 438, 1.24f);
            GUI.color = old;
        }

        void DrawWarehouseTransfer()
        {
            if (!WarehouseReceiptVisible || Event.current.type != EventType.Repaint) return;
            float t = (float)(GardenClock - receiptStarted) / .64f;
            if (t < 0 || t >= 1) return;
            int index = receiptSource == BaseSite.Salvage ? 0 : 1;
            // The credited resource travels from its tag to the corresponding
            // balance. This is purely visual and can be interrupted at any time.
            float u = Mathf.SmoothStep(0,1,t);
            var pos = Vector2.Lerp(new Vector2(214,234), new Vector2(66 + 150*index,395),u);
            pos.x -= 35 * Mathf.Sin(t * Mathf.PI);
            float half = 14 + 7 * Mathf.Sin(t * Mathf.PI);
            RoomIcon(new Rect(pos.x-half,pos.y-half,2*half,2*half), index);
        }

        // The sound follows contacts in the animation, including its extra
        // strides. Never catch up missed sounds after a room visit or resume.
        void FreightFoley(int tick, int repeats)
        {
            if (!bramLift)
            {
                bramLift = Resources.Load<AudioClip>("MiniGarden/BramLift");
                bramStep = Resources.Load<AudioClip>("MiniGarden/BramStep");
                bramSet = Resources.Load<AudioClip>("MiniGarden/BramSet");
                AudioReady(bramLift);
                AudioReady(bramStep);
                AudioReady(bramSet);
            }
            long dispatch = GetBaseSite(dockSource).dockStartedMs;
            int prev = previousFreightTick;
            bool continuous = dispatch == soundingDispatch && Time.frameCount - lastFreightPaint <= 1 &&
                              tick > prev && tick - prev < 15;
            soundingDispatch = dispatch;
            previousFreightTick = tick;
            lastFreightPaint = Time.frameCount;
            if (!continuous || !uiAudio || AudioListener.pause) return;
            void Contact(int at, AudioClip clip, float volume)
            {
                if (prev < at && tick >= at && AudioReady(clip)) uiAudio.PlayOneShot(clip, volume);
            }
            Contact(33, bramLift, .35f);
            int step = 69 + Mathf.Max(0, (tick - 69) / 15) * 15;
            if (step <= 129 + repeats*30) Contact(step, bramStep, .15f);
            Contact(142 + repeats*30, bramSet, .25f);
        }

        const float BramDrop = 6.6f;
        double porterSignedAt = -100;
        float signedDeliveryTime;
        float porterTime;

        // Capture the transport clock before the ledger clears its UTC timestamp.
        void FinishPorterDelivery()
        {
            signedDeliveryTime = FreightTime();
            porterSignedAt = GardenClock;
        }

        void BeginPorterPaint()
        {
            porterTime = dockActive ? FreightTime() : signedDeliveryTime + (float)(GardenClock - porterSignedAt);
            // At this point he has cleared the warehouse and is behind the workshop.
            if (porterTime > BramDrop+2.75f && porterTime < BramDrop+10 && Occupied(BaseSite.Storage)>0)
                DrawFreightBram(true);
        }

        Texture2D bramDrawer;
        Material bramOpening;

        // Local sill centres picked on the three projected building facades.
        static Vector2 DrawerSill(int tier) => tier==1 ? new Vector2(255,858) :
            tier==2 ? new Vector2(262,851) : new Vector2(214,858);

        void ReceivingBay(float t,Vector2 sill,float travel)
        {
            if(!bramDrawer) bramDrawer=Resources.Load<Texture2D>("MiniGarden/BramDrawer");
            if(!bramDrawer) return;
            float open=Mathf.SmoothStep(0,1,(t-4.56f)/.32f)*(1-Mathf.SmoothStep(0,1,(t-TruckClearAt)/.4f));
            float extension=Mathf.SmoothStep(0,1,(t-4.9f)/.78f);
            int frame=Mathf.RoundToInt(open*7 + Mathf.Max(0,extension*63-travel*96)/3);
            GUI.DrawTextureWithTexCoords(GardenRect(sill.x-54,sill.y-66,176,160),bramDrawer,
                new Rect((frame%6)/6f,(5-frame/6)/6f,1f/6,1f/6));
        }

        void DrawFreightBram(bool behind=false)
        {
            float elapsed=porterTime;
            var sill=DrawerSill(Occupied(BaseSite.Storage));
            float since=elapsed-BramDrop;
            float travel=Mathf.SmoothStep(0,1,since/(TruckClearAt-BramDrop));
            if(!behind) ReceivingBay(elapsed,sill,travel);
            if(elapsed>=BramDrop+10 || (!behind && elapsed>BramDrop+2.75f)) return;
            bool leaf=dockSource==BaseSite.Training;
            int repeats=leaf ? 3 : 6;
            const float scale=.44f;
            var route=leaf ? (trainingRoute ??= new BramRoute("BramTrail")) : (millRoute ??= new BramRoute("Bram"));
            var track=route.track;
            if(track==null) return;
            int total=180+repeats*30;
            int tick=Mathf.Min(total-1,(int)(elapsed*total/BramDrop));
            if(tick<total-1) FreightFoley(tick,repeats);
            int loops=Mathf.Clamp((tick-76)/30,0,repeats);
            int frame=tick-loops*30, k=frame*9;
            float sx=leaf?scale:-scale;
            float x=leaf ? 376.5f-scale*(387.2333f+loops*48.93474f)
                         : 530+scale*(221.665f-loops*71.5717f);
            float y=leaf ? 984-scale*(334.716f+loops*28.581f)
                         : 904-scale*(track[k+1]+track[k+4])*.5f;
            float approach=Mathf.SmoothStep(0,1,(tick-50f)/(total-116f));
            x+=(sill.x+46-249)*approach;
            y+=(sill.y+36-909)*approach;
            // Crop the projected cargo against the left jamb and the actual sloping lintel.
            // UV signs differ between the two source cameras.
            void ThroughDoor(Texture2D page,Rect uv,float left,float top,float width,float height)
            {
                if(!bramOpening)
                {
                    var shader=Resources.Load<Shader>("MiniGarden/BramOpening");
                    if(shader && shader.isSupported) bramOpening=new Material(shader);
                }
                if(bramOpening)
                {
                    bramOpening.SetVector(RoomPartRect,new Vector4(left-sill.x,top-sill.y,width,height));
                    bramOpening.SetVector(RoomAtlasRect,new Vector4(uv.x,uv.y,uv.width,uv.height));
                    Graphics.DrawTexture(GardenRect(left,top,width,height),page,uv,0,0,0,0,bramOpening);
                }
                else
                {
                    float clipX=Mathf.Max(0,sill.x-34-left),clipY=Mathf.Max(0,sill.y-35-top);
                    if(clipX>=width || clipY>=height) return;
                    uv.xMin+=uv.width*clipX/width;
                    uv.height*=1-clipY/height;
                    GUI.DrawTextureWithTexCoords(GardenRect(left+clipX,top+clipY,width-clipX,height-clipY),page,uv);
                }
            }
            void Sprite(AtlasCrop crop,Texture2D page,float dx,float dy,bool cargo=false)
            {
                Rect r=crop.pixels, uv=crop.uv;
                if(!leaf) uv=new Rect(uv.xMax,uv.y,-uv.width,uv.height);
                float top=y+scale*r.y+dy, h=scale*r.height;
                float left=x+sx*(leaf?r.x:r.xMax)+dx;
                if(cargo) ThroughDoor(page,uv,left,top,scale*r.width,h);
                else GUI.DrawTextureWithTexCoords(GardenRect(left,top,scale*r.width,h),page,uv);
            }
            bool released=since>=0 && route.exitCrops!=null;
            float slide=-96*travel;
            float belt=.87f*slide;
            float walk=released?Mathf.Max(0,since-1):0;
            // Step clear of the moving platform as each pivot foot lifts.
            float aside=.5f*(Mathf.SmoothStep(0,1,(since-.16f)/.21f)+Mathf.SmoothStep(0,1,(since-.39f)/.2f));
            float dx=walk*(leaf?78:81)+aside*13,dy=-walk*(leaf?18:14)+aside*(leaf?11:4);
            for(int i=k;i<=k+6;i+=3)
            {
                bool box=i==k+6;
                if(box && travel>=.6f) continue;
                float lift=track[i+2]-(box?-.032f:.28f);
                float w=box?100:39,h=box?24:14;
                GroundOval(GardenRect(x+sx*track[i]-scale*w*.5f+(box?slide:dx),
                    y+scale*(track[i+1]-h*.5f)+(box?belt:dy),scale*w,scale*h),
                    .34f*Mathf.Clamp01(1-lift*(box?.9f:4f)));
            }
            if(!released) Sprite(route.crops[frame],route.pages[frame/36],0,0);
            else if(travel<1) Sprite(route.exitCrops[44],route.departure[0],slide,belt,true);
            float tagX=x+sx*(track[k+6]+(leaf?-40:27))+slide;
            float tagY=y+scale*(track[k+7]-(leaf?4:23)-(leaf?56.7f:59.6f)*track[k+8])+belt;
            float size=scale*(leaf?22:28);
            if(released && travel<1)
            {
                Rect icon=RoomIcons[leaf?1:0];
                ThroughDoor(roomKit,new Rect(icon.x/1254,1-icon.yMax/1254,icon.width/1254,icon.height/1254),
                    tagX-size*.5f,tagY-size*.5f,size,size);
            }
            else if(!released)
                RoomIcon(GardenRect(tagX-size*.5f,tagY-size*.5f,size,size),leaf?1:0);
            if(released)
            {
                int pose=since<1?(int)(since*24):24+(int)(walk*34)%20;
                Sprite(route.exitCrops[pose],route.departure[0],dx,dy);
            }
        }
    }
}
