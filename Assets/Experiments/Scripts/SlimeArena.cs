using UnityEngine;
using System.Collections.Generic;

namespace SlimeDodgeGPT
{
    public sealed class SlimeArena : MonoBehaviour
    {
        public enum Recharge { Classic, Quick, Timed }
        [Header("Game settings")]
        public Recharge recharge;

        [Min(1)] public float classicCooldown=4;
        public bool startInArena;
        [Header("Scene")]
        public Camera view;
        public SpriteRenderer court;
        public SlimePlayer player;
        public ProjectileManager projectiles;
        public SpikeManager spikes;
        public PlatformManager platforms;
        public ArenaInterface hud;
        public Transform objects;
        public Sprite round, white;
        SpriteRenderer hero=>player.body;

        internal enum ScreenState { Home, Name, Run, Pause, End, Help }
        internal ScreenState state, back;
        internal SlimeSimulation sim;
        float remainder;
        bool pendingJump, pendingDense;
        internal bool muted;
        internal int best;
        internal string nick;
        string Record => "GPTScene.Best."+recharge;
        const float Tick=1f/120;
        readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
        int used;
        readonly List<Spark> sparks=new List<Spark>();
        struct Spark { public float x,y,vx,vy,life; public Color color; }
        AudioSource source;
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();

        void Awake()
        {
            source=GetComponent<AudioSource>();
            nick=PlayerPrefs.GetString("GPTScene.Name","");
            hud.draft=nick;
            best=PlayerPrefs.GetInt(Record);
            muted=PlayerPrefs.GetInt("GPTScene.Muted")==1;
            state=nick.Length==0?ScreenState.Name:ScreenState.Home;
            if(startInArena) Begin();
            else ShowArena(false);
        }

        internal void Begin()
        {
            sim=new SlimeSimulation(recharge.ToString().ToLowerInvariant());
            player.Configure(sim);
            projectiles.Configure(sim);
            spikes.Configure(sim);
            platforms.Configure(sim);
            if(recharge!=Recharge.Quick) sim.interval=Mathf.Max(1,classicCooldown);
            state=ScreenState.Run;
            best=PlayerPrefs.GetInt(Record);
            remainder=0; pendingJump=pendingDense=false;
            sparks.Clear(); bonusTime=0;
            ShowArena(true); RenderArena();
        }

        internal void ShowArena(bool visible)
        {
            court.enabled=hero.enabled=visible;
            objects.gameObject.SetActive(visible);
            projectiles.gameObject.SetActive(visible);
            spikes.gameObject.SetActive(visible);
            foreach(var r in platforms.ledges) r.enabled=false;
        }

        void OnApplicationFocus(bool focus)
        {
            if(!Application.isBatchMode && !focus && state==ScreenState.Run) state=ScreenState.Pause;
        }

