using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Douyin.Prototype;

// Edit-mode Scene and Game cameras use the same atlases as the first playable stage.
// Keep all preview objects out of the scene file, build and runtime save.
[InitializeOnLoad]
internal static class GardenScenePreview
{
    const string ScenePath="Assets/Scenes/DefensePrototype.unity";
    static readonly List<Object> owned=new List<Object>();
    static readonly List<SpriteRenderer> hidden=new List<SpriteRenderer>();
    static GameObject root;
    static Camera camera;
    static GardenScenePreview()
    {
        EditorApplication.delayCall+=Show;
        EditorSceneManager.sceneOpened+=(s,m)=>{ if(s.path==ScenePath) Queue(); };
        EditorSceneManager.sceneClosing+=(s,r)=>{ if(s.path==ScenePath) Clear(); };
        AssemblyReloadEvents.beforeAssemblyReload+=Clear;
        EditorApplication.playModeStateChanged+=s=>{
            if(s==PlayModeStateChange.ExitingEditMode) Clear();
            if(s==PlayModeStateChange.EnteredEditMode) Queue();
        };
    }
    static void Queue()
    {
        EditorApplication.delayCall-=Show;
        EditorApplication.delayCall+=Show;
    }
    static void Clear()
    {
        foreach(var r in hidden) if(r) r.forceRenderingOff=false;
        hidden.Clear();
        if(root) Object.DestroyImmediate(root);
        foreach(var item in owned) if(item) Object.DestroyImmediate(item);
        owned.Clear();
        camera=null;
    }
    static T Own<T>(T obj) where T:Object
    {
        obj.hideFlags=HideFlags.HideAndDontSave;
        owned.Add(obj);
        return obj;
    }
    static void Show()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || root) return;
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(!scene.isLoaded || SceneManager.GetActiveScene()!=scene) return;
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!game || game.gameObject.scene!=scene) return;
        camera=game.GetComponentInChildren<Camera>();
        var path=Resources.Load<Texture2D>("MiniGarden/GardenPath");
        var rail=Resources.Load<Texture2D>("MiniGarden/GardenRail");
        var hero=Resources.Load<Texture2D>("MiniGarden/DepthScoutReady");
        var soles=Resources.Load<TextAsset>("MiniGarden/DepthScoutThrowTrack");
        var wall=game.transform.Find("Blast wall facing");
        var shader=Resources.Load<Shader>("MiniGarden/LivingPlate");
        if(!camera || !path || !rail || !hero || !soles || !wall || !shader) return;
        var track=new float[9];
        System.Buffer.BlockCopy(soles.bytes,0,track,0,36);
        root=new GameObject("Garden • editor preview"){hideFlags=HideFlags.HideAndDontSave};
        try
        {
            var mat=Own(new Material(shader));
            mat.SetTexture("_FieldMask",Own(DefensePrototype.EditorGardenMask(0)));
            mat.SetFloat("_Ruin",1);
            mat.SetFloat("_Taper",DefensePrototype.GardenTaper);
            Rect Whole(Texture2D t)=>new Rect(0,0,t.width,t.height);
            var ground=Layer(path,Whole(path),game.transform.position,DefensePrototype.EditorFieldSize,0);
            ground.sharedMaterial=mat;
            Layer(rail,Whole(rail),wall.position,wall.GetComponent<SpriteRenderer>().bounds.size,1);
            float size=DefensePrototype.EditorMiloSize;
            Vector3 foot=game.EditorMiloPosition;
            Texture2D shade=Own(new Texture2D(64,64,TextureFormat.RGBA32,false));
            for(int i=0;i<4096;i++)
            {
                float x=(i%64-31.5f)/32,y=(i/64-31.5f)/32;
                float a=Mathf.Max(0,1-x*x-y*y);
                shade.SetPixel(i%64,i/64,new Color(.25f,.12f,.06f,a*a));
            }
            shade.Apply();
            Layer(shade,Whole(shade),foot+Vector3.right*.10f,new Vector2(.59f,.20f)*size,2).color=new Color(1,1,1,.34f);
            for(int j=5;j<=7;j+=2)
                Layer(shade,Whole(shade),foot+new Vector3(track[j]-.5f,track[1]-track[j+1]-.01f)*size,
                    new Vector2(.224f,.078f)*size,3).color=new Color(1,1,1,.72f);
            Layer(hero,new Rect(0,hero.height*5/6,hero.width/8,hero.height/6),
                foot+Vector3.up*(track[1]-.5f)*size,Vector2.one*size,4);
            foreach(var r in game.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if(r.forceRenderingOff) continue;
                hidden.Add(r);
                r.forceRenderingOff=true;
            }
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
        catch { Clear(); throw; }
    }
    static SpriteRenderer Layer(Texture2D tex,Rect crop,Vector3 p,Vector2 size,int order)
    {
        var go=new GameObject(tex.name){hideFlags=HideFlags.HideAndDontSave};
        go.transform.SetParent(root.transform,false);
        go.transform.position=p;
        var r=go.AddComponent<SpriteRenderer>();
        r.sprite=Own(Sprite.Create(tex,crop,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect));
        go.transform.localScale=new Vector3(size.x/r.sprite.bounds.size.x,size.y/r.sprite.bounds.size.y,1);
        r.sortingOrder=order;
        return r;
    }
    [MenuItem("Tools/MiniGarden/Check garden scene")]
    static void Check()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        Clear();
        // This is the same interval as ExitingEditMode / beforeAssemblyReload.
        var owner=Object.FindObjectOfType<DefensePrototype>();
        foreach(var view in owner.GetComponentsInChildren<SpriteRenderer>(true))
            if(view.enabled && view.gameObject.activeInHierarchy && !view.forceRenderingOff)
                throw new System.InvalidOperationException("Visible before Awake: "+view.name);
        Show();
        if(!root || !camera || hidden.Count==0) throw new System.InvalidOperationException("Missing garden preview");
        var rt=RenderTexture.GetTemporary(1080,2340,24);
        var previous=RenderTexture.active;
        var target=camera.targetTexture;
        var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;
            camera.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            File.WriteAllBytes("Docs/MiniatureGarden/Garden-Edit.png",pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=target;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(pixels);
        }
    }
}
