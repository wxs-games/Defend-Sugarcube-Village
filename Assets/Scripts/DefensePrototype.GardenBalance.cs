using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [System.Serializable]
        sealed class GardenPace
        {
            public float health, boss, contact, interval, seconds, surge;
            public int columns, rows;
        }
        [System.Serializable]
        sealed class GardenCurve
        {
            public GardenPace[] stages;
            public int[] picks;
            public float[] power;
            public float radius,pause;
            public float crewPower=1f;
            public float beeEcho=1f,fruitEcho=1f,rootBoss=1f;
        }
        GardenCurve gardenCurve;
        GardenPace gardenPace;
        void SetGardenPace()
        {
            if(gardenCurve==null)
                gardenCurve=JsonUtility.FromJson<GardenCurve>(Resources.Load<TextAsset>("MiniGarden/GardenBalance").text);
            gardenPace=AutoGarden ? gardenCurve.stages[stageIndex] : null;
#if UNITY_EDITOR
            if(gardenAuditLegacy) gardenPace=null;
#endif
        }
        int[] PickThresholds => gardenPace==null ? GardenThresholds : gardenCurve.picks;

        void GardenPack(ref int columns,ref int rows)
        {
            columns=gardenPace.columns;
            rows=gardenPace.rows;
            if(Wave==1 && waveSwarmIndex==0)
            {
                columns=Mathf.Min(columns,stageIndex<2?6:8);
                rows=stageIndex<2?1:2;
            }
            else if(Wave==1 && stageIndex<2) rows=1;
            else if(bossSpawned) rows=1;
            else if(Wave>=3 && !IsChapterFinale && waveSwarmIndex%2==0) columns++;
        }
        float GardenInterval()
        {
            float gap=gardenPace.interval;
            if(Wave==1 && stageIndex<2) gap*=.74f;
            if(bossSpawned) return gap+3;
            // A short second push and a recovery window keep the pair's total duration stable.
            if(gardenPace.surge>0 && Wave>=2)
                return gap*(1+(waveSwarmIndex%2==1?-1:1)*gardenPace.surge);
            return gap*(waveSwarmIndex%2==1?.91f:1.09f);
        }
    }
}
