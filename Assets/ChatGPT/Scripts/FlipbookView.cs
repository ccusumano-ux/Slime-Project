using UnityEngine;
namespace SlimeDodgeGPT {
 [RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
 public sealed class FlipbookView : MonoBehaviour {
    public Animator animator;
    public SpriteRenderer body;
    public Vector2 size;
    public void Show(float x,float y,float phase,bool mirror=false,bool warning=false){
        if(!gameObject.activeSelf)gameObject.SetActive(true);
        animator.SetFloat("Phase",phase);
        animator.SetBool("Warning",warning);
        SlimeArena.Place(body,body.sprite,x,y,size.x,size.y,body.sortingOrder);
        body.flipX=mirror;
    }
 }
}