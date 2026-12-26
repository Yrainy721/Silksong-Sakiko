using System;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        // Display only on the sampled blast, never on the targeting ping.
        // The native ring remains the range cue. The decoration is a broken
        // plane of glass, with no petals or additional circular outlines.
        void Fracture(Rune b,float power,bool compact){
            float r=b.radius;
            float k=Math.Min(unit,r/58f);
            float seed=b.angle/360;
            float tilt=-82+seed*53;
            V axis=V.Ray(tilt,1);
            V split=b.at+Across(axis)*(r*(seed-.5f)*.23f);
            float time=b.time-1;
            bool hit=time>=0;
            float tight=M.Smooth((b.time-.62f)/.36f);
            float light=hit?1-M.Smooth(time/.24f):M.Smooth(b.time/.49f)*(.46f+.42f*tight);
            int tint=b.charged?Warm:Ice;
            if(light>.01f){
                // The same veins creep inward, then flare along their length.
                // Unequal lengths, angles and a displaced origin avoid a star.
                for(int i=0;i<(compact?3:5);i++){
                    float g=M.Wrap(seed+i*.4142136f);
                    float rot=i==0?0:i==1?171:i==2?64:i==3?-48:221;
                    V dir=V.Ray(tilt+rot+(g-.5f)*23,1);
                    float length=i<2?.86f:.56f+.26f*g;
                    V hinge=split+dir*(r*length);
                    float reach=hit?1:M.Smooth((b.time-.065f-i*.074f)/.61f)*(.74f+.26f*tight);
                    float width=(i<2?2.4f:1.59f)*k*(hit?1+light:1);
                    Fault(hinge,split,reach,g,width,power*light,i<2?tint:Lilac,!compact&&i!=4);
                    // The native fill can cover the rear cracks. Pick out
                    // two broken gold seams on the near plane, clear of her.
                    if(i<2&&!compact&&reach>.45f){
                        V start=V.Mix(hinge,split,.13f);
                        V kink=V.Mix(hinge,split,.39f)+Across(dir)*(r*.057f);
                        V finish=V.Mix(hinge,split,.77f);
                        float glow=power*light*FrontWeight(start,finish,6*k);
                        edge.Thread(start,kink,k*1.24f,Gold,glow*.78f);
                        edge.Thread(kink,finish,k,Ice,glow*M.Smooth((reach-.45f)/.43f));
                    }
                }
            }
            if(hit)BreakGlass(b,time,power,axis,k,compact);
            else{
                // The floating slivers reverse into the fracture just before
                // contact. Leave the centre open so enemy tells stay visible.
                for(int i=0;i<(compact?3:6);i++){
                    float g=M.Wrap(seed+.618034f*i);
                    V dir=V.Ray(tilt+137.5f*i+g*33,1);
                    V p=b.at+dir*(r*(.7f+.19f*g-.32f*tight));
                    V side=Across(dir);
                    float t=M.Smooth((b.time-.08f*i)/.51f);
                    p+=side*(r*(1-t)*.21f);
                    V sliver=Axis(dir*(.6f+tight)+side*(1.2f-1.7f*tight))*(r*(.053f+.09f*g));
                    Mirror(p,sliver,4.8f*k,g+t*.4f+tight*.35f,t*power*(.54f+.38f*tight),
                           b.charged?Gold:Ice,false);
                }
            }
        }
        void Fault(V root,V end,float reach,float seed,float width,float a,int hue,bool fork){
            if(reach<=.001f)return;
            V diff=end-root;
            V notch=Across(diff)*((seed<.45f?-1:1)*(.047f+.12f*seed));
            V p=root;
            for(int j=0;j<4;j++){
                float t=M.Sat(reach*4-j);
                if(t<=0)break;
                V q=j==0?root+diff*.29f+notch*.45f:
                    j==1?root+diff*.52f-notch*.62f:
                    j==2?root+diff*(.57f+.13f*seed)+notch*.39f:end;
                q=V.Mix(p,q,t);
                float w=width*(.55f+j*.18f);
                glass.Thread(p,q,w*2.64f,Ebony,a*.69f);
                glass.Thread(p,q,w,hue,a);
                if(j==1&&fork&&reach>.5f){
                    V tip=q+(diff*.16f+notch*1.57f)*M.Smooth((reach-.5f)*3.4f);
                    V split=Across(Axis(tip-q))*w;
                    Strip(glass,q,tip,split,split*.08f,Ice,Blue,a,a*.39f,.89f);
                }
                p=q;
            }
        }
        void BreakGlass(Rune b,float age,float a,V axis,float k,bool compact){
            // Collider-on is the only source of the hot white impact. Its
            // after-image is shorter than the debris and stays inside the hit.
            float flash=1-M.Smooth(age/.138f);
            float t=M.Sat(age/.61f),fade=1-M.Smooth(t);
            float r=b.radius;
            int metal=b.charged?Gold:Ice;
            if(flash>.006f){
                V side=Across(axis);
                float snap=M.Smooth(age/.059f);
                V centre=b.at;
                V edge0=axis*(r*(.78f+.2f*snap));
                V wing=side*(r*(.28f-.18f*snap));
                glass.Band(centre-edge0,centre+edge0,centre+wing,centre+wing,Ice,Glass,
                           a*flash,a*flash,.09f);
                glass.Band(centre+edge0,centre-edge0,centre-wing,centre-wing,Warm,Indigo,
                           a*flash,a*flash,.16f);
                glass.Facet(centre,edge0,k*(6+7*flash),Ice,metal,flash*a);
                V split=Axis(side-axis*.32f)*(r*(.54f+.21f*snap));
                glass.Facet(centre,split,5.9f*k,Ice,Gold,a*flash);
                float show=FrontWeight(centre-split,centre+split,k*4);
                if(show>.01f)edge.Facet(centre,split,2.8f*k,Ice,metal,show*flash*a*.96f);
            }
            for(int i=0;i<(compact?6:12);i++){
                float g=M.Wrap(.618034f*i+.074f+b.angle/360);
                float u=M.Wrap(.414214f*i+.25f);
                float dt=M.Sat((t-.071f*u)/(1-.071f*u));
                float speed=1-(1-dt)*(1-dt)*(1-dt);
                V d=V.Ray(b.angle+137.508f*i+g*31,1);
                V dir=Axis(d+axis*((i%2==0?1:-1)*.36f));
                float distance=r*(.27f+speed*(.5f+.61f*g));
                V p=b.at+dir*distance+new V(0,r*(.46f*t*t-.12f*t));
                float length=r*(.08f+.113f*u)*(1-.64f*t);
                V line=V.Ray(dir.Bearing+(i%2==0?1:-1)*(9+dt*(72+153*g)),length);
                if(dt<.43f){
                    V tail=p-dir*(distance*.46f);
                    V w=Across(dir)*(k*(2+g*5));
                    Strip(glass,tail,p,w*.15f,w,Ice,Glass,0,a*(1-dt/.43f)*.82f,.26f);
                }
                bool near=i%3==1;
                Mirror(p,line,k*(4+g*8)*(1-t*.72f),g+dt*(.8f+u),a*fade,
                       i%4==0?Gold:metal,near);
                if(!compact&&i%4==0){
                    V pt=p+line;
                    glass.Star(pt,k*(13-9*t),b.angle+112*dt,Gold,a*fade*.91f);
                }
            }
        }
    }
}
