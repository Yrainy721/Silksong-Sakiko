using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Small hand-held silhouettes only. Native projectile, fishing
        // line, trap, arc, target and hit renderers keep their own lifecycle.
        // Insert behind the glove, in the original dynamic draw.
        void CombatProp(Motion state,Color32 tint){
            baseColor=tint;
            baseColor.a=(byte)(tint.a*M.Smooth(state.PropSize*2));
            float k=state.Extension,scale=.62f+.38f*state.PropSize;
            float angle=state.ToolType==Act.Cannon?state.CannonPitch(Muzzle(k),scale,displayY):state.PropAngle;
            item=Mat.Map(new V(0,-1),state.GripCentre,angle,scale);
            // Receiver, socket and kick all share the same solved tool frame.
            // The hand is streamed immediately afterwards, over the grip.
            ToolSocket(state,baseColor);
            switch(state.ToolType){
                case Act.Cannon:
                    Gun(k,state.ToolLoad);break;
                case Act.Injector:case Act.Siphon:
                    Pump(state.ToolType==Act.Siphon,state.Venom,k,state.VisualInput.clip.name=="Extractor Extracting",state.ToolBeat);break;
                case Act.Brew:
                    Strip(outline,14,-7,0,11,0);Strip(blue,11,-6,0,10,0);
                    Strip(outline,9,8,0,20,0);Strip(gold,6,8,0,19,0);
                    Strip(light,2,16,-4,16,4);Jewel(0xa2e2ee,7,0,5,5);
                    Strip(silver,1.7f,2,-4,9,-4);break;
                case Act.Web:
                    Strip(outline,14,-4,0,20,0);Strip(night,10,-3,0,19,0);
                    Strip(gold,3,12,-6,12,6);
                    for(int i=-1;i<=1;i+=2){
                        Strip(outline,4,16,4*i,27,8*i);Strip(silver,2,16,4*i,27,8*i);
                    }
                    Jewel(blue,19,0,6,4);Jewel(silver,19,0,3,2);break;
                case Act.Rod:
                    Strip(outline,5,-13,0,27,0);Strip(gold,2.3f,-12,0,27,0);
                    Jewel(outline,26,0,9,6);Jewel(silver,26,0,7,4);
                    Jewel(blue,25,0,4,2);Strip(gold,3,18,-5,18,5);break;
                case Act.Trap:{
                    // Lower the feet in the hand, then leave the housing on
                    // its support plane while the fingers lift and reclose.
                    float latch=M.Smooth((k-.70f)/.30f);
                    V g=state.GripCentre;
                    float floor=Motion.Floor-displayY-3;
                    float foot=M.Mix(g.y+12+6*k,floor,latch);
                    float x=M.Mix(g.x,29,latch);
                    item=Mat.Map(new V(),new V(x,foot),0,1);
                    float w=10+4*k;
                    Strip(outline,6,g.x-x,g.y-foot,0,-2);Strip(gold,2.5f,g.x-x,g.y-foot,0,-2);
                    for(int j=-1;j<=1;j+=2){
                        Strip(outline,5,0,0,w*j,-6-6*k);
                        Strip(gold,2.3f,0,0,w*j,-6-6*k);
                        Jewel(silver,w*j,-7-6*k,2.6f,3.6f);
                    }
                    Strip(outline,6,-w,0,w,0);Strip(blue,2,-w,0,w,0);
                    Jewel(outline,0,-3,4,4);Jewel(k>.95f?pearl:gilt,0,-3,2.4f,2.4f);
                    break;
                }
                case Act.Line:
                    float bend=7*k;
                    Strip(outline,6,-15,0,16,0);Strip(shade,3,-14,0,16,0);
                    Strip(outline,4,15,0,40,-3);
                    Strip(gold,2,15,0,40,-3);
                    Strip(outline,3,39,-3,67,bend-4);Strip(silver,1.4f,39,-3,67,bend-4);
                    Jewel(gold,66,bend-4,2.6f,2.8f);
                    Jewel(outline,13,6,9,8);Jewel(blue,13,6,6,6);Jewel(light,13,6,3,3);break;
            }
        }
        static float Muzzle(float kick){return Barrel(kick)+3;}
        static float Barrel(float kick){return 51-5*kick;}
        static float NeedlePoint(bool siphon,float k){return siphon?43+19*k:26-2*k;}
        void Gun(float kick,float aim){
            float end=Barrel(kick);
            Strip(outline,11,-20,4,6,0);Strip(shade,7,-18,4,6,0);
            Strip(outline,17,4,0,end,0);Strip(night,13,4,0,end-1,0);
            Strip(blue,3,6,-4,end-2,-4);Strip(silver,1,8,-5,end-4,-5);
            Strip(outline,7,end,-10,end,10);Strip(gold,4,end,-9,end,9);
            Strip(gold,3,30,-8,30,8);Strip(gold,3,7,-8,7,8);
            Jewel(outline,18,0,10,10);Jewel(gold,18,0,8,8);Jewel(blue,18,0,5,6);
            Jewel(silver,17,-1,2,3);
            Strip(light,1.5f,end-1,-7,end-1,-2);
            // Stepped casing and gold sight. The charge runs to the muzzle.
            Strip(shade,5,32,2,end-3,2);
            Strip(gilt,1.4f,32,1,end-3,1);
            Strip(gold,2.4f,end-6,-6,end-5,-10);
            Jewel(light,end-5,-10,1.8f,1.5f);
            for(int j=0;j<3;j++){
                float x=33+(end-35)*(j+.5f)/3;
                Jewel(aim>(j+.5f)/3?pearl:blue,x,-2,1.45f,2.1f);
            }
            Jewel(aim>.88f?gilt:iris,18,0,3,4);
            Jewel(pearl,17,-1,1.4f,2);

        }
        void Pump(bool longForm,bool poison,float k,bool draining,float clock){
            float end=longForm?31:16,point=NeedlePoint(longForm,k);
            int fluid=poison?0xa0d780:longForm?0xe48d84:0x8ed4e7;
            Strip(outline,4,end,0,point,0);Strip(silver,1.8f,end,0,point,0);
            Strip(outline,12,-9,0,end,0);Strip(night,9,-8,0,end,0);
            float level=longForm?(draining?.86f+.08f*M.Wave(clock):.15f+.60f*k):1-.82f*k;
            float start=M.Mix(end-4,2,level);
            Strip(fluid,6,start,0,end-3,0);
            if(level>.29f)Strip(pearl,1.2f,start,-1,end-3,-1);
            Strip(silver,1,3,-2,end-4,-2);
            Strip(pearl,1,start,-2,start,2);
            for(int i=0;i<3;i++){
                float at=M.Mix(6,end-4,i*.5f);
                Strip(light,1,at,2,at,4.5f);
            }
            Strip(gold,3,end-2,-6,end-2,6);Strip(gold,2,5,-6,5,6);
            Strip(outline,4,-15+5*k,0,-8,0);
            Strip(gold,3,-15+5*k,-5,-15+5*k,5);
            if(longForm)Jewel(gold,22,0,4,5);
        }
    }
}
