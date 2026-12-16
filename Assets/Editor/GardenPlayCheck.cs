using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Reflection;
using System.IO;
using Douyin.Prototype;

internal static class GardenPlayCheck
{
    const string Output = "Library/GardenPlay/";
    static object Read(DefensePrototype game,string key) =>
        typeof(DefensePrototype).GetField(key,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);

    [MenuItem("Tools/MiniGarden/Check portrait")]
    static void Portrait()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CheckPortrait());
    }

    [MenuItem("Tools/MiniGarden/Record garden sound")]
    static void GardenSound()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenSound());
    }

    [MenuItem("Tools/MiniGarden/Record briar")]
    static void GardenBriar()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenBriar());
    }

    [MenuItem("Tools/MiniGarden/Audit balance")]
    static void GardenBalance()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.AuditGarden());
    }

    [MenuItem("Tools/MiniGarden/Audit workshop")]
    static void GardenWorkshopButtons()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.AuditWorkshop());
    }

    [MenuItem("Tools/MiniGarden/Check bench")]
    static void Bench()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureBench());
    }

    [MenuItem("Tools/MiniGarden/Record notices")]
    static void Notices()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureNotices());
    }

    [MenuItem("Tools/MiniGarden/Record finales")]
    static void Finales()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureFinales());
    }

    [MenuItem("Tools/MiniGarden/Record depth")]
    static void DepthStudy()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureDepthStudy());
    }

    [MenuItem("Tools/MiniGarden/Record stance")]
    static void GardenStance()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenStance());
    }

    [MenuItem("Tools/MiniGarden/Record terrain")]
    static void GardenTerrain()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenTerrain());
    }

    [MenuItem("Tools/MiniGarden/Record trails")]
    static void GardenTrails()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenTrails());
    }

    [MenuItem("Tools/MiniGarden/Record stride")]
    static void GardenStride()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenStride());
    }

    [MenuItem("Tools/MiniGarden/Record watch")]
    static void VillageWatch()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureVillageWatch());
    }

    [MenuItem("Tools/MiniGarden/Check muster")]
    static void VillageMuster()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureVillageMuster());
    }

    [MenuItem("Tools/MiniGarden/Record echo")]
    static void VillageEcho()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureVillageEcho());
    }

    [MenuItem("Tools/MiniGarden/Record names")]
    static void VillageNames()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureVillageNames());
    }

    [MenuItem("Tools/MiniGarden/Record porter wait")]
    static void PorterWait()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CapturePorterWait());
    }

    [MenuItem("Tools/MiniGarden/Record turns")]
    static void Turns()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureTurns());
    }

    [MenuItem("Tools/MiniGarden/Record blooms")]
    static void Blooms()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureBlooms());
    }

    [MenuItem("Tools/MiniGarden/Record scout")]
    static void Scout()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden")) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CapturePatrolSound());
    }

    [MenuItem("Tools/MiniGarden/Record crafts")]
    static void Crafts()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenCrafts());
    }

    [MenuItem("Tools/MiniGarden/Record village cast")]
    static void VillageCast()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden"))
        {
            Debug.LogWarning("Open the manual outpost preview on the village map before recording the village.");
            return;
        }
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureVillageCast());
    }

    [MenuItem("Tools/MiniGarden/Record delivery")]
    static void Delivery()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview") ||
           !(bool)Read(game,"wasOnBaseMap") || (bool)Read(game,"filmingGarden"))
        {
            Debug.LogWarning("Open the manual outpost preview on the village map before recording delivery.");
            return;
        }
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenCrafts(true));
    }

    [MenuItem("Tools/MiniGarden/Record rooms")]
    static void Rooms()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenRooms());
    }

    [MenuItem("Tools/MiniGarden/Record growth")]
    static void Growth()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game) return;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        game.StartCoroutine(game.CaptureGardenGrowth());
    }

    [MenuItem("Tools/MiniGarden/Record preview")]
    static void Check()
    {
        var game=Object.FindObjectOfType<DefensePrototype>();
        if(!EditorApplication.isPlaying || !game || !(bool)Read(game,"manualOutpostPreview"))
        {
            Debug.LogWarning("Use the manual outpost preview save for this check.");
            return;
        }
        var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        view.Focus();
        Directory.CreateDirectory(Output);
        game.StartCoroutine(Run(game));
    }

    static IEnumerator Run(DefensePrototype game)
    {
        const string file=Output+"result.txt";
        File.WriteAllText(file,"Manual preview\n");
        // Replay only the shipment clock in the isolated editor save.
        if((bool)Read(game,"dockActive"))
        {
            var source=Read(game,"dockSource");
            var getSite=typeof(DefensePrototype).GetMethod("GetBaseSite",BindingFlags.NonPublic|BindingFlags.Instance);
            var site=getSite.Invoke(game,new[]{source});
            site.GetType().GetField("dockStartedMs").SetValue(site,System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }
        var end=new WaitForEndOfFrame();
        yield return end;
        int previous=Time.captureFramerate;
        var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        try
        {
            Time.captureFramerate=24;
            for(int i=0;i<216;i++)
            {
                yield return end;
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(Output+i.ToString("D3")+".jpg",frame.EncodeToJPG(93));
                if(i==48) File.WriteAllBytes("Docs/MiniatureGarden/Home-Unity.png",frame.EncodeToPNG());
            }
        }
        finally { Time.captureFramerate=previous; Object.Destroy(frame); }
        File.AppendAllText(file,"Captured\n");
    }
}


