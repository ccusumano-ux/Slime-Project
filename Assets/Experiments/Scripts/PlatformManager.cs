using UnityEngine;
namespace SlimeDodgeGPT {
    public sealed class PlatformManager : MonoBehaviour {
        [Tooltip("Five top-center points. Keep indices 1 and 3 reachable from the floor.")]
        public Transform[] anchors;
        public SpriteRenderer[] ledges;
        public void Configure(SlimeSimulation sim){
            for(int i=0;i<5;i++){
                var v=anchors[i].position;
                sim.anchorX[i]=480+v.x*100;
                sim.anchorY[i]=270-v.y*100;
            }
        }
        void OnDrawGizmosSelected(){
            if(anchors==null)return;
            Gizmos.color=new Color(.65f,1,.2f);
            foreach(var point in anchors)if(point)Gizmos.DrawWireCube(point.position+Vector3.down*.16f,new Vector3(1.6f,.32f,.02f));
        }
        public float Present(SlimeSimulation sim,SlimeArena game){
            float floor=470,t=sim.time;
            var p=sim.player;
            for(int i=0;i<ledges.Length;i++){
                var a=i<sim.platforms.Count?sim.platforms[i]:null;
                var r=ledges[i];
                r.enabled=a!=null&&a.active;
                if(a==null) continue;
                if(a.dust) for(int j=0;j<16;j++){
                    float u=Mathf.Repeat(t*2.6f+j*.343f,1);
                    game.Draw(game.round,a.x+j*37%160,470-Mathf.Sin(u*Mathf.PI)*(6+j%17),6-u*4,6-u*4,5,new Color(1,.8f,.4f,.85f));
                }
                if(!r.enabled) continue;
                float visible=Mathf.Clamp01((470-a.y)/36);
                SlimeArena.Place(r,r.sprite,a.x+80,a.y+18*visible,160,36*visible,3);
                if(a.retiring) game.Draw(game.white,a.x+80,a.y+2,160,4,4,new Color(1,.55f,.12f,.55f+.4f*Mathf.Sin(t*21)));
                if(p.x>=a.x && p.x<=a.x+160 && p.y<=a.y) floor=Mathf.Min(floor,a.y);
            }

            return floor;
        }
    }
}