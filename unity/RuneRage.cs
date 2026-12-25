using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        // The cast's sonar is only a search. Each cluster spawns three
        // separate explosions, with independent start delays and scales.
        const string PlainBlast="Weaver Bomb Blast",ZapBlast="Weaver Bomb Blast Zap";
        readonly Rune[] runes=new Rune[32];
        readonly List<GameObject> instances=new List<GameObject>(36);
        GameObject normalBlast,chargedBlast;
        float seek,scan,templateWait;
        int activeRunes;
        string lastBomb;
        bool chargedCast;
        // These channels animate alpha on both variants. Change RGB only,
        // preserving the pulse and restoring it for native view / pooling.
        struct Halo {
            SpriteRenderer ring;
            Color original,own;
            bool tinted;
            internal void Bind(Transform root,string name){
                ring=Part<SpriteRenderer>(root,name);
            }
            static bool SameRGB(Color a,Color b){
                return Math.Abs(a.r-b.r)<.0001f&&Math.Abs(a.g-b.g)<.0001f&&Math.Abs(a.b-b.b)<.0001f;
            }
            internal void Paint(float power,bool warm){
                if(!ring)return;
                Color c=ring.color;
                if(!tinted||!SameRGB(c,own))original=c;
                Color shade=warm?new Color(1,.86f,.65f):new Color(.79f,.77f,1);
                own=original*shade*power;own.a=c.a;
                if(!SameRGB(c,own))ring.color=own;
                tinted=true;
            }
            internal void Return(){
                if(ring&&tinted){
                    Color current=ring.color;
                    if(SameRGB(current,own)){original.a=current.a;ring.color=original;}
                }
                tinted=false;
            }
        }
        sealed class Rune : Track {
            static readonly int blastState=Animator.StringToHash("blast");
            Animator animator;
            CircleCollider2D circle;
            Halo core,thin,thick,bloom;
            internal float time,radius,angle;
            internal bool started,drawing;
            internal Rune(OvertureArts target):base(target){}
            internal bool Attach(GameObject obj,bool zap){
                var anim=Part<Animator>(obj.transform,"Blast");
                var c=Part<CircleCollider2D>(obj.transform,"Blast/damager");
                if(!anim||!anim.runtimeAnimatorController||!c)return false;
                string id=anim.runtimeAnimatorController.name;
                if(id!=(zap?"focus_blast_hornet_zap":"focus_blast_hornet"))return false;
                DamageEnemies sensor=c.GetComponent<DamageEnemies>();
                if(!sensor)return false;
                animator=anim;circle=c;charged=zap;
                started=false;angle=M.Wrap((obj.GetInstanceID()%997)*.381966f)*360;
                core.Bind(anim.transform,"focus_ring");thin.Bind(anim.transform,"focus_ring _thin");
                thick.Bind(anim.transform,"focus_ring _thick");bloom.Bind(anim.transform,"white_glow");
                Listen(obj,sensor);return true;
            }
            internal void Light(float power){
                float gain=.52f+.48f*power;
                core.Paint(gain*.83f,charged);thin.Paint(gain*.92f,true);
                thick.Paint(gain*.75f,false);bloom.Paint(gain*.6f,false);
            }
            internal void Restore(){
                core.Return();thin.Return();thick.Return();bloom.Return();
                drawing=false;
            }
            internal override void Release(){
                Restore();base.Release();circle=null;animator=null;started=false;
            }
            internal bool Sample(){
                if(!root||!root.activeInHierarchy||!animator||!circle||!damage){Release();return false;}
                if(!animator.isActiveAndEnabled||!animator.isInitialized||animator.layerCount==0)return false;
                AnimatorStateInfo state=animator.GetCurrentAnimatorStateInfo(0);
                if(state.shortNameHash!=blastState)return false;
                // Both shipped clips are 83 cells at 30 Hz. The collider is
                // live from cell 30 to 37. Never fire on spawn or on ping.
                float elapsed=state.normalizedTime*(83f/30f);
                if(elapsed<0||elapsed>1.61f){started=false;return false;}
                if(elapsed<.97f)started=false;
                if(circle.enabled&&circle.gameObject.activeInHierarchy)started=true;
                if(elapsed>=1&&!started)return false;
                time=elapsed;
                at=Room(circle.transform.TransformPoint(circle.offset));
                Vector3 s=circle.transform.lossyScale;
                radius=64*circle.radius*Math.Max(Math.Abs(s.x),Math.Abs(s.y));
                return radius>5&&radius<640;
            }
        }
        void ResetRunes(){
            for(int i=0;i<runes.Length;i++)runes[i].Release();
            instances.Clear();normalBlast=chargedBlast=null;seek=scan=templateWait=0;
            ResetConductor();activeRunes=0;lastBomb=null;
        }
        void Discover(){
            // Request only these two prefab families. No scene-wide sweep
            // and no dependence on clone suffixes or an enemy's name.
            if((!normalBlast||!chargedBlast)&&templateWait<=0){
                templateWait=.34f;
                foreach(var kv in ObjectPool.EnumerateAllPooledCounts()){
                    GameObject prefab=kv.Item1;
                    if(!prefab)continue;
                    string label=prefab.name;
                    if(label==PlainBlast)normalBlast=prefab;
                    if(label==ZapBlast)chargedBlast=prefab;
                    if(normalBlast&&chargedBlast)break;
                }
            }
            if(normalBlast)Observe(normalBlast,false);
            if(chargedBlast)Observe(chargedBlast,true);
        }
        void Observe(GameObject prefab,bool zap){
            ObjectPool.GetSpawned(prefab,instances,false);
            foreach(var go in instances){
                if(!go||!go.activeInHierarchy)continue;
                int free=-1;
                bool tracked=false;
                for(int i=0;i<runes.Length;i++){
                    if(runes[i].root==go){tracked=true;break;}
                    if(!runes[i].root&&free<0)free=i;
                }
                if(!tracked&&free>=0){
                    runes[free].Release();
                    runes[free].Attach(go,zap);
                }
            }
            instances.Clear();
        }
        bool Runes(bool cast,Input u,float dt){
            string name=cast?u.clip.name:null;
            bool quick=name=="Silk Bomb Antic Q",antic=name=="Silk Bomb Antic"||quick;
            bool loop=name=="Silk Bomb Loop";
            if(!cast&&seek<=0&&beatCount==0&&activeRunes==0)return false;
            if(cast){
                if(!casting){scan=templateWait=0;phrase=0;}
                if(!casting||name!=lastBomb){
                    var fsm=owner.silkSpecialFSM;
                    var zap=fsm&&fsm.FsmVariables!=null?fsm.FsmVariables.FindFsmBool("Zap Imbuement"):null;
                    chargedCast=zap!=null&&zap.Value;
                }
                // Even an interrupted character pose can leave spawned
                // clusters behind. Look for them through the last delay.
                seek=1.32f;
                if(antic)PrepareCue(u,quick);
                if(loop&&lastBomb!=name){
                    // The loop may wrap while the ability waits for a repeat.
                    // Only the transition from a wind-up is a downbeat.
                    if(prepared)DropKeys();
                    scan=templateWait=0;
                }
            }
            if(!antic)prepared=false;
            lastBomb=name;
            PlayBeats(dt);
            if(seek>0){
                scan-=dt;templateWait-=dt;
                if(scan<=0){Discover();scan=.083f;}
                seek=Math.Max(0,seek-dt);
            }
            int count=0;
            for(int i=0;i<runes.Length;i++){
                Rune rune=runes[i];
                if(!rune.root){
                    // Unity objects can be destroyed between pool samples.
                    if(!ReferenceEquals(rune.root,null))rune.Release();
                    continue;
                }
                bool draw=rune.Sample();
                if(rune.root)count++;
                if(!draw){rune.Restore();continue;}
                rune.drawing=true;
            }
            // Give every real target a visible crack even in a packed room.
            // A second pass lets us share the mesh budget without favouring
            // the first few blasts bound by the pool.
            for(int i=0;i<runes.Length;i++){
                Rune rune=runes[i];
                if(!rune.drawing||!rune.root)continue;
                int close=0;
                for(int j=0;j<i;j++){
                    Rune other=runes[j];
                    if(other.drawing&&other.root&&Math.Abs(other.time-rune.time)<.42f&&
                       (rune.at-other.at).Mag<.91f*rune.radius)close++;
                }
                float a=1/(1+.68f*close);
                rune.Light(a);
                Fracture(rune,a,count>12||close>0);
            }
            activeRunes=count;
            return cast||count>0||beatCount>0||seek>0;
        }
    }
}
