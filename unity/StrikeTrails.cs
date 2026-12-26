using System;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        // Time, not draw count, determines the length of the afterimage.
        // Travel is measured along this single cut, so torn edges and flecks
        // stay in place when the frame rate changes or contact freezes time.
        struct Mark {
            internal V tip,guard;
            internal float age,power,travel;
        }
        struct Edge {
            internal V tip,inward;
            internal float alpha,width,age,distance;
            internal V At(float f){return tip+inward*(width*f);}
        }
        readonly Mark[] run=new Mark[40];
        Clip lastStroke;
        float lastFrame,face,life,travel;
        int runCount,path;
        bool quick,hunt,moon,rage,charge,wheel;
        const int pearl=0xfffefa,ice=0xc0eaff,blue=0x8ebaf0,lilac=0xd9d3ff;
        const int mist=0xe8dfff,iris=0xb1a2e8,gold=0xffcf82,champagne=0xffe8b8;
        static V Unit(V v){return v*(1/Math.Max(.001f,v.Mag));}
        static V Across(V v){return new V(-v.y,v.x);}
        void AgeTrail(float dt){
            for(int j=0;j<runCount;j++){
                run[j].age+=dt;
                if(run[j].age>=life){runCount=j;break;}
            }
        }
        void Stroke(Input u,V guard,V tip,float pressure,float dt){
            Clip c=u.clip;
            bool spin=c.wheel!=null;
            bool frenzy=set==Crest.Rage||c.crest==Crest.Rage||c.route==12;
            bool diving=c.crest==Crest.Hunter&&c.route==4;
            if(c!=lastStroke||face*u.face<0||frenzy!=rage||!spin&&!diving&&u.frame+.23f<lastFrame){
                runCount=0;travel=0;
                quick=c.crest==Crest.Wanderer;hunt=c.crest==Crest.Hunter;moon=c.crest==Crest.Reaper;
                rage=frenzy;wheel=spin;path=c.route;charge=path==9;
                goldStroke=0;
                life=quick?(charge?.087f:.069f):wheel?.058f:moon?(charge?.163f:.139f):hunt?.088f:rage?.086f:.076f;
                if(PointArt)life=set==Crest.Architect?.069f:charge||path>=18?.128f:.089f;
                if(SpellBlade)life=set==Crest.Shaman?.064f:charge||path==16?.129f:.104f;
            }
            face=u.face;lastStroke=c;lastFrame=u.frame;
            if(moon&&u.score.arc&&!u.score.Attack)GoldSwing(u,guard,tip,ref pressure);
            AgeTrail(dt);
            float power=M.Smooth((pressure-.045f)/.66f);
            if(power<.012f||(tip-guard).Mag<26)return;
            // A plunge or straight thrust can be parallel to its own trail.
            // Follow the blade itself with two facets converging at the tip.
            if(hunt&&(diving||path==7))HunterPoint(guard,tip,power,diving);
            // The dash and recoil stab have little transverse movement.
            // A single taper is visible even when two samples coincide.
            if(quick&&(path==7||path==8||path==10)){
                V axis=Unit(guard-tip),normal=Across(axis);
                V from=tip+axis*Math.Min(59,(guard-tip).Mag*.54f);
                float side=path==8?-1:1;
                trail.Band(from+normal*(5*side),tip,tip,from+normal*(2*side),
                    pearl,lilac,.18f*power,.90f*power,.44f);
                trail.Facet(tip+axis*12,axis*9,1.8f,pearl,champagne,power*.84f);
            }
            if(runCount>0&&run[0].age==0)return;
            if(runCount>0){
                float dist=(tip-run[0].tip).Mag;
                // Never connect a teleport or two separate charged cuts.
                if(dist>330||run[0].age>.058f){runCount=0;travel=0;}
                else{
                    if(dist<1.35f||dt==0)return;
                    travel+=dist;
                }
            }
            runCount=Math.Min(run.Length,runCount+1);
            for(int j=runCount-1;j>0;j--)run[j]=run[j-1];
            run[0]=new Mark{tip=tip,guard=guard,travel=travel,power=power};
        }
        void HunterPoint(V guard,V tip,float power,bool diving){
            V v=guard-tip,axis=Unit(v),normal=Across(axis);
            float length=Math.Min(v.Mag*.73f,diving?108:86);
            for(int i=-1;i<=1;i+=2){
                float offset=(diving?12:8)*i;
                V root=tip+axis*(i==1?length:length*.78f)+normal*offset;
                V bevel=tip+axis*(length*.37f)+normal*(offset*.58f);
                V apex=tip+axis*2;
                trail.Band(root,bevel,bevel-normal*(i*4.8f),root-normal*(i*1.7f),
                           ice,blue,.04f,.78f*power,.21f);
                trail.Band(bevel,apex,apex,bevel-normal*(i*4.8f),
                           pearl,i==1?ice:champagne,.86f*power,.98f*power,.31f);
                // One warm bevel running into the silver point. Keep both
                // rails inside the existing tip, even with an extended nail.
                if(i<0)trail.Thread(V.Mix(bevel,root,.23f),apex,1.45f,gold,.85f*power);
                trail.Facet(root+normal*(3*i),axis*(i==1?7:4),2.25f,pearl,i==1?ice:gold,.71f*power);
            }
        }
        Edge Slice(V tip,V guard,float distance,float age,float power){
            float alive=M.Sat(1-age/life);
            float alpha=power*M.Smooth(alive)*(quick?.79f:wheel?.52f:moon?.83f:.91f);
            V inward=Unit(guard-tip);
            float width=quick?10.5f:moon?31:hunt?14:rage?26:21;
            if(moon&&goldStroke!=0)width=goldStroke==4?52:goldStroke==3?49:goldStroke==2?36:44;
            if(charge)width*=1.19f;
            if(wheel)width*=.58f;
            width=Math.Min(width,(tip-guard).Mag*.33f);
            width*=(.28f+.72f*power)*(.34f+.66f*alive);
            if(PointArt)width*=set==Crest.Architect?.58f:.82f;
            else if(!quick&&!moon&&!hunt){
                // Broken inner edge, smooth outer reach. Vary by distance
                // instead of a fresh random value on each LateUpdate.
                float tooth=M.Wrap(distance/43);
                width*=.76f+.55f*tooth*tooth+.13f*M.Wave(distance/21);
            }
            return new Edge{tip=tip,inward=inward,width=width,alpha=alpha,age=age,distance=distance};
        }
        void Seam(Edge a,Edge b,float outer,float inner,int core,int rim,float opacity,float taper){
            trail.Band(a.At(outer),b.At(outer),b.At(inner),a.At(inner),
                       core,rim,opacity*a.alpha,opacity*b.alpha,taper);
        }
        // Keep glints pinned to the distance swept. Compute both ends of
        // each seam independently so slow motion never exposes a gap.
        void Glaze(Edge a,Edge b,float inset,float breadth,float period,float opacity){
            float x=.5f+.5f*M.Wave(a.distance/period+.13f);
            float y=.5f+.5f*M.Wave(b.distance/period+.13f);
            float u=inset+.035f*x,v=inset+.035f*y;
            trail.Band(a.At(u),b.At(v),b.At(v+breadth*(.44f+.56f*y)),
                       a.At(u+breadth*(.44f+.56f*x)),gold,champagne,
                       a.alpha*opacity*(.34f+.66f*x),b.alpha*opacity*(.34f+.66f*y),.78f);
        }
        // Keep the outer white line readable. The red cut widens on the
        // irregular inside edge, with its points fixed to swept distance.
        void BeastEdge(Edge a,Edge b){
            float redStart=wheel?.29f:.31f;
            float redEnd=wheel?(rage?.77f:.62f):rage?.72f:.55f;
            Seam(a,b,redStart,redEnd,rage?BeastInk.scarlet:BeastInk.blood,
                 BeastInk.garnet,wheel?.88f:1,.89f);
            if(wheel)return;
            // A second, tapered edge gives a sawtooth silhouette as the
            // blade rakes back. No new particles or per-frame noise.
            float period=rage?47:61;
            float x=M.Wrap(a.distance/period),y=M.Wrap(b.distance/period);
            float ax=x*x*(rage?.27f:.35f),by=y*y*(rage?.27f:.35f);
            trail.Band(a.At(redEnd),b.At(redEnd),b.At(redEnd+by),a.At(redEnd+ax),
                       BeastInk.garnet,BeastInk.scarlet,a.alpha*.83f,b.alpha*.83f,.43f);
            Glaze(a,b,.218f,.078f,89,.87f);
            if(rage)Seam(a,b,.46f,.535f,BeastInk.ember,BeastInk.scarlet,.86f,.65f);
            else Seam(a,b,.63f,.72f,pearl,champagne,.61f,.21f);
        }
        void DrawSection(Edge a,Edge b){
            if(moon&&goldStroke!=0){HarvestSeam(a,b);return;}
            if(PointArt){PointSeam(a,b);return;}
            if(quick){
                // Narrow, continuous point with a champagne inlay. Keep the
                // return stroke separate even during a rapid double cut.
                Seam(a,b,.02f,1,ice,lilac,.52f,.025f);
                Seam(a,b,0,.235f,pearl,ice,.98f,.64f);
                Glaze(a,b,.38f,.12f,146,.80f);
                return;
            }
            int tone=moon?lilac:hunt?ice:mist;
            int shade=hunt?blue:iris;
            // The native arc sets the reach. Keep a continuous porcelain
            // edge and a light, transparent wash entirely inside it.
            Seam(a,b,.025f,1,tone,shade,moon?.58f:.50f,.04f);
            Seam(a,b,0,moon?.18f:hunt?.30f:.27f,pearl,tone,.99f,.66f);
            if(moon){
                Seam(a,b,.24f,.51f,0xf9f5ff,lilac,.46f,.10f);
                Glaze(a,b,.46f,.085f,194,.86f);
                if(!charge){
                    // Only the middle of the wake carries the second arc.
                    // Its ends taper as the blade advances.
                    float u=M.Sat(a.age/life),v0=M.Sat(b.age/life);
                    float s=4*u*(1-u),t=4*v0*(1-v0);
                    trail.Band(a.At(.82f-.18f*s),b.At(.82f-.18f*t),b.At(.82f),a.At(.82f),
                        pearl,lilac,.66f*s*a.alpha,.66f*t*b.alpha,.12f);
                }
                if(charge){
                    // A short staff tucked inside the charged moon only.
                    // Do not add notation to ordinary cuts or idle poses.
                    for(int i=0;i<5;i++){
                        float offset=.65f+i*.075f;
                        Seam(a,b,offset,offset+.019f,0xf2dbbd,lilac,.16f,.73f);
                    }
                }
            }else if(hunt){
                Glaze(a,b,.30f,.14f,129,.90f);
                // A series of tapered ice facets on the inner side.
                float x=.5f+.5f*M.Wave(a.distance/78f);
                float y=.5f+.5f*M.Wave(b.distance/78f);
                trail.Band(a.At(.58f),b.At(.58f),b.At(.63f+.32f*y),a.At(.63f+.32f*x),
                    pearl,blue,.67f*x*a.alpha,.67f*y*b.alpha,.12f);
            }else{
                BeastEdge(a,b);
            }
            if(wheel)return;
            // Scatter fixed, evenly spaced fragments along the edge. Each
            // distance boundary belongs to precisely one pair of samples.
            float step=moon?63:hunt?40:51;
            int id=(int)(a.distance/step);
            if(id<=0||b.distance>=id*step)return;
            float f=(a.distance-id*step)/Math.Max(.01f,a.distance-b.distance);
            float age=M.Mix(a.age,b.age,f),v=age/life;
            V dir=Unit(a.tip-b.tip);
            V n=Unit(V.Mix(a.inward,b.inward,f));
            V p=V.Mix(a.tip,b.tip,f)+n*(3+(id%3)*3+12*v)-dir*(6*v);
            float opacity=M.Mix(a.alpha,b.alpha,f);
            if(moon){
                trail.Star(p,3.5f+1.5f*(id%2),22+v*38,id%3==1?gold:pearl,.75f*opacity);
                if(charge&&id==3){
                    // One tiny, quiet note following the curve of the staff.
                    V note=V.Mix(a.tip,b.tip,f)+n*(.81f*M.Mix(a.width,b.width,f));
                    trail.Facet(note,dir*3.5f,2.7f,0xffdeac,pearl,opacity*.26f);
                    trail.Thread(note+dir*2,note+dir*2-n*9,1,0xffe4b7,.23f*opacity);
                }
            }else{
                if(hunt){
                    V shard=Unit(dir+n*.56f);
                    trail.Facet(p,shard*6,2.5f,pearl,id%3==1?gold:ice,opacity*.87f);
                    if(id%3==1)trail.Facet(p+n*4-dir*6,shard*3.5f,1.4f,pearl,ice,opacity*.70f);
                }else{
                    // Taper in the direction of the tear. The extra facet
                    // sits behind the lead tooth, never beyond the hitbox.
                    V cut=Unit(dir-n*.48f);
                    float len=(path==7?12:9)+(rage?3:0);
                    V basePoint=p+n*4;
                    bool ruby=rage||id%3!=1;
                    trail.Facet(basePoint,cut*len,3.2f,ruby?BeastInk.scarlet:pearl,
                        ruby?BeastInk.garnet:gold,opacity*.97f);
                    if((rage||path==7||path==1||path==2)&&id%2==1)
                        trail.Facet(basePoint+n*6-dir*5,cut*(len*.71f),2.1f,
                            rage?BeastInk.ember:pearl,rage?BeastInk.blood:champagne,opacity*(rage?.88f:.63f));
                }
            }
        }
        void DrawTrail(){
            // Interpolate the rotating blade in polar space to avoid taking a
            // chord through the player's face on a very fast sweep.
            Mark a=run[0];
            Edge prev=Slice(a.tip,a.guard,a.travel,a.age,a.power);
            for(int j=1;j<runCount;j++){
                Mark b=run[j];
                V va=a.tip-a.guard,vb=b.tip-b.guard;
                float angle=va.Bearing,turn=M.Delta(angle,vb.Bearing);
                int steps=Math.Min(14,1+(int)Math.Max((a.travel-b.travel)/17,Math.Abs(turn)/12));
                for(int i=1;i<=steps;i++){
                    float t=(float)i/steps;
                    V h=V.Mix(a.guard,b.guard,t);
                    V point=i==steps?b.tip:h+V.Ray(angle+t*turn,M.Mix(va.Mag,vb.Mag,t));
                    Edge next=Slice(point,h,M.Mix(a.travel,b.travel,t),
                        M.Mix(a.age,b.age,t),M.Mix(a.power,b.power,t));
                    DrawSection(prev,next);
                    prev=next;
                }
                a=b;
            }
        }
    }
}
