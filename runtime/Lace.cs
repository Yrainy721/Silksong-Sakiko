using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Adda spans the waist and the fingers. Addb3..6 form a different
        // weighted panel suspended below Addb. They share the pinch, not a
        // pendulum. All angles below are absolute offsets from the rest curve.
        int laceTop,laceMiddle,laceLower,pleatId;
        Swing laceCrown,laceBelly,laceBorder,laceScallop,pleat;
        V oldPin;
        Mat pleatShift;
        float laceWeight;
        void IndexLace(){
            laceTop=I("F_R_Dress_Addb3");laceMiddle=I("F_R_Dress_Addb4");
            laceLower=I("F_R_Dress_Addb5");pleatId=I("F_R_Dress_Adda4");
            M.Check(data.parent[laceTop]==trimId&&data.parent[laceMiddle]==laceTop&&
                    data.parent[laceLower]==laceMiddle&&data.parent[laceEnd]==laceLower&&
                    data.parent[pleatId]==I("F_R_Dress_Adda2"),"lace chain");
        }
        void DrapeLace(Input u,V center,V pin,float dt,bool init){
            // Subtract torso motion from the hand signal. Body acceleration
            // and vertical air drag already enter via liningFlow and clothRise.
            V relative=pin-center;
            bool turn=!init&&u.face*before.face<0;
            float strength=(1-.85f*SongRelease)*(1-.51f*current.seat);
            if(turn){
                // Reflect the suspended motion, never the authored rest
                // angle or the attachment. The tight seam barely twists.
                laceCrown.Reflect(0,7);laceBelly.Reflect(0,13);
                laceBorder.Reflect(0,18);laceScallop.Reflect(0,20);
            }
            if(init||turn)oldPin=relative;
            V trail=relative-oldPin;
            oldPin=V.Mix(oldPin,relative,M.Response(dt,16));
            float hand=M.Clamp(.91f*trail.x+.26f*trail.y,-8,8);
            float lift=M.Clamp(clothRise,-16,18);
            // A rising pin pulls the panel down. Near the apex the outside
            // scallops fan out, then continue moving after the hips settle.
            float wind=.86f*liningFlow+.23f*hem-.80f*lift+hand+5*edgeRipple-3*bankDrift;
            wind+=8.4f*water.wake-5.7f*water.lace-3*water.swell;
            if(water.lace!=0)wind+=2.7f*water.lace*M.Wave(.75f*clock-.14f);
            // The held side works as a short chain below the fingers.
            // Feed the lining's earlier impulse into its belly, and the
            // slower turnaround into the border. Never move the pinch.
            float air=OuterLift,side=BorderSwing;
            wind+=4.1f*side-2.9f*air;
            // The pin stays fixed to the lifting fingers during the whole turn.
            wind+=3.6f*Flutter-2.2f*PanelLoad-4.1f*WheelLoad+.14f*lagAngle;
            wind+=4.3f*recoilCloth.lining+3.1f*recoilCloth.hem-2.7f*recoilCloth.lift;
            float turnOut=8*current.twirl+current.flare*.28f;
            float drag=M.Clamp((wind-turnOut)*strength,-23,23);
            float root=laceCrown.Follow(.35f*drag,7.45f,.85f,dt,init);
            float mid=laceBelly.Follow(.66f*drag+.53f*root,5.35f,.71f,dt,init);
            float rim=laceBorder.Follow(.75f*mid+.46f*drag+(2.3f*side-1.8f*air+extraLace)*strength,4.48f,.65f,dt,init);
            laceScallop.Follow(.84f*rim+.35f*drag,4.04f,.62f,dt,init);
            laceWeight=1-.78f*SongRelease;
            // Adda4 is the single interior control weighted into the loose
            // return fold. Its weight vanishes at BOTH ends of the span.
            float drape=M.Clamp((43-relative.Mag)*.29f+trail.y*.53f-lift*.19f,-5,6);
            float sag=pleat.Follow((drape-1.3f*air)*strength-2.1f*water.belt,5.6f,.79f,dt,init);
            pleatShift=new Mat{a=1,d=1,x=-.19f*mid*laceWeight,y=sag*laceWeight};
        }
        float LaceBend(int id){
            float turn=id==laceTop?laceCrown.x:id==laceMiddle?laceBelly.x:
                id==laceLower?laceBorder.x:laceScallop.x;
            float distal=id==laceTop?0:id==laceMiddle?.19f:id==laceLower?.54f:1;
            turn=turn*(1-.24f*distal*drift.dampSkirt)+distal*drift.lace;
            return laceWeight*M.Clamp(turn,-28,28);
        }
    }
}