        void Update()
        {
            float ratio=(float)Screen.width/Mathf.Max(1,Screen.height)*9/16;
            view.orthographicSize=2.7f/Mathf.Min(1,ratio);
            // The camera crops laterally in portrait via its centered viewport.
            if(ratio>1) view.rect=new Rect((1-1/ratio)/2,0,1/ratio,1);
            else view.rect=new Rect(0,0,1,1);
            if(Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Escape)){
                if(state==ScreenState.Run) state=ScreenState.Pause;
                else if(state==ScreenState.Pause) state=ScreenState.Run;
                else if(state==ScreenState.Help) state=back;
                return;
            }
            if(state!=ScreenState.Run){
                if((state==ScreenState.Home||state==ScreenState.End) &&
                   (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))) Begin();
                return;
            }
            bool left=Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow);
            bool right=Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow);
            bool jump=Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);
            bool drop=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||Input.GetKey(KeyCode.X);
            for(int i=0;i<Input.touchCount;i++){
                var touch=Input.GetTouch(i);
                if(touch.phase==TouchPhase.Canceled||touch.phase==TouchPhase.Ended) continue;
                Vector2 pt=hud.ToUI(touch.position);
                if(pt.y<435) continue;
                left|=pt.x<110; right|=pt.x>=110&&pt.x<220;
                jump|=pt.x>740&&pt.x<850; drop|=pt.x>=850;
            }
            pendingJump|=jump; pendingDense|=drop;
            remainder+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            while(remainder>=Tick && !sim.dead){
                sim.Step(Tick,(right?1:0)-(left?1:0),pendingJump||jump,pendingDense||drop);
                pendingJump=pendingDense=false;
                foreach(var e in sim.events) Effect(e);
                remainder-=Tick;
            }
            RenderArena();
            if(sim.dead){
                state=ScreenState.End;
                best=Mathf.Max(best,sim.score);
                PlayerPrefs.SetInt(Record,best); PlayerPrefs.Save();
            }
        }

        public static void Place(SpriteRenderer r,Sprite art,float x,float y,float w,float h,int order)
        {
            r.sprite=art; r.sortingOrder=order;
            r.transform.position=new Vector3((x-480)*.01f,(270-y)*.01f,0);
            Vector2 size=art.bounds.size;
            r.transform.localScale=new Vector3(w*.01f/size.x,h*.01f/size.y,1);
        }

        internal SpriteRenderer Draw(Sprite sprite,float x,float y,float w,float h,int z,Color? tint=null,float angle=0)
        {
            if(used==pool.Count){
                var r=new GameObject("Arena sprite").AddComponent<SpriteRenderer>();
                r.transform.SetParent(objects,false); r.sharedMaterial=hero.sharedMaterial;
                pool.Add(r);
            }
            var item=pool[used++]; item.enabled=true; item.flipX=false;
            Place(item,sprite,x,y,w,h,z);
            item.transform.rotation=Quaternion.Euler(0,0,angle);
            item.color=tint??Color.white;
            return item;
        }

        void RenderArena()
        {
            used=0;
            var p=sim.player;
            float t=sim.time, floor=470;
            floor=platforms.Present(sim,this);
            Draw(round,p.x,floor,60,10,6,new Color(.23f,.09f,.15f,.5f));
            projectiles.Present(sim);
            if(spikes.Present(sim)) Draw(white,480,474,960,3,8,Mathf.Sin(t*20)>0?Color.red:Color.yellow);
            foreach(var h in sim.hazards){
                if(h.type!="spike" && h.warning>0){
                    var warning=new Color(1,.22f,.17f,.42f);
                    if(h.type=="arrow") Draw(white,h.x,337,2,420,7,warning);
                    if(h.type=="fireball") Draw(white,480,h.y,920,2,7,warning);
                }
            }
            player.Present(p,t);
            if(p.dense>0){
                float cy=p.y-(p.grounded?17:26);
                Draw(round,p.x,cy,68,68,11,new Color(.45f,1,1,.43f));
                for(int i=0;i<48*p.dense;i++){
                    float v=i*Mathf.PI/24;
                    Draw(round,p.x+33*Mathf.Sin(v),cy-33*Mathf.Cos(v),4,4,13,Color.cyan);
                }
            }
            for(int i=sparks.Count-1;i>=0;i--){
                var s=sparks[i];float dt=Time.unscaledDeltaTime;
                s.life-=dt;if(s.life<=0){sparks.RemoveAt(i);continue;}
                s.x+=dt*s.vx;s.y+=dt*s.vy;s.vy+=dt*620;sparks[i]=s;
                Draw(round,s.x,s.y,s.life*16,s.life*16,14,s.color);
            }
            for(int i=used;i<pool.Count;i++)pool[i].enabled=false;
        }
        internal float bonusTime, bonusX, bonusY;
        internal bool refund;
        void Effect(SlimeSimulation.SimEvent e)
        {
            switch(e.type){
                case "refund":refund=true;return;
                case "block":bonusTime=sim.time+.65f;bonusX=e.x;bonusY=e.y;break;
                case "dense":refund=false;break;
                case "launch":return;
            }
            if(e.type!="ready"){
                var color=e.type=="hurt"?new Color(1,.35f,.28f):
                    e.type=="jump"?new Color(.7f,1,.3f):e.type=="land"?new Color(1,.83f,.53f):Color.cyan;
                for(int i=0;i<(e.type=="slam"?22:12);i++)sparks.Add(new Spark{
                    x=e.x,y=e.y-3,vx=Random.Range(-165f,165f),vy=Random.Range(-155f,0),
                    life=Random.Range(.14f,.36f),color=color});
            }
            if(muted||!source)return;
            if(!sounds.TryGetValue(e.type,out var clip)){
                float a=250,b=700,d=.12f;
                switch(e.type){
                    case "block":a=510;b=1250;d=.27f;break;
                    case "dense":a=380;b=75;d=.26f;break;
                    case "slam":a=115;b=38;d=.24f;break;
                    case "land":a=115;b=70;d=.06f;break;
                    case "ready":a=740;b=960;break;
                    case "hurt":a=160;b=40;d=.32f;break;
                }
                var samples=new float[(int)(24000*d)];
                float phase=0;
                for(int i=0;i<samples.Length;i++){
                    float f=(float)i/samples.Length;
                    phase+=a*Mathf.Pow(b/a,f)/24000;
                    samples[i]=(.5f-Mathf.PingPong(phase*2,1))*.24f*Mathf.Exp(-5*f);
                }
                clip=AudioClip.Create(e.type,samples.Length,1,24000,false);
                clip.SetData(samples,0);sounds.Add(e.type,clip);
            }
            source.PlayOneShot(clip);
        }
        void OnDestroy(){foreach(var clip in sounds.Values) Destroy(clip);}

    }
}


