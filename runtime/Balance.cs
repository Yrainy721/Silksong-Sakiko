using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        float loadSide,loadReach,travelWeight;
        V kneeL,kneeR;
        float frontPush,rearPush,frontLift;
        // All displacements are in the character plane. Only the artwork
        // moves. In particular, neither the stride clock nor the support shoe
        // is dragged after the pelvis.
        void Balance(bool walking,bool turn,float dt,bool init){
            Style q=current;
            float amount=walking?M.Smooth((Math.Abs(q.wind)+Math.Abs(q.skew))/4f):0;
            float left=1-M.Smooth(q.left.y/16),right=1-M.Smooth(q.right.y/16);
            float weight=1f/Math.Max(1,left+right);
            float pressure=(left-right)*weight;
            float target=M.Clamp((left*q.left.x+right*q.right.x)*weight*.048f,-1.9f,1.9f);
            float f=init?1:M.Response(dt,32);
            if(turn)loadReach=-loadReach;
            travelWeight=M.Mix(travelWeight,amount,f);
            loadSide=M.Mix(loadSide,pressure*amount,f);
            loadReach=M.Mix(loadReach,target*amount,f);
        }
        void Trunk(V w,out Mat pelvis,out Mat chest,out V center){
            Style q=current;
            float bend=M.Clamp(q.lean,-24,26);
            float rocker=loadSide*1.8f+q.skew*.19f+airHip*5.3f;
            // The waist carries both sockets. Lean into the support, then
            // counter-rotate the rib cage a little against the driving hip.
            center=w+q.shift+new V(loadReach,(.35f*loadSide-.55f)*travelWeight);
            if(q.seat>0)center=V.Mix(center,SeatPivot,q.seat);
            // Swing the pelvis with the rear hip during the flying stride.
            // Keep the chest and gaze independent of the skirt and boots.
            pelvis=Mat.Map(w,center,q.lean*.17f+bend*(.21f*travelWeight)+rocker+34*q.pounce,1);
            chest=Mat.Map(w,center,q.lean-.46f*rocker,1);
        }
        static float EaseLimit(float x,float cap,float width){
            if(x<=cap-width)return x;
            if(x>=cap+width)return cap;
            float t=(cap+width-x)/(2*width);
            return cap-width*t*t;
        }
        static V ProjectKnee(V mid,V socket,V ankle,V waist){
            // Flexion has a depth component in this 3/4 view. A purely planar
            // 2-link IK can send a folded thigh through the bodice as the shoe
            // passes the waist. Foreshorten the thigh in depth, keeping the
            // ankle fixed. Blend into the unconstrained hinge on extension.
            V p=mid-waist,shoe=ankle-waist;
            float low=M.Smooth((shoe.y-27)/30);
            float lead=M.Smooth((shoe.x-19)/35);
            float outer=24+2.2f*low+3f*lead;
            float reach=socket.x-waist.x;
            float x=EaseLimit(p.x,Math.Min(outer,reach+26.8f+2f*lead),7);
            x=-EaseLimit(-x,25+2*low,7);
            float minHeight=18.7f+2.8f*low+1.5f*lead;
            float y=-EaseLimit(-p.y,-minHeight,5);
            float dx=x-reach;
            float relaxed=(float)Math.Sqrt(Math.Max(0,34*34-dx*dx));
            y+=M.Smooth((shoe.y-35)/29)*Math.Max(0,relaxed-y)*.86f;
            return waist+new V(x,y);
        }
        // Contacts on the inner skirt. Follow a lifting knee immediately, then
        // let each edge drop away over its own short release. Both legs can
        // brush the panel, regardless of which leg is currently in front.
        static void PushPanel(V knee,ref float x,ref float back,ref float up){
            float height=M.Smooth((36-knee.y)/17);
            float outwards=M.Smooth((knee.x-8)/18);
            x=Math.Max(x,outwards*(.53f+.47f*height));
            back=Math.Max(back,M.Smooth((-knee.x-6)/17));
            up=Math.Max(up,height*(.4f+.6f*outwards));
        }
        void DressContact(V waist,float dt,bool init){
            float x=0,back=0,up=0;
            PushPanel(kneeL-waist,ref x,ref back,ref up);
            PushPanel(kneeR-waist,ref x,ref back,ref up);
            float release=init?1:M.Response(dt,20);
            frontPush=Math.Max(x,M.Mix(frontPush,x,release));
            rearPush=Math.Max(back,M.Mix(rearPush,back,release));
            frontLift=Math.Max(up,M.Mix(frontLift,up,release));
        }
        void OverKnees(V waist,Mat roll){
            // The overskirt and both blue ribbons are cut from separate meshes.
            // Evaluate the same displacement field at their seam. Never move
            // the belt, the held lace or a weapon vertex to hide a leg.
            for(int id=52;id<=54;id++){
                V[] points=data.layers[id].xy;
                for(int i=0;i<points.Length;i++){
                    V q=points[i];
                    if(Pitched)q=new V(roll.a*q.x+roll.b*q.y,roll.c*q.x+roll.d*q.y);
                    q-=waist;
                    float hemDepth=M.Smooth((q.y+5)*.036f);
                    float lead=M.Smooth((q.x+22)/49),side=M.Smooth((-q.x-3)/23);
                    float raise=M.Smooth((q.x+10)/38);
                    float dx=(9.1f*frontPush*lead-6.3f*rearPush*side);
                    float dy=-(5.3f*frontLift*raise+1.45f*rearPush*side);
                    // Front pleats open less than the long back layers.
                    // Hold the centre over both upper legs even in a turn.
                    float outer=M.Smooth((Math.Abs(q.x)-13)/24);
                    dx+=outer*((q.x<0?-1:1)*6.8f*skirtAir-1.6f*bankDrift);
                    dy-=outer*(2.3f*skirtAir+1.1f*edgeRipple);
                    // The front edge follows the liner at reduced amplitude.
                    // The centre still covers the thigh under the bent knee.
                    dx+=outer*(Math.Sign(q.x)*1.85f*OuterLift-1.2f*BorderSwing);
                    dy-=outer*1.05f*OuterLift;
                    dx+=outer*(Math.Sign(q.x)*(1.74f*PanelLoad+2.1f*WheelLoad)-1.2f*Flutter);
                    dy-=outer*.95f*PanelLoad;
                    dx+=outer*(Math.Sign(q.x)*3.4f*water.belt-2.1f*water.side);
                    dy-=outer*1.9f*water.belt;
                    points[i]+=roll.XY(dx,dy)*hemDepth;
                }
            }
        }
    }
}
