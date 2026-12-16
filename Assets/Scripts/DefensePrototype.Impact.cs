using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private float bossTitleAt = -10, resultTitleAt;
        private GUIStyle impactStyle;
        private static readonly string[] ImpactWords = { "战斗胜利", "战斗失败", "首领登场" };

        private void DrawImpactTitle(int kind, float age, float y)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (impactStyle == null)
            {
                impactStyle = new GUIStyle(GUIStyle.none) {
                    font = Resources.Load<Font>("GateImpact"), fontSize = 62,
                    alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow
                };
                impactStyle.normal.textColor = Color.white;
            }
            bool win = kind == 0, alert = kind == 2;
            float u = Mathf.Clamp01(age / .23f);
            float tail = alert ? Mathf.SmoothStep(0,1,(age-1.31f)/.34f) : 0;
            float alpha = Mathf.Clamp01(age*12)*(1-tail);
            float settle = Mathf.Max(0,age-.23f);
            float bounce = Mathf.Sin(31*settle)*Mathf.Exp(-10*settle);
            float move = (1-u)*(1-u);
            float size = 1 + (win ? -.65f : alert ? .32f : .18f)*move + .14f*bounce;
            Vector2 center = new Vector2(270+(alert ? -420*move+400*tail : 0),
                y+(win ? 24 : alert ? 0 : -52)*move + (kind==1 ? 13*bounce : 0));
            Matrix4x4 old = GUI.matrix;
            Color previous = GUI.contentColor;
            Vector3 pivot = new Vector3(center.x,center.y+(alert ? 0 : ContentTop),0);
            GUI.matrix = old * Matrix4x4.TRS(pivot*(1-size),Quaternion.identity,new Vector3(size,size,1));
            Color edge = new Color32(22,28,47,255);
            Color face = win ? new Color32(223,182,116,255) : new Color32(211,118,102,255);
            Color top = win ? new Color32(250,224,167,255) : new Color32(239,160,135,255);
            float span = Mathf.SmoothStep(0,1,age/.42f);
            if (alert)
                Fill(new Rect(center.x-222,center.y-40,444,84),WithOpacity(edge,.83f*alpha));
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 a=center+new Vector2(side*139,0);
                float length = 57*span;
                Fill(new Rect(a.x+(side<0?-length:0),a.y-1,length,2),WithOpacity(face,.55f*alpha));
                Fill(new Rect(a.x+(side<0?-12:0),a.y-2,12*span,4),WithOpacity(top,.8f*alpha));
                if(settle>0 && settle<.52f)
                    for(int j=0;j<5;j++){
                        float t=settle*1.9f;
                        Vector2 dir=new Vector2(side*(27+j*6),(j%2==0?1:-1)*(38+j*7));
                        Vector2 q=center+new Vector2(side*(61+j*9),0)+dir*t;
                        Fill(new Rect(q.x,q.y,4+5*(1-t),3),WithOpacity(top,alpha*.65f*(1-t)));
                    }
            }
            Rect r=new Rect(center.x-155,center.y-48,310,96);
            string words=ImpactWords[kind];
            GUI.contentColor=ImguiSwatch(WithOpacity(edge,alpha));
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI/4;
                GUI.Label(new Rect(r.position+new Vector2(Mathf.Cos(angle)*2,1.5f+Mathf.Sin(angle)*3),r.size),words,impactStyle);
            }
            GUI.contentColor=ImguiSwatch(WithOpacity(face,alpha));
            GUI.Label(r,words,impactStyle);
            GUI.contentColor=ImguiSwatch(WithOpacity(top,alpha));
            GUI.BeginGroup(new Rect(r.x,r.y,r.width,47));
            GUI.Label(new Rect(0,0,310,96),words,impactStyle);
            GUI.EndGroup();
            float sweep=(age-.3f)/.54f;
            if(sweep>0 && sweep<1){
                float x=sweep*310;
                GUI.contentColor=ImguiSwatch(WithOpacity(top,alpha*.28f));
                GUI.BeginGroup(new Rect(r.x+x,r.y,22,96));
                GUI.Label(new Rect(-x,0,310,96),words,impactStyle);
                GUI.EndGroup();
            }
            GUI.contentColor=previous;
            GUI.matrix=old;
        }
    }
}
