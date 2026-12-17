using System.Collections.Generic;
using UnityEngine;
namespace SlimeDodgeGPT {
 public sealed class ProjectileManager : MonoBehaviour {
    public FlipbookView fireball, arrow, pickaxe;
    [Min(0)] public float firstWarning=.38f;
    [Min(.7f)] public float initialInterval=1.27f;
    [Min(.1f)] public float pickaxeFPS=18;
    readonly List<FlipbookView>[] pools={new List<FlipbookView>(),new List<FlipbookView>(),new List<FlipbookView>()};
    readonly int[] counts=new int[3];
    public void Configure(SlimeSimulation sim){
        sim.nextAttack=firstWarning; sim.attackInterval=initialInterval;
    }
    public void Present(SlimeSimulation sim){
        System.Array.Clear(counts,0,3);
        foreach(var h in sim.hazards){
            if(h.type=="spike"||h.warning>0)continue;
            int id=h.type=="fireball"?0:h.type=="arrow"?1:2;
            var pool=pools[id]; int slot=counts[id]++;
            if(slot==pool.Count) pool.Add(Instantiate(id==0?fireball:id==1?arrow:pickaxe,transform));
            float fps=9+Mathf.Clamp((Mathf.Abs(h.vx)-480)/80,0,2);
            float cycles=id==0?h.age*fps/6:id==1?sim.time*10/8:h.age*pickaxeFPS/16;
            pool[slot].Show(h.x,h.y,Mathf.Repeat(cycles,1),h.vx<0);
        }
        for(int i=0;i<3;i++)
            for(int j=counts[i];j<pools[i].Count;j++)pools[i][j].gameObject.SetActive(false);
    }
 }
}