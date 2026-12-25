using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        // Read the hero's three exact object references, never an enemy's
        // similarly named projectile. Extra slots let an old volley finish.
        readonly Claw[] claws=new Claw[6];
        static readonly string[] pins={"Projectile A","Projectile B","Projectile C"};
        float clawSearch;
        int tracking;
        void ResetClaws(){
            for(int i=0;i<claws.Length;i++)claws[i].Clear();
            clawSearch=0;tracking=0;
        }
        void FindClaws(){
            var fsm=owner.silkSpecialFSM;
            if(!fsm||fsm.FsmVariables==null)return;
            for(int slot=0;slot<3;slot++){
                var v=fsm.FsmVariables.FindFsmGameObject(pins[slot]);
                GameObject go=v==null?null:v.Value;
                if(!go||!go.activeInHierarchy)continue;
                bool found=false;
                Claw free=null;
                foreach(var c in claws){
                    if(c.root==go){found=true;break;}
                    if(!c.root&&(free==null||!c.Fading))free=c;
                }
                if(!found&&free!=null)free.Attach(go,slot);
            }
        }
        bool Claws(bool cast,Input u,MeshRenderer layer,Texture2D page,int main,float dt){
            if(!cast&&clawSearch<=0&&tracking==0)return false;
            if(cast){
                clawSearch=.24f;
                float focus=M.Smooth(u.frame/3.3f)*(1-M.Smooth((u.frame-3.3f)/3.5f));
                if(focus>.01f){
                    V c=V.Mix(hand,palm,.44f);
                    glass.Star(c,unit*(9+focus*24),u.frame*11,Gold,focus);
                    for(int i=-1;i<=1;i++){
                        V ray=V.Ray(-90+i*50,1);
                        glass.Facet(c+ray*(unit*(46-18*focus)),ray*(18*unit),2.8f*unit,Ice,Lilac,focus);
                    }
                }
            }
            if(clawSearch>0){FindClaws();clawSearch-=dt;}
            tracking=0;
            for(int i=0;i<claws.Length;i++){
                Claw c=claws[i];
                c.Draw(layer,page,main,dt);
                if(c.root||c.Fading)tracking++;
            }
            return tracking>0||clawSearch>0;
        }
        sealed class Claw : Track {
            internal readonly Flight steel;
            tk2dSprite sprite;
            tk2dSpriteAnimator animator;
            MeshRenderer native;
            int index;
            bool shooting,armed,visible,spent;
            float age,flash=1,fall=1;
            V handle,oldTip,flashAt,flashAxis,fadeAt,fadeAxis;
            const float Life=.128f;
            struct Trail {internal float t;internal V p;}
            readonly Trail[] samples=new Trail[25];
            int count;
            internal bool Fading {get{return count!=0||flash<.146f||fall<.183f;}}
            internal Claw(OvertureArts target,Bank bank,int main,int i):base(target){
                steel=new Flight(bank,main);index=i%3;
            }
            internal void Attach(GameObject obj,int slot){
                if(!obj.name.StartsWith("Hornet Finger Blade",StringComparison.Ordinal))return;
                var body=Part<tk2dSprite>(obj.transform,"Sprite");
                var hit=Part<DamageEnemies>(obj.transform,"Enemy Damager");
                if(!body||!hit||!obj.transform.Find("Forward Marker Parent/Forward Marker"))return;
                Clear();index=slot;
                sprite=body;animator=body.GetComponent<tk2dSpriteAnimator>();
                native=body.GetComponent<MeshRenderer>();
                if(!animator||!native||animator.CurrentClip!=null&&animator.CurrentClip.name=="Finger Blade Burst"){
                    Clear();return;
                }
                age=0;Listen(obj,hit);
            }
            internal override void Release(){
                steel.Return();base.Release();
                sprite=null;animator=null;native=null;armed=shooting=visible=spent=false;
            }
            internal void Clear(){
                Release();count=0;fall=flash=1;
            }
            void End(){
                if(visible){
                    // Cold dissolving fragments on terrain or timeout.
                    // Only DamagedEnemyGameObject can create the gold cut.
                    fadeAt=V.Mix(at,handle,.33f);fadeAxis=axis;fall=0;
                }
                Release();
            }
            internal void Draw(MeshRenderer layer,Texture2D atlas,int main,float dt){
                if(ReferenceEquals(root,null)&&!Fading)return;
                Age(dt);
                if(!root||!root.activeInHierarchy||!native||!sprite||!animator)End();
                else{
                    var clip=animator.CurrentClip;
                    string n=clip==null?null:clip.name;
                    if(n=="Finger Blade Burst"){
                        // The hero keeps the three references during burst.
                        // Keep the slot until recycle to prevent re-attaching
                        // a blade and erasing its last few trail samples.
                        if(visible){fadeAt=V.Mix(at,handle,.33f);fadeAxis=axis;fall=0;}
                        visible=armed=shooting=false;spent=true;
                        steel.Return();
                    }
                    else if(!native.enabled||!native.gameObject.activeInHierarchy||n==null){
                        steel.Return();
                    }else{
                        bool rise=n=="Finger Blade Appear"||n=="Finger Blade Appear Zap";
                        bool ready=n=="Finger Blade Idle"||n=="Finger Blade Idle Zap";
                        bool aim=n=="Finger Blade Antic"||n=="Finger Blade Antic Zap";
                        bool fire=n=="Finger Blade Fire"||n=="Finger Blade Fire Zap";
                        if(!rise&&!ready&&!aim&&!fire)End();
                        else{
                            charged=n.EndsWith(" Zap",StringComparison.Ordinal);
                            if(spent||rise&&shooting){
                                count=0;flash=fall=1;age=0;
                                visible=shooting=armed=spent=false;
                            }
                            age+=dt;
                            RenderSword(layer,atlas,main,rise,aim,fire);
                        }
                    }
                }
                Comet();
                if(flash<.146f)Launch(flash/.146f);
                if(fall<.183f)Dissolve(fall/.183f);
            }
            void RenderSword(MeshRenderer layer,Texture2D atlas,int main,bool rise,bool aim,bool fire){
                int frame=animator.CurrentFrame;
                float growth=rise?M.Smooth((frame-5.6f-index*.43f)/5.5f):1;
                Color32 tint=sprite.VertexColor;
                if(growth<=.002f||tint.a==0){steel.Return();return;}
                float weight=fire?1:aim?.95f:.73f;
                tint.a=(byte)(tint.a*weight*M.Smooth(growth*2.5f));
                if(!fire){tint.r=(byte)(tint.r*.91f);tint.g=(byte)(tint.g*.90f);}
                Transform tr=sprite.transform;
                float length=.69f+.31f*growth;
                V head=Room(tr.TransformPoint(new Vector3(-102f/64,0,0)));
                V tail=Room(tr.TransformPoint(new Vector3((204*length-102)/64,0,0)));
                if((tail-head).Mag<6||(tail-head).Mag>440){steel.Return();return;}
                bool throughFace=art.bodyPresent&&Distance(art.face,tail,head)<58*art.unit;
                bool behind=throughFace||(!fire&&index!=1);
                if(!steel.Claw(native,layer,atlas,tint,length,behind))return;
                visible=true;
                at=head;axis=Axis(head-tail);handle=tail+axis*((head-tail).Mag*.174f);
                float k=art.unit;
                float alpha=tint.a/255f;
                float light=M.Wave(.5f*M.Sat((age-.235f-index*.052f)/.26f));
                float charge=aim?.72f+.28f*M.Smooth(frame/2f):fire?.48f:light;
                StrikeInk ink=behind?art.wake:art.edge;
                float glint=alpha*(behind?1:art.ClearAt(handle));
                ink.Star(handle,(6+16*charge)*k,axis.Bearing+19,Gold,glint);
                if(!fire){
                    // A short luminous socket around the existing gilded guard.
                    V y=Across(axis);
                    art.wake.Facet(handle,y*((16+15*charge)*k),k*5,Gold,Glass,charge*.64f);
                    art.wake.Facet(V.Mix(handle,head,.5f),(head-handle)*.5f,
                        k*(6+6*charge),Pearl,Glass,alpha*(.4f+.31f*charge));
                    if(aim||rise)art.wake.Star(head,(8+7*charge)*k,axis.Bearing,Ice,alpha);
                }else{
                    if(!shooting){
                        flashAt=armed?oldTip:handle;flashAxis=axis;flash=0;count=0;
                        if(armed&&(oldTip-at).Mag<288)Insert(oldTip-axis*((head-tail).Mag*.82f));
                    }
                    Insert(handle);
                    ink.Facet(V.Mix(at,handle,.11f),axis*(21*k),k*2.8f,Ice,
                              charged?Gold:Lilac,alpha*(behind?1:art.ClearAt(at)));
                    art.wake.Facet(V.Mix(at,handle,.45f),(at-handle)*.54f,
                                   10*k,Pearl,Glass,alpha*.68f);
                }
                oldTip=head;armed=aim;shooting=fire;
            }
            void Age(float dt){
                flash+=dt;fall+=dt;
                int keep=0;
                for(int j=0;j<count;j++){
                    Trail b=samples[j];b.t+=dt;
                    if(b.t<Life)samples[keep++]=b;
                }
                count=keep;
            }
            void Insert(V p){
                if(count>0){
                    float gap=(samples[count-1].p-p).Mag;
                    if(gap<1.3f)return;
                    if(gap>396)count=0;
                }
                if(count==samples.Length){
                    Array.Copy(samples,1,samples,0,samples.Length-1);count--;
                }
                samples[count++]=new Trail{p=p};
            }
            void Comet(){
                if(count<2)return;
                float k=art.unit;
                V prev=new V(),width=new V(),silk=new V(),spine=new V();
                float power=0;
                for(int i=0;i<count;i++){
                    V at=samples[i].p;
                    V y=Across(Axis(samples[Math.Min(i+1,count-1)].p-samples[Math.Max(i-1,0)].p));
                    float t=samples[i].t/Life;
                    float a=(1-M.Smooth(t))*(i==0?0:1);
                    float span=k*(.4f+8.3f*a);
                    V w=y*span;
                    V offset=at+y*(k*(12+10*M.Wave(t*.71f+index*.27f))*M.Wave(t*.5f));
                    V thread=at-y*(span*.83f);
                    if(i>0){
                        art.wake.Band(prev,at,at+w*2.4f,prev+width*2.4f,
                                      Pearl,Glass,power*.8f,a*.8f,.018f);
                        art.wake.Band(prev,at,at-w*1.4f,prev-width*1.4f,
                                      Ice,Blue,power*.68f,a*.68f,.028f);
                        Strip(art.wake,prev,at,width*.178f,w*.178f,Ice,Lilac,power,a,.88f);
                        art.wake.Thread(silk,offset,k*1.68f,charged?Warm:Gold,.68f*(power+a)*.5f);
                        art.wake.Thread(spine,thread,k*1.25f,Pearl,.47f*(power+a)*.5f);
                    }
                    prev=at;width=w;silk=offset;spine=thread;power=a;
                }
            }
            void Launch(float t){
                float a=1-M.Smooth(t),k=art.unit;
                V y=Across(flashAxis);
                for(int j=-1;j<=1;j+=2){
                    V dir=Axis(y*j-flashAxis*(.34f+t*.6f));
                    V p=flashAt+dir*(k*(10+t*49));
                    art.wake.Facet(p,dir*(k*(24-14*t)),k*4,Ice,Gold,a);
                }
                art.wake.Star(flashAt,k*(22-17*t),flashAxis.Bearing,Gold,a);
            }
            void Dissolve(float t){
                float k=art.unit;
                for(int i=0;i<6;i++){
                    float s=M.Wrap(.32f+i*.618f);
                    V v=Axis(fadeAxis*(s-.29f)+Across(fadeAxis)*(i%2==0?.58f:-.58f));
                    V p=fadeAt+v*((7+50*t)*k)+new V(0,21*t*t*k);
                    art.wake.Facet(p,v*(k*(6+7*s)*(1-t*.79f)),2.8f*k,Pearl,Glass,.8f*(1-M.Smooth(t)));
                }
            }
        }
    }
}
