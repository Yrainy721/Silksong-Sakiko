using System;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        // The initial cell draws in towards the animated gloves. The second
        // hand is on the far side of the dress, so its wind-up lives behind
        // the character. Only the glint sits over the near hand.
        void GatherSilk(Motion actor,float t,bool repeat){
            V glove=Project(actor.GripCentre);
            V palm=Project(actor.FreeHand);
            float pull=repeat?M.Wave(t*.5f):M.Smooth(t);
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
            float beat=(beatIndex%2==0?-31:42);
            for(int side=0;side<2;side++){
                float age=(shockAge-side*.021f)/(side==0?.168f:.147f);
                if(age<0||age>=1)continue;
                float run=1-(1-age)*(1-age)*(1-age);
                float fade=(1-M.Smooth((age-.33f)/.67f))*alpha;
                float span=side==0?126:89;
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
                    if(side==0)k*=FaceClear(p);
                    float breadth=Math.Min(.052f*radius,w*(side==0?13:9));
                    V inside=axis*(blade*breadth),outer=axis*(blade*w*4.5f);
                    if(j>0){
                        pen.Band(prev,p,p-inside*2.9f,prev-inset*2.9f,Lilac,Blue,last*.74f,k*.74f,0);
                        pen.Band(prev,p,p-inside,prev-inset,Ice,BurstEdge(side,zap),last,k,.61f);
                        pen.Band(prev,p,p+outer,prev+glow,Pearl,Lilac,last*.59f,k*.59f,0);
                        V one=prev-inset*1.51f,two=p-inside*1.51f;
                        Strip(pen,one,two,glow*.19f,outer*.19f,side==0?Gold:Ice,Lilac,last*.83f,k*.83f,.8f);
                    }
                    if(j==21){
                        pen.Star(p,unit*(side==0?13:9),axis.Bearing+90,Gold,k*.94f);
                        pen.Facet(p,Across(axis)*(19*unit),2.23f*unit,Ice,Gold,k);
                    }
                    prev=p;inset=inside;glow=outer;last=k;
                }
            }
        }
        static int BurstEdge(int side,bool charged){
            return charged?0xffe7b1:side==0?0xd6d9ff:Lilac;
        }
    }
}
