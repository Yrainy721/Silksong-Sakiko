using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class DuelArt {
        enum Source { Cross, Charged, Dash, Dart }
        sealed class Wire {
            internal readonly Source kind;
            DuelArt parent;
            DamageEnemies sensor;
            internal Wire(Source source){kind=source;}
            internal void Listen(DuelArt art,DamageEnemies source){
                Detach();sensor=source;parent=art;
                if(sensor)sensor.DamagedEnemyGameObject+=Hit;
            }
            internal void Detach(){
                parent=null;
                if(sensor)sensor.DamagedEnemyGameObject-=Hit;
                sensor=null;
            }
            // The damager already filters failed/blocked responses. Never
            // change a response, or let our code interrupt other listeners.
            void Hit(GameObject target){
                if(parent==null||parent.fault!=null||!sensor)return;
                SakikoMotion.ObserveHit(target);
                try{parent.Contact(kind,target);}
                catch(Exception e){parent.fault=e;}
            }
        }
        struct Impact {
            internal V at,dir;
            internal float age,strength;
            internal int id;
            internal Source kind;
            internal bool finish,zap;
        }
        readonly Impact[] impacts=new Impact[12];
        int impactCount;
        static V Closest(V a,V b,V p){
            V axis=b-a;V delta=p-a;
            float along=delta.x*axis.x+delta.y*axis.y;
            return a+axis*M.Sat(along/Math.Max(1,axis.x*axis.x+axis.y*axis.y));
        }
        void Contact(Source kind,GameObject target){
            if(!target||!owner||!owner.gameObject.activeInHierarchy||impactCount==impacts.Length)return;
            int id=target.GetInstanceID(),simultaneous=0;
            for(int i=0;i<impactCount;i++){
                Impact old=impacts[i];
                if(old.age<.028f)simultaneous++;
                // One enemy can have several hurtboxes. Allow later true
                // pulses, but never draw the same event twice in hit-stop.
                if(old.id==id&&old.kind==kind&&old.age<.035f)return;
            }
            if(simultaneous>=5)return;
            var surface=target.GetComponent<Collider2D>();
            bool valid=surface&&surface.isActiveAndEnabled;
            V at=Room(valid?surface.bounds.center:target.transform.position);
            V now=Room(owner.transform.position),from=now;
            if(!((at-now).Mag<1792))return;
            bool isDart=kind==Source.Dart;
            V dir=forward.Mag>.5f?forward:new V(owner.transform.localToWorldMatrix.m00<0?1:-1,0);
            bool finish=false;
            if(isDart){
                // A fast dash can pass the target between LateUpdate calls.
                // Use the weapon segment plus the unrendered physics step.
                from=Closest(center,tip+(now-center),at);
                if(rushing)dir=rushAxis;
            }else if(kind!=Source.Dash){
                CrossRig rig=kind==Source.Charged?charged:regular;
                if(rig.Playing){
                    float f=rig.Cell;
                    finish=f>=10.45f;
                    dir=rig.Right;
                    V side=Across(dir);
                    dir=Axis(dir+side*((f<4||f>=8&&f<10.45f)?.55f:-.55f));
                    from=rig.Origin;
                    // Select the closest visible cut. Blank interleaved art
                    // cells keep the genuine hit and use the crossing axis.
                    V a,b;
                    float distance=float.MaxValue;
                    for(int i=0;i<2;i++){
                        if(!(i==0?rig.first:rig.second).Endpoints(out a,out b))continue;
                        V p=Closest(a,b,at);
                        if((p-at).Mag>=distance)continue;
                        from=p;distance=(p-at).Mag;
                    }
                }
            }
            if(valid){
                Vector2 v=surface.ClosestPoint(new Vector2(from.x/64,-from.y/64));
                at=new V(v.x*64,-v.y*64);
            }
            if(!((at-now).Mag<1632))return;
            impacts[impactCount++]=new Impact{at=at,dir=dir,id=id,kind=kind,finish=finish,
                zap=kind==Source.Charged||isDart&&rushZap,strength=1f/(1+.18f*simultaneous)};
        }
        void DrawImpacts(float dt){
            for(int i=impactCount-1;i>=0;i--){
                Impact b=impacts[i];bool pierce=b.kind==Source.Dart;
                float t=b.age/(pierce?.181f:b.finish?.187f:.112f);
                if(t>=1){impacts[i]=impacts[--impactCount];continue;}
                float fade=(1-M.Smooth(t))*b.strength;
                float bright=fade*NearClear(b.at);
                float extent=t*(2-t);
                V x=b.dir,y=Across(x),at=b.at;
                float k=unit*(b.finish?1.38f:pierce?1.16f:1);
                int rim=b.zap?Gold:Lilac;
                // A rear flash still reads if the target overlaps the face.
                rear.Facet(at,x*((33+22*extent)*k),k*13,Ice,rim,.67f*fade);
                if(pierce){
                    V slice=Axis(y-x*.51f);
                    float split=M.Smooth((t-.085f)/.49f);
                    ImpactSlash(at+x*(k*12*extent),x*((51-29*t)*k),k*4,Gold,bright);
                    ImpactSlash(at,slice*((11+35*split)*k),k*(4-2*t),rim,bright);
                    hits.Star(at,k*(20-13*t),slice.Bearing+14,Gold,bright);
                }else{
                    float tear=M.Smooth(t/.35f);
                    ImpactSlash(at,x*((38+15*extent)*k),k*4.9f,rim,bright);
                    ImpactSlash(at,y*((11+22*tear)*k),k*3.4f,Gold,bright);
                    hits.Star(at,k*(22-16*t),x.Bearing+23,Gold,bright);
                }
                int pieces=b.finish?10:pierce?8:5;
                for(int j=0;j<pieces;j++){
                    float seed=M.Wrap(j*.618034f+(b.id&15)*.07f);
                    V dir=pierce?Axis(x*(j==4?-.64f:1)+y*((j%2==0?1:-1)*(.23f+1.72f*seed))):
                        Axis((j%2==0?x:y)*(j%4<2?1:-1)+y*(.69f*seed-.42f));
                    V point=at+dir*((8+extent*(18+34*seed))*k)+new V(0,t*t*k*8);
                    float strength=fade*NearClear(point);
                    hits.Facet(point,dir*(k*(5+8*seed)*(1-.72f*t)),k*(1.5f+seed*1.87f),
                        j%3==0?Gold:Ice,rim,strength);
                }
                impacts[i].age+=dt;
            }
        }
        void ImpactSlash(V at,V span,float width,int rim,float alpha){
            // A long glint can have its centre clear of the face while one
            // end still overlaps. Put that slash wholly behind the player.
            V a=at-span,b=at+span;
            bool safe=FaceClear(Closest(a,b,face))>.8f&&
                (crossing!=null||(Closest(a,b,hand)-hand).Mag>17*unit);
            (safe?hits:rear).Facet(at,span,width,Ice,rim,alpha);
        }
    }
}
