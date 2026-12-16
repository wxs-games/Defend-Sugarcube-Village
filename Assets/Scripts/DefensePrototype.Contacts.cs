using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // One dynamic mesh for every contact on screen. No particle objects or gameplay RNG.
        private enum ContactKind { Strike, Heavy, Frost, Pierce, Splash, Break, Burst, IceBurst, Link }
        private static readonly Color HotFront = new Color32(236,137,68,255);
        private static readonly Color FrostFront = new Color32(77,212,255,255);
        private static readonly Color StormFront = new Color32(122,125,255,255);
        private struct Contact
        {
            public Vector2 Point, Axis;
            public float Age, Radius, Seed;
            public ContactKind Kind;
            public Color Tint;
        }
        private const int MaxContacts = 48;
        private readonly Contact[] contacts = new Contact[MaxContacts];
        private int contactCount, contactSequence;
        private float contactTail;
        private Mesh contactMesh;
        private Material contactMaterial;
        private bool contactUnsupported;
        private readonly List<Vector3> contactVertices = new List<Vector3>(4096);
        private readonly List<Vector3> contactUv = new List<Vector3>(4096);
        private readonly List<Color32> contactColors = new List<Color32>(4096);
        private readonly List<int> contactIndices = new List<int>(6144);

        private bool ContactAt(Vector2 p, Vector2 axis, float radius, ContactKind kind, Color tint, float tail = 0)
        {
            if (contactUnsupported) return false;
            if (!contactMesh)
            {
                var shader = Resources.Load<Shader>("DefenseArena/ContactInk");
                if (!shader || !shader.isSupported) { contactUnsupported = true; return false; }
                var root = new GameObject("Contact strokes");
                root.transform.SetParent(transform, false);
                contactMesh = new Mesh { name = "Contact strokes" };
                contactMesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh = contactMesh;
                var renderer = root.AddComponent<MeshRenderer>();
                contactMaterial = new Material(shader);
                renderer.sharedMaterial = contactMaterial;
                renderer.sortingOrder = 7;
            }
            contactTail = Mathf.Max(contactTail,tail);
            if (p.y > PortraitCameraSize + radius) return true;
            int index = contactCount;
            if (index == MaxContacts)
            {
                // A crowded pack can shed many chips at once. Preserve the direct contacts.
                if (kind == ContactKind.Break) return true;
                index = 0;
                for (int j=1;j<contactCount;j++)
                    if (contacts[j].Kind==ContactKind.Break || contacts[j].Age>contacts[index].Age) index=j;
            }
            else contactCount++;
            contacts[index] = new Contact {
                Point = p, Axis = axis.sqrMagnitude > .0001f ? axis.normalized : Vector2.up,
                Radius = radius, Kind = kind, Tint = tint, Seed = (++contactSequence & 255) * 2.399963f
            };
            return true;
        }

        private void ClearContacts()
        {
            contactCount = contactSequence = 0;
            contactTail = 0;
            if (contactMesh) contactMesh.Clear();
        }

        private void ReleaseContacts()
        {
            if (contactMaterial) Destroy(contactMaterial);
            if (contactMesh) Destroy(contactMesh);
        }

        private void AdvanceContacts(float delta)
        {
            contactTail = Mathf.Max(0, contactTail - delta);
            for (int i=contactCount-1;i>=0;i--)
            {
                contacts[i].Age += delta;
                float lifetime = contacts[i].Kind is ContactKind.Burst or ContactKind.IceBurst ? .52f : .34f;
                if (contacts[i].Age >= lifetime) contacts[i] = contacts[--contactCount];
            }
        }

        private void ContactMark(int shape, Vector2 p, Vector2 x, float width, float height, Color tint, float alpha)
        {
            if (alpha < .018f || width < .003f || height < .003f) return;
            var y = new Vector2(-x.y,x.x) * height;
            x *= width;
            int n = contactVertices.Count;
            contactVertices.Add(p-x-y); contactVertices.Add(p+x-y);
            contactVertices.Add(p+x+y); contactVertices.Add(p-x+y);
            contactUv.Add(new Vector3(-1,-1,shape)); contactUv.Add(new Vector3(1,-1,shape));
            contactUv.Add(new Vector3(1,1,shape)); contactUv.Add(new Vector3(-1,1,shape));
            tint.a *= Mathf.Clamp01(alpha);
            Color32 color = tint;
            for (int j=0;j<4;j++) contactColors.Add(color);
            contactIndices.Add(n); contactIndices.Add(n+1); contactIndices.Add(n+2);
            contactIndices.Add(n); contactIndices.Add(n+2); contactIndices.Add(n+3);
        }

        private void DrawContacts()
        {
            if (!contactMesh || state == RunState.Paused) return;
            if (contactCount == 0 || (state != RunState.Fighting && state != RunState.Choosing))
            {
                if (contactMesh.vertexCount != 0) contactMesh.Clear();
                return;
            }
            contactVertices.Clear(); contactUv.Clear(); contactColors.Clear(); contactIndices.Clear();
            // Keep fragments behind the centre strokes, even on simultaneous kills.
            for (int j=0;j<contactCount;j++)
                if (contacts[j].Kind == ContactKind.Break || contacts[j].Kind == ContactKind.Splash)
                    DrawContact(contacts[j]);
            for (int j=0;j<contactCount;j++)
                if (contacts[j].Kind != ContactKind.Break && contacts[j].Kind != ContactKind.Splash)
                    DrawContact(contacts[j]);
            contactMesh.Clear();
            contactMesh.SetVertices(contactVertices);
            contactMesh.SetUVs(0,contactUv);
            contactMesh.SetColors(contactColors);
            contactMesh.SetTriangles(contactIndices,0);
        }

        // Three timescales: a sharp pressure kick, fast streaks and slower falling debris.
        private void DrawBurst(Contact hit, bool small)
        {
            float t = hit.Age / (small ? .265f : .52f);
            if (t >= 1f) return;
            Vector2 p = hit.Point;
            float r = hit.Radius, seed = hit.Seed;
            bool ice = hit.Kind == ContactKind.IceBurst;
            Color color = hit.Tint;
            Color light = Color.Lerp(color,Color.white,.72f);
            Color shadow = Color.Lerp(new Color32(63,54,67,255),color,ice ? .39f : .17f);
            float pop = 1-Mathf.SmoothStep(0,1,t*3.1f);
            if (!small)
            {
                for (int j=0;j<11;j++)
                {
                    float angle = seed+j*2.39996f;
                    Vector2 ray = Polar(angle);
                    float u = 1-(1-t)*(1-t);
                    float turbulence = Mathf.Sin(angle*angle*.027f+1.4f*j);
                    float size = (.068f+.095f*u)*r*(1+.35f*turbulence);
                    var site = p+ray*(.12f+(.45f+.22f*turbulence)*u)*r+Vector2.up*(.11f*t*r);
                    ContactMark(4,site,Polar(angle+.4f*t),size*1.42f,size,shadow,(1-pop)*(1-t*t)*.82f);
                    if (pop>0)
                    {
                        float len = r*(.17f+.085f*Mathf.Sin(4.31f*angle));
                        float offset = .19f+.41f*(1-pop);
                        ContactMark(ice ? 1 : 5,p+ray*r*offset,ray,len,.064f*r*pop,color,pop);
                        ContactMark(0,p+ray*r*offset,ray,len*1.27f,.025f*r*pop,light,pop);
                    }
                }
                ContactMark(3,p,Vector2.right,.36f*r,.32f*r,color,.58f*pop);
            }
            int count = small ? 16 : 64;
            for(int i=0;i<count;i++)
            {
                float key = seed+i*2.39996f;
                float noise = Mathf.Repeat(Mathf.Sin(key*3.46f)*871.41f,1);
                float delay = .135f*noise;
                bool fast = (i&1)==0;
                float u = (t-delay)/(fast ? .34f+.21f*noise : .62f+.23f*noise);
                if(u<0 || u>=1) continue;
                float life = 1-u*u;
                float v = u*(2-u);
                Vector2 ray = Polar(key+.21f*Mathf.Cos(key*3.62f));
                float span = (.42f+.57f*Mathf.Repeat(noise*17.31f,1))*r;
                float drop = fast ? .09f : .39f;
                Vector2 tip = p + ray*(.075f*r+span*v) + Vector2.up*(drop*r*u*(.72f-u));
                float width = Mathf.Max(.012f,r*(.012f+.014f*noise));
                if(fast)
                {
                    float length = (.075f+.13f*noise)*r*(1-u);
                    ContactMark(0,tip-ray*length*.62f,ray,length,width*life,color,life);
                    ContactMark(0,tip,ray,width*1.55f,width*.76f,light,life);
                }
                else
                {
                    float size = width*(1.25f+noise);
                    Vector2 turn = Polar(key+u*(ice ? 1.4f : 6.2f));
                    ContactMark(1,tip,turn,size*(ice ? 1.9f : 1.3f),width*.92f,
                        Color.Lerp(light,color,v),life);
                    if(!small && i%4==1)
                        ContactMark(3,tip,ray,size*2.4f,size*1.8f,color,.37f*life);
                }
            }
        }

        private void ArcStroke(Vector2 a, Vector2 b, float w, Color tint, float alpha)
        {
            Vector2 delta = b-a;
            float length = delta.magnitude;
            if(length<.002f) return;
            ContactMark(6,(a+b)*.5f,delta/length,length*.52f+w*.11f,w,tint,alpha);
        }

        private void DrawLink(Contact hit)
        {
            float t = hit.Age/.34f;
            Vector2 axis = hit.Axis, side = Vector2.Perpendicular(axis);
            float distance = hit.Radius;
            int count = Mathf.Clamp(Mathf.CeilToInt(distance*7),6,26);
            float jitter = Mathf.Floor(t*6)*3.341f;
            float glow = (1-Mathf.SmoothStep(0,1,t))*(.64f+.36f*Mathf.Cos(t*14));
            float envelope = Mathf.Min(.18f,distance*.14f);
            float width = distance>2.8f ? .144f : .095f;
            Vector2 last = hit.Point;
            // Stable large bends and a quick secondary flicker. Both ends stay on the hit points.
            for (int i=1;i<=count;i++)
            {
                float u = i/(float)count;
                float seed = hit.Seed+i*2.41f;
                float angle = Mathf.Sin(1.74f*u*6.28f+hit.Seed);
                float kink = Mathf.Repeat(Mathf.Sin(seed*.71f)*417.13f,1)-.5f;
                float bend = .79f*angle+1.15f*kink+.37f*Mathf.Cos(seed+jitter);
                float taper = Mathf.Min(1,Mathf.Min(u,1-u)*7);
                Vector2 knot = hit.Point+axis*(distance*u)+side*(envelope*bend*taper);
                ArcStroke(last,knot,width*(1-.32f*u),hit.Tint,glow);
                if(i%5==2 && i<count-1)
                {
                    float sign = bend>0 ? 1 : -1;
                    Vector2 fork = knot+(axis*.52f+side*sign)*envelope;
                    Vector2 elbow = fork+(axis*.63f-side*sign*.22f)*envelope;
                    ArcStroke(knot,fork,width*.53f,hit.Tint,glow*.89f);
                    ArcStroke(fork,elbow,width*.39f,hit.Tint,glow*.76f);
                    ArcStroke(elbow,elbow+(axis+side*sign)*envelope,width*.27f,hit.Tint,glow*.57f);
                }
                last = knot;
            }
            float pop = Mathf.Clamp01(1-t*2.2f);
            ContactMark(3,last,axis,.33f,.31f,hit.Tint,pop*.68f);
            for (int i=0;i<11;i++)
            {
                Vector2 n=Polar(hit.Seed+i*2.39996f);
                float life=Mathf.Clamp01(1-t*(1.35f+.42f*n.y));
                float length=(.085f+.04f*n.x)*life;
                ContactMark(0,last+n*(.048f+(1-life*life)*(.31f+.16f*n.y)),n,
                    length,.025f*life,hit.Tint,life);
            }
        }

        private void DrawContact(Contact hit)
        {
            float a = hit.Age, seed = hit.Seed, r = hit.Radius;
            Vector2 p = hit.Point, dir = hit.Axis;
            float angle = Mathf.Atan2(dir.y,dir.x);
            Color tint = hit.Tint;
            if (hit.Kind == ContactKind.Link) { DrawLink(hit); return; }
            if (hit.Kind is ContactKind.Burst or ContactKind.IceBurst)
            {
                DrawBurst(hit, false);
                return;
            }
            float t = Mathf.Clamp01(a/.31f), fade = 1-t*t;
            float travel = t*(2-t);
            if (hit.Kind == ContactKind.Break)
            {
                for (int i=0;i<3;i++)
                {
                    float k = seed+i*2.32f;
                    Vector2 velocity = Polar(k) * (.31f+.14f*Mathf.Sin(k*3)) + dir*.38f;
                    Vector2 chip = p + r * (velocity*(.12f+travel) - Vector2.up*(.58f*t*t));
                    float h = r*(.097f-.012f*i)*fade;
                    ContactMark(1,chip,Polar(k+9*t),h,h*.59f,tint,fade);
                }
                return;
            }
            if (hit.Kind == ContactKind.Splash)
            {
                DrawBurst(hit, true);
                float u = Mathf.Clamp01(a/.17f);
                if (u >= 1) return;
                for (int i=0;i<2;i++)
                {
                    Vector2 n = Polar(angle+(i==0 ? 1.33f : -1.06f)+.24f*Mathf.Sin(seed));
                    float rad = r*(.18f+.72f*u*(2-u))*(i==0 ? .86f : 1f);
                    ContactMark(2,p+n*rad*.77f,new Vector2(n.y,-n.x),rad*(i==0?.38f:.57f),rad*.13f,tint,.44f*(1-u));
                }
                return;
            }

            bool frost = hit.Kind == ContactKind.Frost;
            bool pierce = hit.Kind == ContactKind.Pierce;
            bool heavy = hit.Kind == ContactKind.Heavy;
            float flash = Mathf.Clamp01(1-a/.125f);
            Color core = frost ? new Color32(211,255,255,255) : new Color32(255,224,164,255);
            if (pierce) core = new Color32(244,227,255,255);
            Color soot = frost ? new Color32(91,145,176,255) : new Color32(49,52,70,255);
            // Broken, cooling silhouettes behind the strike.
            for (int i=0;i<(heavy?5:3);i++)
            {
                float b = seed+i*2.4f;
                Vector2 n = Polar(b);
                float s = r*(.14f+.14f*travel)*(1+.34f*n.x);
                ContactMark(4,p+(n*(.065f+.21f*travel)+Vector2.up*.29f*t)*r,Polar(b+t),s,s*.8f,
                    soot,.48f*fade*(1-flash));
            }
            ContactMark(3,p,dir,r*.63f,r*.54f,tint,.46f*flash);
            float burst = Mathf.Clamp01(a/(heavy ? .18f : .145f));
            if (burst < 1)
            {
                // The impact fans forward, with one short reverse splinter.
                for (int i=0;i<5;i++)
                {
                    float b = seed*3.13f+i*2.71f;
                    float spread = i==4 ? 3.02f : (i-1.5f)*.69f;
                    Vector2 n = Polar(angle+spread*(pierce?.46f:1)+.22f*Mathf.Sin(b));
                    float reach = r*(i==4?.29f:.67f+.18f*Mathf.Cos(b))*(pierce?1.18f:1);
                    float l = reach*(.27f+.22f*burst)*(1-burst*burst);
                    float w = r*(heavy?.119f:.088f)*(1-burst);
                    Vector2 center = p+n*reach*(.25f+.55f*burst);
                    ContactMark(frost?1:5,center,n,l,w,tint,1-burst*burst);
                    ContactMark(0,center+n*l*.74f,n,l*.94f,w*.21f,core,1-burst);
                }
            }
            // Fast hot slivers break into separate, darker rotating shards.
            int count = heavy ? 17 : pierce ? 9 : 12;
            for (int i=0;i<count;i++)
            {
                float k = seed+i*2.39996f;
                float noise = .5f+.5f*Mathf.Sin(k*7.29f);
                float spread = (i%2==0 ? 1 : -1)*(.24f + 1.95f*i/count + .34f*noise);
                Vector2 n = Polar(angle+spread*(pierce ? .48f : 1));
                float u = Mathf.Clamp01(a/(.145f+.14f*noise));
                float reach = r*(.56f+.54f*noise);
                float dist = reach*(.13f+u*(2-u));
                Vector2 tip = p+n*dist-Vector2.up*(.22f*r*u*u);
                float length = reach*(.24f+.18f*noise)*(1-u);
                ContactMark(0,tip-n*length*.58f,n,length,r*(.021f+.026f*noise)*(1-u),tint,1-u*u);
                if (i%2==0 || frost)
                {
                    float w = (.031f+.045f*noise)*r*fade;
                    Vector2 axis = frost ? n : Polar(k+7.5f*t);
                    ContactMark(1,tip,axis,w*(frost?1.75f:1),w*(frost?.49f:.61f),tint,fade);
                }
            }
            if (flash <= 0) return;
            Vector2 across = Polar(angle+1.57f+.28f*Mathf.Sin(seed));
            float size = r*(.55f+.45f*flash);
            ContactMark(0,p+dir*.055f*r,dir,size*(pierce?.58f:.36f),size*.105f,tint,flash);
            ContactMark(0,p-across*r*.09f,across,size*.40f,size*.053f,core,flash);
            ContactMark(0,p+across*r*.095f,-across,size*.33f,size*.041f,core,flash);
            ContactMark(0,p,dir,size*.22f,size*.16f,core,flash);
            if (!frost && !pierce)
                ContactMark(7,p,Polar(angle+.52f+.18f*Mathf.Sin(seed)),size*.69f,size*.54f,
                    new Color32(255,154,38,255),Mathf.Min(1f,flash*1.6f));
        }
    }
}
