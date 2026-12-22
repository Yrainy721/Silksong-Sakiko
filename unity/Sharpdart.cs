using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class DuelArt {
        struct TrailPoint {internal V p;internal float age;}
        readonly TrailPoint[] trail=new TrailPoint[36];
        readonly Stage.DartEcho[] echoes={new Stage.DartEcho(),new Stage.DartEcho()};
        int trailCount,sample;
        bool rushing,rushZap,drawing;
        V rushAxis,releaseAt,lastEcho,loadAt;
        float launch=1,sinceEcho;
        bool HasDart {
            get{return rushing||trailCount>0||launch<.165f||echoes[0].Live||echoes[1].Live;}
        }
        void ClearDart(){
            rushing=drawing=rushZap=false;trailCount=sample=0;launch=1;
            for(int i=0;i<echoes.Length;i++)echoes[i].Hide();
        }
        void DrawDart(bool silk,Input u,Stage stage,MeshRenderer layer,Texture2D page,int main,float dt){
            string name=silk?u.clip.name:null;
            bool wind=name=="Silk Charge Antic"||name=="Silk Charge Antic Zap";
            bool drive=name=="Silk Charge"||name=="Silk Charge Zap";
            if(!silk&&!HasDart){drawing=false;return;}
            for(int i=0;i<echoes.Length;i++)echoes[i].Tick(dt,layer.transform.position,unit);
            launch+=dt;sinceEcho+=dt;
            AgeTrail(dt);
            if(wind){
                rushZap=name=="Silk Charge Antic Zap";
                loadAt=center;
                Gather(M.Sat(u.frame/u.clip.Count));
            }
            if(drive){
                if(!rushing){
                    rushAxis=forward.Mag>.5f?forward:new V(u.face,0);
                    rushZap=name=="Silk Charge Zap";
                    // Include motion between the last wind-up and first live
                    // frame. Never extrapolate the blade beyond a wall.
                    releaseAt=guard;
                    if(drawing&&(loadAt-center).Mag<320)releaseAt+=loadAt-center;
                    launch=0;trailCount=0;sample=0;
                    Insert(releaseAt);
                }
                if(!rushing||(sinceEcho>=.046f&&(center-lastEcho).Mag>62*unit)){
                    echoes[sample].Take(stage,layer,page,main,rushZap);
                    sample=1-sample;lastEcho=center;sinceEcho=0;
                }
                Insert(tip);
                PointLight(M.Sat(u.frame/u.clip.Count));
            }
            if(trailCount>=2)Tear();
            if(launch<.165f)ReleaseWave(launch/.165f);
            drawing=wind;rushing=drive;
        }
        void Gather(float t){
            float tension=M.Smooth(t*1.43f);
            V blade=tip-guard;
            if(blade.Mag<14)return;
            V side=Across(Axis(blade));
            V node=guard+blade*(.24f+.72f*tension);
            float alpha=M.Smooth(t*4);
            for(int j=0;j<4;j++){
                float sign=j%2==0?-1:1;
                float height=(18+j*8)*(1-.79f*tension)*unit;
                V last=guard;
                float a=0;
                for(int i=1;i<=12;i++){
                    float s=i/12f;
                    float pulse=M.Wave(s*.5f);
                    V p=V.Mix(guard,node,s)-forward*(unit*(1-s)*(46+j*17))+
                        side*(sign*height*pulse*(.68f+.32f*M.Cos(.55f*s+.37f*j+t*.26f)));
                    float b=alpha*pulse*(j==0?.85f:.59f);
                    V w=side*((1.2f+.49f*(j%2))*unit);
                    if(i>1)Strip(rear,last,p,w,w,j==1?Gold:Pearl,Lilac,a,b,.44f);
                    last=p;a=b;
                }
            }
            Edge(guard,node,unit*8,alpha*.72f,true,rushZap?Gold:Lilac);
            front.Star(node,unit*(6+12*tension),blade.Bearing-19,Gold,alpha*FaceClear(node));
        }
        void PointLight(float t){
            V blade=tip-guard;
            if(blade.Mag<15)return;
            V x=Axis(blade),y=Across(x);
            float a=1-.23f*t;
            // The bright point is the projected white sword tip itself.
            // The cones open towards the skirt, leaving that point clear.
            Edge(guard,tip,unit*13,a,true,rushZap?Gold:Pearl);
            for(int i=-1;i<=1;i+=2){
                V outer=guard-x*(unit*65)+y*(i*unit*(38+12*t));
                V inner=guard-x*(unit*123)+y*(i*unit*(15+8*t));
                rear.Band(tip,outer,inner,tip,Ice,Lilac,a*.78f,.12f,.16f);
                rear.Facet(V.Mix(tip,outer,.53f),(tip-outer)*.49f,unit*2.25f,
                    rushZap&&i<0?Gold:Pearl,Lilac,a*.89f);
            }
            front.Star(tip,unit*(18-6*t),blade.Bearing+9,Gold,a*FaceClear(tip));
        }
        void ReleaseWave(float t){
            V y=Across(rushAxis);
            float spread=t*(2-t),fade=1-M.Smooth(t);
            // A single split pressure bow, pinned to the launch. Its two
            // ends peel apart after the player has already passed through.
            for(int j=-1;j<=1;j+=2){
                V last=releaseAt,normal=new V();
                float a=0;
                for(int i=0;i<=14;i++){
                    float s=i/14f;
                    V at=releaseAt+rushAxis*((5+spread*28-s*s*(31+spread*78))*unit)
                             +y*(j*(5+spread*23+s*(38+spread*62))*unit);
                    float w=M.Wave(.5f*s);
                    V breadth=rushAxis*((1+w*13)*unit);
                    float b=fade*(.18f+.76f*w);
                    if(i>0){
                        rear.Band(last,at,at-breadth,last-normal,Pearl,Lilac,a,b,.025f);
                        Strip(rear,last,at,normal*.13f,breadth*.13f,Ice,j>0?Gold:Lilac,a,b,.86f);
                    }
                    normal=breadth;last=at;a=b;
                }
                for(int i=0;i<5;i++){
                    float z=M.Wrap(.19f+i*.618f+j*.11f);
                    V dir=Axis(rushAxis*(-.46f-z)+y*(j*(.35f+z*.6f)));
                    V pos=releaseAt+dir*((12+(57+96*z)*spread)*unit);
                    rear.Facet(pos,dir*((10+17*z)*(1-.7f*t)*unit),unit*(1.45f+2.5f*z),
                        i==1?Gold:Ice,Lilac,fade);
                }
            }
        }
        void AgeTrail(float dt){
            int keep=0;
            for(int i=0;i<trailCount;i++){
                TrailPoint p=trail[i];p.age+=dt;
                if(p.age<.205f)trail[keep++]=p;
            }
            trailCount=keep;
        }
        void Insert(V p){
            if(trailCount>0){
                V delta=p-trail[trailCount-1].p;
                if(delta.Mag<.32f*unit)return;
                if(delta.Mag>448||delta.x*rushAxis.x+delta.y*rushAxis.y<-24*unit)trailCount=0;
                else if(trailCount>1&&(p-trail[trailCount-2].p).Mag<13*unit)trailCount--;
            }
            if(trailCount==trail.Length){
                Array.Copy(trail,1,trail,0,--trailCount);
            }
            trail[trailCount++]=new TrailPoint{p=p};
        }
        void Tear(){
            V y=Across(rushAxis);
            // A pair of lips, not a second projectile. The centre opens
            // after the point goes through and the older edge dissolves.
            for(int sign=-1;sign<=1;sign+=2){
                V prev=new V(),outer=new V(),half=new V();
                float a=0,shine=0;
                for(int i=0;i<trailCount;i++){
                    TrailPoint point=trail[i];
                    float t=point.age/.205f;
                    float s=i/(float)(trailCount-1);
                    float spread=M.Wave(.5f*t);
                    float taper=M.Smooth(s*6)*M.Smooth((1-s)*6);
                    float z=M.Wave(.54f*s+.18f*sign+.4f*t);
                    V at=point.p+y*((1.5f+(14+4*z)*spread*taper)*unit*sign);
                    V lip=at+y*(sign*unit*(5+15*taper)*(1-.57f*t));
                    V w=y*((.7f+1.76f*taper)*unit);
                    float b=(1-M.Smooth(t))*(.26f+.74f*taper);
                    float lit=b*(sign<0?1:NearClear(at));
                    if(i>0){
                        rear.Band(prev,at,lip,outer,Pearl,Blue,a*.7f,b*.7f,.03f);
                        Strip(sign<0?rear:front,prev,at,half,w,Ice,
                            rushZap||sign>0?Gold:Lilac,shine,lit,.76f);
                    }
                    prev=at;outer=lip;half=w;a=b;shine=lit;
                }
            }
        }
    }
}
