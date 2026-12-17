using UnityEngine;
namespace SlimeDodgeGPT {
 public sealed class SpikeManager : MonoBehaviour {
    public FlipbookView cluster;
    [Min(5)] public float firstWave=9;
    readonly FlipbookView[] row=new FlipbookView[20];
    public void Configure(SlimeSimulation sim){
        sim.nextSpikes=firstWave;sim.nextRise=firstWave-4.4f;
    }
    public bool Present(SlimeSimulation sim){
        SlimeSimulation.Hazard spike=null;
        foreach(var h in sim.hazards)if(h.type=="spike"){spike=h;break;}
        for(int i=0;i<row.Length;i++){
            if(spike==null){if(row[i])row[i].gameObject.SetActive(false);continue;}
            if(!row[i])row[i]=Instantiate(cluster,transform);
            bool warning=spike.warning>0;
            float phase=warning?Mathf.Clamp(1-spike.warning/2,0,.999f):Mathf.Min(.999f,spike.age*15/8);
            row[i].Show(24+i*48,445+.7f*Mathf.Sin(i*4),phase,false,warning);
        }
        return spike!=null&&spike.warning>0;
    }
 }
}