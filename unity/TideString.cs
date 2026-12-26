using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        Transform lastCatch,anchor;
        V catchAt,catchOrigin,localAnchor,cordEnd,cordStart;
        float catchAge,cordLife,cordTime;
        bool latched,broken;
        // Read only an active hook. No target searches or speculative cast at
        // the nearest monster. On a missed callback the visible blade is safe.
        static Transform HeldTarget(PlayMakerFSM owner){
            if(!owner||!owner.isActiveAndEnabled||owner.Fsm==null)return null;
            var current=owner.Fsm.ActiveState;
            if(current==null)return null;
            var actions=current.Actions;
            if(actions==null)return null;
            for(int i=0;i<actions.Length;i++){
                var follow=actions[i] as HutongGames.PlayMaker.Actions.SeafarerHookFollow;
                if(follow==null||follow.hookTarget==null)continue;
                var obj=follow.hookTarget.Value;
                if(obj&&obj.activeInHierarchy)return obj.transform;
            }
            return null;
        }
        void Strings(PlayMakerFSM attacks,Clip c,V h,V tip,float dt,bool swing){
            bool holding=swing&&(c.Hooked||c.Tension);
            if(holding){
                if(!latched){
                    latched=true;cordTime=0;cordLife=0;anchor=null;
                }
                if(!anchor){
                    var target=HeldTarget(attacks);
                    if(!target&&lastCatch&&catchAge<.20f&&(catchAt-tip).Mag<198)target=lastCatch;
                    if(target&&target.gameObject.activeInHierarchy){
                        V pos=Room(target.position);
                        V contact=tip;
                        if(target==lastCatch&&catchAge<.20f)contact=catchAt+pos-catchOrigin;
                        else{
                            var col=target.GetComponent<Collider2D>();
                            if(col&&col.enabled){
                                Vector2 near=col.ClosestPoint(new Vector2(tip.x/64,-tip.y/64));
                                contact=new V(near.x*64,-near.y*64);
                            }
                        }
                        if((contact-tip).Mag<206){anchor=target;localAnchor=contact-pos;}
                    }
                }
                cordTime+=dt;
                cordEnd=anchor&&anchor.gameObject.activeInHierarchy?Room(anchor.position)+localAnchor:tip;
                if((cordEnd-tip).Mag>242){anchor=null;cordEnd=tip;}
                V d=Unit(tip-h);
                // Tangent to the far side of the rapier, leaving its white
                // spine clear even when the hook is flush with the point.
                V toward=cordEnd-tip;
                cordStart=toward.Mag>36?tip:h+(tip-h)*.55f;
                float tension=c.Tension?1:M.Smooth(cordTime/.119f);
                float offset=11-8*tension+2.4f*M.Wave(cordTime*12);
                Cord(cordStart,cordEnd,Across((cordEnd-cordStart).Mag>5?Unit(cordEnd-cordStart):d)*offset,.74f+.24f*tension);
                trail.Star(cordEnd,5+3*tension,33+8*M.Wave(cordTime*5),foam,.81f);
                return;
            }
            if(latched){
                latched=false;anchor=null;lastCatch=null;
                broken=swing&&c.Rip;
                cordLife=broken?.148f:c.name=="Hook Cancel"?.109f:0;
            }
            if(cordLife<=0)return;
            if(broken?!swing||!c.Rip:c.name!="Hook Cancel"){cordLife=0;return;}
            float t=1-cordLife/(broken?.148f:.109f);
            float fade=1-M.Smooth(t);
            V axis=Unit(cordEnd-cordStart),side=Across(axis);
            if(broken){
                V split=V.Mix(cordStart,cordEnd,.61f);
                float away=1-(1-t)*(1-t);
                Cord(V.Mix(cordStart,tip,away),V.Mix(split,tip,away),side*(17*fade),fade);
                Cord(cordEnd,V.Mix(split,cordEnd,away),side*(-11*fade),fade);
                for(int i=-1;i<=1;i++){
                    V pull=Unit(axis*(-1)+side*(.48f*i));
                    V at=split+pull*((i==0?67:41)*away);
                    float opacity=fade*InFront(at,at,17);
                    sparks.Facet(at,pull*(15-7*t),2.4f,pearl,i==0?foam:tide,opacity);
                }
                trail.Star(split,19*fade,axis.Bearing,foam,fade);
            }else Cord(cordStart,V.Mix(cordEnd,cordStart,t),new V(0,10+20*t),fade*.78f);
            cordLife=Math.Max(0,cordLife-dt);
        }
        void Cord(V from,V to,V bend,float opacity){
            V last=from;
            for(int i=1;i<=16;i++){
                float k=i/16f;
                V next=V.Mix(from,to,k)+bend*(4*k*(1-k));
                trail.Thread(last,next,4.3f,tide,.31f*opacity);
                Filament(last,next,1.56f,i%8==1?pearl:foam,opacity);
                last=next;
            }
        }
    }
}
