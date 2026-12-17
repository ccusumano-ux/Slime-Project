using UnityEngine;
using ScreenState=SlimeDodgeGPT.SlimeArena.ScreenState;

namespace SlimeDodgeGPT
{
    public sealed class ArenaInterface : MonoBehaviour
    {
        public SlimeArena game;
        public Font painted;
        public Sprite home;
        public Sprite[] lives;
        internal string draft;
        float Scale => Mathf.Min(Screen.width/960f,Screen.height/540f);
        Vector2 Origin => new Vector2((Screen.width-960*Scale)/2,(Screen.height-540*Scale)/2);
        internal Vector2 ToUI(Vector2 v) => (new Vector2(v.x,Screen.height-v.y)-Origin)/Scale;

        static readonly Color Panel=new Color(.13f,.095f,.17f,.92f);
        static readonly Color Lime=new Color(.71f,.95f,.37f);
        GUIStyle title, regular;
        void Fill(Rect rect,Color color){
            GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(Rect rect,string text,int size=18,bool plain=false){
            var style=plain?regular:title;style.fontSize=size;
            GUI.Label(rect,text,style);
        }
        bool Button(Rect r,string label,bool main=false){
            Fill(r,main?Lime:Panel);
            title.normal.textColor=main?new Color(.14f,.23f,.11f):Color.white;
            Text(r,label,Mathf.Min(22,(int)(r.height*.5f)));
            title.normal.textColor=Color.white;
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        void OnGUI()
        {
            if(title==null){
                regular=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,richText=false,wordWrap=true};
                regular.normal.textColor=Color.white;
                title=new GUIStyle(regular){font=painted};
            }
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(Origin,Quaternion.identity,Vector3.one*Scale);
            var whole=new Rect(0,0,960,540);
            bool menu=game.state==ScreenState.Home||game.state==ScreenState.Name||game.state==ScreenState.Help&&game.back==ScreenState.Home;
            if(menu) GUI.DrawTexture(whole,home.texture);
            if(menu){
                Fill(new Rect(77,487,217,40),Panel);
                Text(new Rect(77,487,217,40),game.nick.Length>0?game.nick:"Guest",20,true);
                Text(new Rect(306,487,160,40),"BEST "+game.best.ToString("D5"));
            }
            if(game.state!=ScreenState.Name && game.state!=ScreenState.Help){
                if(Button(new Rect(686,15,82,37),game.muted?"OFF":"SFX")){
                    game.muted=!game.muted;PlayerPrefs.SetInt("GPTScene.Muted",game.muted?1:0);
                }
            }
            if(game.state==ScreenState.Home){
                if(GUI.Button(new Rect(73,145,304,93),"",GUIStyle.none))game.Begin();
                if(GUI.Button(new Rect(70,242,290,102),"",GUIStyle.none)){game.back=game.state;game.state=ScreenState.Help;}
                if(GUI.Button(new Rect(77,487,217,40),"",GUIStyle.none)){draft=game.nick;game.state=ScreenState.Name;}
            }else if(game.state==ScreenState.Name){
                Fill(whole,new Color(0,0,0,.45f));Fill(new Rect(259,152,442,235),Panel);
                Text(new Rect(270,177,420,45),"PLAYER NAME",27);
                draft=GUI.TextField(new Rect(309,240,342,38),draft,16,new GUIStyle(GUI.skin.textField){fontSize=22});
                if(Button(new Rect(310,302,163,48),"SAVE",true)){
                    game.nick=string.IsNullOrWhiteSpace(draft)?"Guest":draft.Trim();
                    PlayerPrefs.SetString("GPTScene.Name",game.nick);PlayerPrefs.Save();game.state=ScreenState.Home;
                }
                if(Button(new Rect(485,302,166,48),game.nick==""?"GUEST":"CANCEL")){
                    if(game.nick=="")game.nick="Guest";game.state=ScreenState.Home;
                }
            }else if(game.state==ScreenState.Help){
                Fill(new Rect(164,83,632,374),Panel);
                Text(new Rect(190,106,580,53),"SURVIVE THE COURTYARD",27);
                Text(new Rect(205,168,550,204),
                    "A / D or arrows to move. Hold Space to jump higher.\n\nShift or X makes you dense for one second. Plunge to block a projectile for 25 points.\n\nRide the rising ledges before the spikes appear.\nP or Escape pauses the game.",20,true);
                if(Button(new Rect(385,384,190,46),"GOT IT",true))game.state=game.back;
            }else if(game.state==ScreenState.Run){
                var p=game.sim.player;
                Fill(new Rect(18,16,167,67),Panel);
                for(int i=0;i<3;i++)GUI.DrawTexture(new Rect(32+49*i,23,40,28),lives[i<p.hp?0:1].texture);
                Fill(new Rect(32,59,86,10),Color.gray);
                Fill(new Rect(32,59,86*(p.dense>0?p.dense:1-p.cooldown/game.sim.interval),10),p.dense>0?Color.cyan:Lime);
                Text(new Rect(121,51,54,25),p.dense>0?"DENSE":p.cooldown>0?p.cooldown.ToString("F1")+"s":"READY",12);
                Fill(new Rect(785,16,157,54),Panel);Text(new Rect(785,16,157,54),game.sim.score.ToString("D6"),28);
                if(Button(new Rect(574,15,102,37),"PAUSE"))game.state=ScreenState.Pause;
                bool warned=false;
                foreach(var h in game.sim.hazards){
                    if(h.warning<=0)continue;
                    if(h.type=="spike"){
                        if(warned)continue;
                        warned=true;Fill(new Rect(365,492,230,34),Panel);Text(new Rect(365,492,230,34),"SPIKES - CLIMB!",16);
                    }else{
                        var r=new Rect(h.x-17,(h.type=="arrow"?105:h.y)-17,34,34);
                        Fill(r,new Color(.78f,.16f,.12f));Text(r,"!",25);
                    }
                }
                if(game.sim.time<game.bonusTime){
                    var r=new Rect(Mathf.Clamp(game.bonusX-47,0,866),game.bonusY-85+60*(game.bonusTime-game.sim.time),94,28);
                    Fill(r,Panel);Text(r,game.refund?"+25  -1s":"+25",16);
                }
                if(Input.touchSupported){
                    for(int i=0;i<4;i++){
                        var r=new Rect(i<2?i*110:740+(i-2)*110,485,108,50);
                        Fill(r,Panel);Text(r,i==0?"LEFT":i==1?"RIGHT":i==2?"JUMP":"DENSE");
                    }
                }
            }else{
                Fill(whole,new Color(.06f,.05f,.12f,.68f));
                Text(new Rect(200,106,560,80),game.state==ScreenState.End?"GAME OVER":"PAUSED",48);
                Text(new Rect(200,186,560,50),"SCORE "+game.sim.score+"     BEST "+game.best,22);
                if(Button(new Rect(365,258,230,58),game.state==ScreenState.End?"RETRY":"RESUME",true)){
                    if(game.sim.dead)game.Begin();else game.state=ScreenState.Run;
                }
                if(Button(new Rect(365,332,230,48),"HOME")){game.state=ScreenState.Home;game.ShowArena(false);}
                if(Button(new Rect(365,394,230,48),"HOW TO PLAY")){game.back=game.state;game.state=ScreenState.Help;}
            }
            GUI.matrix=old;
        }
    }
}
