using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // One painter-ordered mesh shared by all boars. Rigid islands can overlap
        // without dragging neighbouring pixels (notably the snout and tusks).
        private Mesh boarMesh;
        private const int BoarChest = 0, BoarHead = 1, BoarCrest = 2, BoarLegs = 3;
        private readonly Vector4[] boarJoints = new Vector4[19];
        private static readonly int BoarJointsId = Shader.PropertyToID("_BoarJoints");

        private static Mesh CreateBoarMesh()
        {
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var joints = new List<Vector2>();
            var faces = new List<int>();
            // Source pixels in the unscaled Trio sheet, Y down. Coordinates here
            // are local to each pivot, before the pose is applied.
            void Point(float x, float y, int joint, Vector2 source)
            {
                pos.Add(new Vector3(x,y,0));
                uv.Add(new Vector2((source.x-779)/613f,(704-source.y)/680f));
                joints.Add(new Vector2(joint,0));
            }
            void Oval(int joint, float x, float y, float w, float h, Vector2 sample, int steps=16)
            {
                int first=pos.Count;
                for(int i=0;i<steps;i++)
                {
                    float a=i*(2*Mathf.PI/steps);
                    Point(x+w*Mathf.Cos(a),y+h*Mathf.Sin(a),joint,sample);
                    if(i<2) continue;
                    faces.Add(first); faces.Add(first+i-1); faces.Add(first+i);
                }
            }
            void Patch(int joint, float cx, float cy, float scale, bool mirror, params (int y,int l,int r)[] rows)
            {
                int first=pos.Count;
                foreach(var (y,l,r) in rows)
                {
                    int i=pos.Count;
                    float xScale=mirror ? -scale : scale;
                    Point((l-cx)*xScale,(y-cy)*scale,joint,new Vector2(l,y));
                    Point((r-cx)*xScale,(y-cy)*scale,joint,new Vector2(r,y));
                    if(i==first) continue;
                    faces.Add(i-2);faces.Add(i-1);faces.Add(i);
                    faces.Add(i);faces.Add(i-1);faces.Add(i+1);
                }
            }

            // Sample flat swatches inside the original ink, hide and sunlit fur.
            Vector2 ink=new Vector2(1005,439), rust=new Vector2(1292,510);
            Vector2 shade=new Vector2(935,490), coat=new Vector2(907,475), light=new Vector2(940,589);
            void Leg(int index)
            {
                bool rear=index>=2;
                int upper=BoarLegs+index*3, shin=upper+1, hoof=upper+2;
                float k=rear?.78f:1f;
                // Hide the joint boundary inside the fur. The elbow overlaps the
                // radius even at maximum extension, with a single outer contour.
                Oval(upper,0,0,93*k,146*k,ink);
                Oval(upper,0,-2,86*k,137*k,rear?rust:shade);
                Oval(upper,-6,-11,77*k,125*k,rear?shade:coat);
                Oval(upper,-47*k,-27*k,14*k,28*k,rear?coat:new Vector2(905,214));
                Oval(shin,0,0,69*k,122*k,ink);
                Oval(shin,0,-2,61*k,116*k,shade);
                Oval(shin,-5,10,55*k,94*k,rear?coat:light);
                Oval(shin,0,-55*k,46*k,43*k,rear?shade:coat);
                if (!rear)
                {
                    // Painted cuff follows the lower leg and never crosses the tusk.
                    Patch(shin,925,559,1,index==1,
                        (509,899,929),(521,880,939),(548,875,948),
                        (566,880,968),(593,883,974),(619,880,981));
                }
                Patch(hoof,933,642,k,index%2==1,
                    (589,901,968),(605,872,987),(630,852,1011),(702,851,1011));
            }
            // Shadows are behind every painted part. The vertex stage fades
            // these four islands with the foot's flight phase.
            for(int k=0;k<4;k++) Oval(15+k,0,0,k<2?76:60,k<2?27:21,ink);
            Leg(2); Leg(3);
            Oval(BoarChest,0,0,245,222,ink,24);
            Oval(BoarChest,0,-2,235,213,rust,24);
            Oval(BoarChest,-4,-22,228,191,shade,24);
            Oval(BoarChest,-12,-42,216,168,coat,24);
            Oval(BoarChest,-45,-58,172,143,light,24);
            Leg(0); Leg(1);
            // A single rigid mask for eyes, both ears, muzzle, cheeks and tusks.
            Oval(BoarHead,0,-35,185,139,coat,24);
            Oval(BoarHead,0,69,148,88,ink,24);
            Patch(BoarHead,1096,422,1,false,
                (239,923,1264),(250,918,1268),(294,914,1272),(330,920,1269),
                (364,949,1238),(401,942,1249),(439,953,1246),(459,941,1255),
                (491,934,1264),(523,939,1258),(551,952,1239),(571,976,1213),
                (579,998,1181),(614,1037,1164));
            Patch(BoarCrest,1101,379,1,false,
                (35,1062,1119),(74,1058,1143),(80,1017,1150),(96,1013,1172),
                (101,979,1175),(136,974,1192),(150,992,1210),(178,1018,1212),
                (184,993,1210),(210,1007,1201),(214,986,1220),(243,1000,1210),
                (278,1027,1191),(304,1044,1174),(344,1070,1136),(385,1102,1103));
            var mesh=new Mesh { name="Bristleback articulated cutouts" };
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetUVs(1,joints);
            mesh.SetTriangles(faces,0);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(1.8f,2.1f,.1f));
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Pixel-space rigid transforms, packed as translation and complex rotation.
        private void BoarJoint(int joint,float x,float y,float radians)
        {
            boarJoints[joint]=new Vector4(x,y,Mathf.Cos(radians),Mathf.Sin(radians));
        }

        private void PoseBoar(Enemy enemy)
        {
            float beat=enemy.StrideAngle;
            float walk=enemy.StrideWeight;
            float action=enemy.MotionAction;
            float prep=Mathf.SmoothStep(0,1,action)*(1-Mathf.SmoothStep(0,1,action-1));
            float push=Mathf.SmoothStep(0,1,action-1);
            float release=Mathf.Clamp01(action-2);
            float hit=push*(1-Mathf.SmoothStep(0,1,release*1.48f));
            float rebound=Mathf.Sin(release*Mathf.PI*2)*Mathf.Sin(release*Mathf.PI);
            float shock=Mathf.Clamp01(enemy.HitReactionTime/HitReactionDuration);
            float flinch=shock*(2.25f*shock-1.25f);
            float sway=Mathf.Sin(beat-.68f)*walk;
            float bob=Mathf.Cos(2*beat-.7f)*walk;
            float breath=Mathf.Sin(enemy.ArtAge*4.4f)*(1-walk);
            float chestX=16*sway;
            float chestY=322+14*bob-33*prep+66*hit-23*flinch;
            BoarJoint(BoarChest,chestX,chestY,.036f*sway);

            // Offset each diagonal pair slightly so the haunch drives first.
            for(int i=0;i<4;i++)
            {
                float side=i%2==0?-1:1;
                bool rear=i>=2;
                float phase=Mathf.Repeat(beat/(2*Mathf.PI)+(i==1||i==2 ? .5f : 0)+(rear?.07f:0),1);
                const float stance=.36f;
                float u=Mathf.Clamp01((phase-stance)/(1-stance));
                float lift=Mathf.Sin(u*Mathf.PI);
                // Linear counter-travel during stance cancels forward movement in world space.
                float roll=(.5f*stance-phase+u*u*(3-2*u))*(680*.67f/1.06f);
                float x=side*((rear?209:161)+walk*lift*11+(rear?9:16)*prep);
                float y=(rear?448:624)+walk*(roll-12*lift)+(rear?-16:9)*hit;
                float rootX=chestX+side*(rear?166:153);
                float rootY=chestY+(rear?-120:27);
                // Foreshortening is absorbed by overlapping the upper and lower
                // segments at the elbow. Hooves and head never change shape.
                float elbowX=(x+rootX)*.5f+side*(18+lift*walk*25);
                float elbowY=Mathf.Lerp(rootY,y,.51f)-lift*walk*17;
                int upper=BoarLegs+i*3;
                BoarJoint(upper,(rootX+elbowX)*.5f,(rootY+elbowY)*.5f,
                    Mathf.Atan2(rootX-elbowX,Mathf.Max(50,elbowY-rootY)));
                // The cuff sockets into the hoof even when the elbow folds.
                // At maximum flexion project the bend in depth rather than
                // swinging the proximal end outside the shoulder contour.
                float angle=Mathf.Clamp(Mathf.Atan2(elbowX-x,Mathf.Max(65,y-elbowY)),-.245f,.245f);
                float socket=rear?72:94;
                BoarJoint(upper+1,x+socket*Mathf.Sin(angle),y-socket*Mathf.Cos(angle),angle);
                boarJoints[15+i]=new Vector4(x+9,y+(rear?28:40),.48f*(1-lift*walk),0);
                BoarJoint(upper+2,x,y,side*(.055f+.19f*lift*walk));
            }
            float turn=.058f*Mathf.Sin(beat-1.13f)*walk-.045f*prep+.032f*hit;
            float headX=9*Mathf.Sin(beat-1.0f)*walk+flinch*enemy.HitDisplacement.normalized.x*24;
            float headY=429+13*Mathf.Cos(2*beat-1.25f)*walk+3*breath-48*prep+130*hit-33*rebound-41*flinch;
            BoarJoint(BoarHead,headX,headY,turn);
            BoarJoint(BoarCrest,headX+5+43*Mathf.Sin(turn),headY-43,
                turn+.045f*walk*Mathf.Sin(beat-1.86f)+.065f*rebound);
            hordeMotionProperties.SetVectorArray(BoarJointsId,boarJoints);
        }
    }
}
