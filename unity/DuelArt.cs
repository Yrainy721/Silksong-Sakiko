using System;
using UnityEngine;
using Sakiko.Live;

public sealed partial class SakikoMotion {
    DuelArt duel;
    bool duelFault;
    void StopDuel(){
        if(duel!=null){duel.Dispose();duel=null;}
    }
    void UpdateDuel(){
        if(duelFault)return;
        try{
            if(!hero||!source||!native||!layer||hero.cState==null||!source.gameObject.activeInHierarchy||
               hero.cState.dead||hero.cState.hazardDeath||hero.cState.hazardRespawning||hero.cState.isCaptured){
                if(duel!=null)duel.Reset();
                return;
            }
            // Cross Slash temporarily turns off the main mesh. Its separate
            // Animator is authoritative until the actual skid takes over.
            bool normal=shown&&hidden==native&&layer.enabled&&actor.VisualInput.clip!=null&&
                        !actor.BackVisible&&actor.BodyOpacity>0&&tint.a!=0;
            bool parrying=hero.cState.parryAttack;
            if(duel==null){
                if(!parrying&&(!normal||!DuelArt.Skill(actor.VisualInput.clip)))return;
                duel=new DuelArt();
            }
            duel.Render(hero,normal?actor:null,parrying,stage,layer,scale,tint,sheet,main,Time.deltaTime);
        }catch(Exception e){
            duelFault=true;StopDuel();
            Logger.LogWarning("Cross Stitch and Sharpdart accents stopped. Native attacks remain active. "+e);
        }
    }
}

namespace Sakiko.Live {
    internal sealed partial class DuelArt : SilkPlane {
        readonly StrikeInk rear=new StrikeInk(4352,-1,"Sakiko | Silk bloom");
        readonly StrikeInk front=new StrikeInk(3072,1,"Sakiko | Cutting edges");
        readonly StrikeInk hits=new StrikeInk(2304,1,"Sakiko | Fractures");
        HeroController owner;
        int room;
        Exception fault;
        bool visible;
        Color32 lastLight=new Color32(255,255,255,255);
        V guard,tip,forward;
        internal static bool Skill(Clip clip){return clip.kind==Act.Guard||clip.kind==Act.SilkRush;}
        static T Part<T>(Transform root,string path) where T:Component {
            var t=root.Find(path);
            return t?t.GetComponent<T>():null;
        }
        void Bind(HeroController hero,int scene){
            Reset();owner=hero;room=scene;
            dash.Listen(this,Part<DamageEnemies>(hero.transform,"Special Attacks/ParryDash Dmg"));
            dart.Listen(this,Part<DamageEnemies>(hero.transform,"Special Attacks/Silk Charge Damager"));
        }
        void Clear(){
            rear.Hide();front.Hide();hits.Hide();
            ClearCross();ClearDart();impactCount=0;visible=false;
        }
        internal void Reset(){
            Clear();regular.Release();charged.Release();dash.Detach();dart.Detach();
            owner=null;room=0;
        }
        internal void Dispose(){
            Reset();rear.Dispose();front.Dispose();hits.Dispose();
            for(int i=0;i<echoes.Length;i++)echoes[i].Dispose();
        }
        internal void Render(HeroController hero,Motion actor,bool parrying,Stage stage,MeshRenderer layer,
                             Vector3 size,Color32 tint,Texture2D page,int main,float dt){
            if(fault!=null)throw new InvalidOperationException("Silk strike contact",fault);
            Input u=actor==null?new Input():actor.VisualInput;
            bool guardPose=u.clip!=null&&u.clip.kind==Act.Guard;
            bool thrust=u.clip!=null&&u.clip.kind==Act.SilkRush;
            // The mesh may go dark one tick before the Animator starts.
            // Check the two cached emitters again on a hidden frame.
            if(!visible&&!guardPose&&!thrust&&!parrying&&impactCount==0&&
               (actor!=null||(!regular.Playing&&!charged.Playing))){
                if(owner&&owner!=hero)Reset();
                return;
            }
            int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if(hero!=owner||room!=scene)Bind(hero,scene);
            V next=Room(hero.transform.position);
            if(visible&&(next-center).Mag>512)Clear();
            center=next;
            if((guardPose||parrying)&&(!wasGuard||u.clip!=null&&u.clip.name=="Parry Clash"&&u.frame<1)&&
               (!regular.anim||!charged.anim))BindCross();
            CrossRig cross=charged.Playing?charged:regular.Playing?regular:null;
            if(actor==null&&cross==null){
                if(visible||impactCount!=0)Clear();
                return;
            }
            if(actor!=null){
                Pose(actor,layer,size);
                guard=Project(actor.guard);tip=Project(actor.tip);
                forward=Axis(Project(new V(48,0))-Project(new V()));
                lastLight=tint;
            }
            if(cross!=null)face=cross.Face();
            dt=M.Clamp(dt,0,.08f);
            if(!guardPose&&!thrust&&cross==null&&!HasDart&&!HasCross&&impactCount==0){
                if(visible)Clear();
                return;
            }
            visible=true;
            rear.Begin(layer,lastLight);front.Begin(layer,lastLight);hits.Begin(layer,lastLight);
            DrawCounter(cross,guardPose,u,dt);
            DrawDart(thrust,u,stage,layer,page,main,dt);
            DrawImpacts(dt);
            rear.End(layer,page,main);front.End(layer,page,main);hits.End(layer,page,main);
        }

        float NearClear(V p){
            float f=FaceClear(p);
            return crossing!=null?f:f*M.Smooth(((p-hand).Mag/unit-11)/10);
        }
        // Tapered edge with a broad, asymmetric wash behind the actor.
        // Only the fine leading seam may cross the near plane. Subdivide
        // long cuts so neither a face nor a sleeve is covered by a bright quad.
        void Edge(V start,V end,float width,float a,bool over,int hue){
            V axis=end-start;
            if(a<=.01f||axis.Mag<2)return;
            V normal=Across(Axis(axis));
            int steps=(int)M.Clamp(axis.Mag/(24*unit)+1,6,48);
            V prev=start,offset=new V();
            float alpha=0,lit=0;
            for(int i=1;i<=steps;i++){
                float s=i/(float)steps;
                float w=4*s*(1-s);
                V p=start+axis*s;
                V off=normal*(width*w*(1.22f-.42f*s));
                float power=a*M.Sat(w*3.5f);
                float show=over?power*NearClear(p):power;
                rear.Band(prev,p,p+off,prev+offset,Pearl,hue,alpha*.79f,power*.79f,.025f);
                rear.Band(prev,p,p-off*.56f,prev-offset*.56f,hue,Blue,alpha*.68f,power*.68f,.04f);
                Strip(over?front:rear,prev,p,offset*.124f,off*.124f,Ice,hue,lit,show,.84f);
                prev=p;offset=off;alpha=power;lit=show;
            }
        }
    }
}
