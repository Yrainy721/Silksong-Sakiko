using System;
namespace Sakiko.Live {
    internal sealed partial class DuelArt {
        bool wasGuard;
        CrossRig crossing;
        float lastCell,release;
        V knot,xAxis;
        bool after,zapCut;
        bool HasCross {get{return crossing!=null||after;}}
        void ClearCross(){
            wasGuard=false;after=false;crossing=null;lastCell=0;
            regular.Restore();charged.Restore();
        }
        void DrawCounter(CrossRig cross,bool guarding,Input u,float dt){
            if(cross!=crossing){
                if(crossing!=null){
                    crossing.Restore();
                    // Only an actual finish may carry its light into the skid.
                    // An interruption before the fourth accent simply cuts out.
                    after=cross==null&&lastCell>=11;
                    release=(lastCell-11)/28f;
                }
                if(cross!=null)after=false;
                crossing=cross;
            }
            if(cross!=null){
                float f=cross.Cell;
                lastCell=f;knot=cross.Origin;xAxis=cross.Right;zapCut=cross.zap;
                // Original animation events at cells 1, 5, 9 and 11 (28 Hz).
                // A held frame also holds the stroke, not a wall-clock timer.
                float beat=f<1?0:1-M.Smooth((f-(f>=11?11:f>=9?9:f>=5?5:1))/2.85f);
                Trace(cross.first,false,beat,f);
                Trace(cross.second,true,beat,f);
                if(f>=11)BreakCross((f-11)/28f);
            }else{
                if(guarding)GuardLight(u);
                if(after){
                    release+=dt;
                    if(release<.218f)BreakCross(release);
                    else after=false;
                }
            }
            wasGuard=guarding;
        }
        void GuardLight(Input u){
            string name=u.clip.name;
            V blade=tip-guard;
            if(blade.Mag<14)return;
            float progress=M.Sat(u.frame/u.clip.Count);
            V axis=Axis(blade),side=Across(axis);
            if(name=="Parry Stance Ground"||name=="Parry Stance"||name=="Parry Ready"){
                float set=name=="Parry Ready"?1:M.Smooth((u.frame+.22f)/2.65f);
                // A live edge on the painted steel, no contact flash for a miss.
                V mid=guard+blade*(.92f-.61f*set);
                front.Facet(mid,axis*((8+14*set)*unit),2.15f*unit,Ice,Gold,.78f*set*FaceClear(mid));
                rear.Thread(guard+side*(4*unit),tip,1.45f*unit,Lilac,.55f*set);
                rear.Thread(guard-side*(5*unit),tip,1.05f*unit,Gold,.47f*set);
            }else if(name=="Parry Clash"){
                // Strike at the strong third of the blade, below the grip.
                float t=M.Sat(u.frame/2.94f),kick=1-(1-t)*(1-t),a=1-M.Smooth(t);
                V at=guard+blade*.36f;
                V bend=Axis(side+axis*.18f);
                rear.Facet(at,bend*((52+56*kick)*unit),unit*16,Pearl,Lilac,.78f*a);
                Edge(guard,tip,14*unit,a,true,Gold);
                front.Star(at,unit*(34-23*t),blade.Bearing-19,Gold,a*FaceClear(at));
                for(int i=0;i<9;i++){
                    float seed=M.Wrap(.15f+i*.618f);
                    V dir=Axis(bend*(i%2==0?1:-1)+axis*(seed*2.7f-1.36f));
                    V p=at+dir*(unit*(7+(35+39*seed)*kick));
                    (i%3==0?rear:front).Facet(p,dir*(unit*(13-9*t)),unit*(1.7f+2*seed),
                        i%2==0?Ice:Gold,Gold,a*FaceClear(p));
                }
            }else if(name=="Parry Dash"){
                Edge(guard-forward*(96*unit),tip,17*unit,1-M.Smooth(progress),true,Lilac);
            }
        }
        void Trace(Ribbon ribbon,bool near,float beat,float f){
            V a,b;
            if(!ribbon.Endpoints(out a,out b)){ribbon.Restore();return;}
            ribbon.Tint(zapCut);
            V axis=Axis(b-a),side=Across(axis)*(near?-1:1);
            float span=(b-a).Mag;
            float k=M.Clamp(span/720,.62f,1.38f);
            int rim=zapCut&&near?Gold:Lilac;
            Edge(a,b,(16+12*beat)*k,.75f+.22f*beat,near,rim);
            // One moving bright point, on the opposite plane on alternating cuts.
            float time=M.Sat((f-(f>=11?11:f>=9?9:f>=5?5:1))/3);
            V flare=V.Mix(a,b,near?.85f-.68f*time:.12f+.68f*time);
            float bright=beat*(near?FaceClear(flare):1);
            (near?front:rear).Facet(flare,axis*(k*59),k*4.2f,Ice,Gold,bright);
            rear.Facet(V.Mix(a,b,.46f)+side*(k*15),axis*(span*.31f),k*1.9f,Gold,Pearl,.67f*beat);
            rear.Facet(V.Mix(a,b,.59f)-side*(k*21),axis*(span*.24f),k*2.3f,Pearl,Lilac,.48f*beat);
        }
        void BreakCross(float seconds){
            float t=M.Sat(seconds/.218f),a=1-M.Smooth(t);
            float open=M.Smooth((t+.065f)/.38f),r=unit*(.58f+.42f*open);
            V y=Across(xAxis);
            // The two diagonals meet in the haze centre rather than the
            // character pivot. Split the gold into four long, unequal rays.
            V one=Axis(xAxis+y*.44f),two=Axis(xAxis-y*.49f);
            Edge(knot-one*(282*r),knot+one*(227*r),26*r,a,false,Lilac);
            Edge(knot-two*(199*r),knot+two*(286*r),21*r,a,true,zapCut?Gold:Pearl);
            rear.Star(knot,r*(58-31*t),one.Bearing,Gold,a*.94f);
            for(int i=0;i<16;i++){
                V arm=i%2==0?one:two;
                float seed=M.Wrap(.38f+i*.61803f);
                V dir=Axis(arm+Across(arm)*((seed-.5f)*.49f))*(i%4<2?1:-1);
                float p=M.Sat((t-seed*.14f)/.86f);
                V at=knot+dir*((14+(106+seed*158)*p*(2-p))*unit);
                V splinter=dir*((11+seed*26)*(1-p*.7f)*unit);
                int color=i%4==1||zapCut&&i%3==0?Gold:Ice;
                float power=a*M.Smooth(9*p);
                (i%3==1?front:rear).Facet(at,splinter,(1.8f+seed*2.7f)*unit,
                    color,i%3==0?Gold:Lilac,power*FaceClear(at));
            }
        }
    }
}
