using System;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        // The initial cell draws in towards the animated gloves. The second
        // hand is on the far side of the dress, so its wind-up lives behind
        // the character. Only the glint sits over the near hand.
        void GatherSilk(Motion actor,float t,bool repeat){
            V glove=Project(actor.StormGrip);
            V palm=Project(actor.FreeHand);
            float pull=M.Smooth(t);
            float alpha=(repeat?.79f:1)*M.Smooth(t/.24f);
            for(int i=0;i<5;i++){
                bool front=i%2==0;
                V knot=front?glove:palm;
                StrikeInk pass=front?near:far;
                float seed=M.Wrap(i*.618034f);
                float a=132*i+90*pull;
                float reach=unit*(repeat?155:107)*(1-.66f*pull)*(.73f+.27f*seed);
                // The tail spirals in faster than the leading point. A
                // tapered strip approaches the sleeve without drawing a ring.
                V prev=knot,width=new V();
                float last=0;
                for(int j=1;j<=15;j++){
                    float v=j/15f;
                    V radial=V.Ray(a-v*(63+88*seed),1);
                    V p=knot+radial*(reach*v);
                    float fade=M.Smooth((1-v)/.64f)*M.Smooth(v/.16f);
                    float light=alpha*fade*(.55f+.42f*pull)*FaceClear(p);
                    V n=Across(Axis(p-prev))*(unit*(.54f+1.05f*fade));
                    Strip(pass,prev,p,width*3.8f,n*3.8f,Lilac,Blue,last*.32f,light*.32f,.07f);
                    Strip(pass,prev,p,width,n,Pearl,i==0?Gold:Lilac,last,light,.74f);
                    prev=p;width=n;last=light;
                }
                float spin=M.Wrap(t*1.18f+seed);
                V dir=V.Ray(a-(1-spin)*(63+88*seed),1);
                V spark=knot+dir*((1-spin)*reach);
                pass.Facet(spark,dir*(unit*5.2f),1.9f*unit,Ice,Gold,
                           alpha*M.Wave(.5f*spin)*FaceClear(spark));
            }
            float glow=alpha*pull*FaceClear(glove);
            near.Star(glove,unit*(5+8*pull),19-41*t,Gold,glow);
            near.Facet(glove,new V(19*unit*pull,0),unit*2.1f,Ice,Lilac,glow*.79f);
        }

        // One long oblique cut and its shorter reply travel along the live
        // boundary. Both have a leading tip, a deep inner bevel and empty
        // space outside the arc. The answer starts slightly later and on
        // the opposite depth plane, rather than lighting a solid disc.
        void BreakOut(V focus,float radius,float alpha,float w,bool zap,float facing){
            float mirror=facing<0?-1:1;
            float beat=(beatIndex%2==0?-31:42)+17*M.Wave(beatIndex*.381966f);
            GoldShock(focus,radius,alpha,w,beat,mirror);
            for(int side=0;side<2;side++){
                float age=(shockAge-side*.034f)/(side==0?.172f:.139f);
                if(age<0||age>=1)continue;
                float run=1-(1-age)*(1-age)*(1-age);
                float fade=(1-M.Smooth((age-.33f)/.67f))*alpha;
                float span=side==0?143:83;
                float head=beat+side*182+run*(side==0?103:74);
                float push=(.58f+.4f*run)*radius;
                StrikeInk pen=side==0?near:far;
                V prev=new V(),inset=new V(),glow=new V();
                float last=0;
                for(int j=0;j<=24;j++){
                    float u=j/24f;
                    float theta=head-span*(1-u)*(.48f+.52f*run);
                    V axis=V.Ray(theta,1);axis.x*=mirror;
                    float swoop=1-(1-u)*(1-u)*.23f;
                    V p=focus+axis*(push*swoop);
                    float blade=M.Smooth(u/.61f)*M.Smooth((1-u)/.23f);
                    float k=fade*M.Smooth(u/.42f)*M.Smooth((1-u)/.12f);
                    if(side==0)k*=StormClear(p);
                    float breadth=Math.Min(.094f*radius,w*(side==0?19:12));
                    V inside=axis*(blade*breadth),outer=axis*(blade*w*4.5f);
                    if(j>0){
                        pen.Band(prev,p,p-inside*2.6f,prev-inset*2.6f,0x888ad6,Midnight,last*.73f,k*.73f,0);
                        pen.Band(prev-inset*.69f,p-inside*.69f,p-inside*1.43f,prev-inset*1.43f,
                                 Midnight,0x463360,last*.94f,k*.94f,.68f);
                        pen.Band(prev,p,p-inside,prev-inset,0xfffdf4,BurstEdge(side,zap),last,k,.88f);
                        pen.Band(prev,p,p+outer,prev+glow,Pearl,Lilac,last*.59f,k*.59f,0);
                        V one=prev-inset*1.51f,two=p-inside*1.51f;
                        Strip(pen,one,two,glow*.26f,outer*.26f,side==0?Champagne:Ice,Gold,last*.89f,k*.89f,.80f);
                    }
                    if(j==21){
                        pen.Star(p,unit*(side==0?13:9),axis.Bearing+90,Gold,k*.94f);
                        pen.Facet(p,Across(axis)*(19*unit),2.23f*unit,Ice,Gold,k);
                    }
                    prev=p;inset=inside;glow=outer;last=k;
                }
                // An offset, broken seam hangs briefly in the wake of each
                // passing arc. Its branch never reaches beyond the hit sphere.
                if(run>.25f)RivenWake(pen,focus,radius,w,beat+side*182,mirror,age,side==0,alpha);
            }
        }
        void RivenWake(StrikeInk ink,V focus,float radius,float w,float start,float mirror,float age,bool front,float alpha){
            float gain=alpha*M.Smooth((age-.09f)/.19f)*(1-M.Smooth((age-.62f)/.38f));
            float progress=M.Smooth((age-.08f)/.62f);
            V last=new V();
            for(int j=0;j<=15;j++){
                float u=j/15f;
                V dir=V.Ray(start-36+u*89,1);dir.x*=mirror;
                float tooth=.019f*M.Wave(j*.4142f+beatIndex*.37f);
                V p=focus+dir*(radius*(.64f+.15f*u+tooth));
                if(j>0&&j!=6&&j!=12){
                    float a=gain*M.Smooth((progress-u+.13f)/.13f)*(front?StormClear(p):.7f);
                    ink.Thread(last,p,4.1f*w,Midnight,.9f*a);
                    ink.Thread(last,p,1.14f*w,Champagne,.92f*a);
                    if(j==4||j==10){
                        V point=last-dir*(.084f*radius)+Across(dir)*(w*5);
                        ink.Thread(last,point,w*1.45f,Gold,a*.74f);
                        ink.Facet(point,dir*(5*w),2*w,Ice,Wine,a);
                    }
                }
                last=p;
            }
        }
        // A fast broken pressure wave behind the body. Its maximum extent
        // stays inside the native sphere, even for a fresh repeat.
        void GoldShock(V focus,float radius,float alpha,float w,float beat,float mirror){
            float t=M.Sat(shockAge/.142f);
            if(t>=1)return;
            float fly=1-(1-t)*(1-t)*(1-t);
            float opacity=alpha*(1-M.Smooth((t-.21f)/.79f))*(beatIndex==0?1:.82f);
            for(int i=0;i<7;i++){
                float seed=M.Wrap(.618034f*i+.38f*beatIndex);
                float r=radius*(.19f+fly*(.65f+.095f*seed));
                float phase=beat+51*i+16*seed+24*fly;
                V prev=new V(),inner=new V();
                float last=0;
                for(int j=0;j<=7;j++){
                    float u=j/7f;
                    V ray=V.Ray(phase+u*(19+22*seed),1);ray.x*=mirror;
                    V tip=focus+ray*(r*(.96f+.04f*u));
                    float taper=M.Wave(.5f*u);
                    V edge=tip-ray*(w*(3+8*seed)*(1-.60f*fly)*taper);
                    float k=opacity*taper;
                    if(j>0){
                        far.Band(prev,tip,edge,inner,0xfffbdf,0xffb144,last,k,.71f);
                        far.Thread(prev,tip,1.6f*w,0xffe6a4,k);
                    }
                    if(j==5&&i%2==0)far.Star(tip,(7+6*seed)*w,phase,Gold,k);
                    prev=tip;inner=edge;last=k;
                }
            }
        }
        static int BurstEdge(int side,bool charged){
            return charged?0xffc463:side==0?0xffd580:0xe3d6fa;
        }
    }
}
