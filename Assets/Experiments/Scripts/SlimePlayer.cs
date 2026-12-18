using UnityEngine;
namespace SlimeDodgeGPT {
 [RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
 public sealed class SlimePlayer : MonoBehaviour {
    public float runSpeed=390, jumpSpeed=795, plungeSpeed=900;
    public Animator animator;
    public SpriteRenderer body;
    public void Configure(SlimeSimulation sim){
        sim.runSpeed=runSpeed; sim.jumpSpeed=jumpSpeed; sim.plungeSpeed=plungeSpeed;
    }
    public void Present(SlimeSimulation.Player p,float t){
        int pose=!p.grounded?0:p.ripple>.065f||p.ripple<-.04f?1:2;
        float phase=pose==0?(Mathf.Clamp(Mathf.RoundToInt((p.vy+800)/80),0,19)+.2f)/20:
            pose==1?(p.ripple<0?.8f:p.ripple>.21f?.46f:.1f):0;
        animator.SetInteger("Pose",pose);
        animator.SetBool("Dense",p.dense>0);
        animator.SetFloat("Phase",phase);
        float wobble=p.grounded?.023f*Mathf.Sin(t*5.5f)+.06f*Mathf.Sin(t*19)*Mathf.Abs(p.vx)/390:0;
        float angle=-p.lean*.8f;
        float height=96*(1+wobble);
        SlimeArena.Place(body,body.sprite,p.x-Mathf.Sin(angle*Mathf.Deg2Rad)*36,p.y-height*.375f,96*(1-wobble*.5f),height,12);
        body.transform.rotation=Quaternion.Euler(0,0,angle);
        body.color=p.invuln>0&&p.dense<=0&&(int)(t*14)%2==1?new Color(1,1,1,.48f):Color.white;
    }
 }
}