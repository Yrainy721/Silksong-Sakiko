using System;
namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        const int Midnight=0x17152b, Velvet=0x35203c, Wine=0x8f304a, Champagne=0xf7ce8a;
        struct Petal {
            internal V at;
            internal float size,angle,roll,alpha;
            internal bool front;
        }
        readonly Petal[] roses=new Petal[16];
        float driftAge,petalPull,petalThrow,petalPhase;
        bool drifting,haveRoses;
        int roseCast;
        // Uneven lobes, notched lip and a turned-under edge. The fold is
        // foreshortened around the vein, never a scale on the whole sprite.
        static readonly V[] contour={
            new V(-1,.04f),new V(-.60f,-.41f),new V(-.14f,-.76f),
            new V(.48f,-.81f),new V(.91f,-.56f),new V(.96f,-.19f),
            new V(.77f,.03f),new V(.89f,.31f),new V(.56f,.67f),
            new V(-.04f,.69f),new V(-.57f,.39f),new V(-1,.04f)
        };
        float StormClear(V p){
            float body=((p-center)*(1/unit)).Mag;
            return FaceClear(p)*M.Smooth((body-39)/36)*M.Smooth(((p-hand).Mag/unit-12)/18);
        }
        void Rose(Petal r){
            float alpha=r.alpha*(r.front?StormClear(r.at):.87f);
            if(alpha<.018f)return;
            StrikeInk ink=r.front?near:far;
            float tilt=M.Cos(r.roll),flip=M.Wave(r.roll);
            V x=V.Ray(r.angle,r.size),y=Across(x);
            V basePt=r.at+x*(-.23f)+y*(.12f*flip),prev=r.at-x;
            float breadth=.11f+.89f*Math.Abs(tilt);
            for(int j=1;j<contour.Length;j++){
                V v=contour[j];
                V next=r.at+x*v.x+y*(v.y*breadth+.21f*flip*(v.x+1)*(v.x+.12f));
                bool turn=j>=4&&j<=8;
                int rim=turn?(tilt>0?Wine:0x67314b):j<4?0x55446a:Velvet;
                ink.Band(prev,next,basePt,basePt,rim,Midnight,alpha,alpha,1);
                if(turn||j==3)
                    ink.Thread(prev,next,r.size*(j==6?.101f:.066f),Champagne,alpha*(turn?.88f:.48f));
                prev=next;
            }
            ink.Facet(basePt+x*.36f,x*.45f+y*(.08f*flip),r.size*.084f,
                      tilt>0?0xd96068:0x987ba3,Velvet,.72f*alpha);
        }
        void SwirlRoses(V target,float radius,float w,float opacity,float fold,float beat,float dt,bool prep){
            // Integrate the pull and the kick independently from the damage
            // sphere. No new positions are selected on a held or repeated cell.
            petalPull=M.Mix(petalPull,fold,M.Response(dt,24));
            petalThrow=M.Mix(petalThrow,beat,M.Response(dt,beat>petalThrow?38:14));
            petalPhase+=dt*(.94f+.68f*petalThrow-.46f*petalPull);
            if(!haveRoses)roseCast=(roseCast+1)%193;
            for(int i=0;i<roses.Length;i++){
                float seed=M.Wrap(i*.618034f+roseCast*.286f);
                float f=M.Wrap(i*.414214f+.17f),z=M.Wrap(i*.754877f);
                float phase=seed+petalPhase*(.63f+f*.59f)*(i%5==2?-1:1);
                float depth=M.Wave(phase+.16f);
                float orbit=.55f+.33f*z+.066f*M.Wave(phase*2+f);
                orbit=Math.Min(.96f,orbit*(1-.62f*petalPull)+.37f*petalThrow);
                V axis=V.Ray(-58+131*f,1);
                V aim=target+(axis*M.Cos(phase)+Across(axis)*(M.Wave(phase)*(.56f+.36f*z)))*(radius*orbit);
                Petal p=roses[i];
                p.at=haveRoses?V.Mix(p.at,aim,M.Response(dt,33+12*f+19*petalThrow)):aim;
                p.front=depth>0;
                p.roll=f+petalPhase*(1.25f+1.36f*z);
                p.angle=phase*360+82+49*M.Wave(p.roll)+85*f;
                p.size=w*(7.4f+6.5f*f)*(1+.26f*depth);
                p.alpha=opacity*(.80f+.17f*z)*(.31f+.69f*M.Smooth(Math.Abs(depth)*4));
                if(prep)p.alpha*=M.Smooth((stormTime-.075f*z)/.115f);
                roses[i]=p;Rose(p);
            }
            haveRoses=true;
        }
        void ReleaseRoses(){
            if(!haveRoses)return;
            haveRoses=false;drifting=true;driftAge=0;
        }
        void FallRoses(float dt){
            if(!drifting)return;
            driftAge+=dt;
            if(driftAge>=.74f){drifting=false;return;}
            for(int i=0;i<roses.Length;i++){
                Petal p=roses[i];
                float f=M.Wrap(i*.618034f+.21f);
                float t=driftAge/(i%4==0?.56f+.18f*f:.105f+.09f*f);
                if(t>=1)continue;
                float sway=M.Wave(driftAge*1.7f+f);
                p.at+=new V(sway*32+(f-.5f)*69,19+86*driftAge+9*f)*(unit*dt);
                p.angle+=dt*(65+88*sway);p.roll+=dt*(.82f+f);
                roses[i]=p;p.alpha*=1-M.Smooth(t);
                Rose(p);
            }
        }
    }
}
