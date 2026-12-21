using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Small hand-held silhouettes only. Native projectile, fishing
        // line, trap, arc, target and hit renderers keep their own lifecycle.
        // Insert behind the glove, in the original dynamic draw.
        void CombatProp(Motion state,Color32 tint){
            baseColor=tint;
            baseColor.a=(byte)(tint.a*M.Smooth(state.PropSize*2));
            item=Mat.Map(new V(0,-1),state.GripCentre,state.PropAngle,.62f+.38f*state.PropSize);
            float k=state.Extension;
            switch(state.ToolType){
                case Act.Cannon:
                    Gun(k);break;
                case Act.Injector:case Act.Siphon:
                    Pump(state.ToolType==Act.Siphon,state.Venom,k);break;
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
                case Act.Trap:
                    for(int j=-1;j<=1;j+=2){
                        Strip(outline,5,0,5,14*j,-5-5*k);
                        Strip(gold,2.3f,0,5,14*j,-5-5*k);
                        Jewel(silver,12*j,-6-5*k,3,4);
                    }
                    Strip(outline,6,-14,5,14,5);Strip(blue,2,-13,5,13,5);
                    break;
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
        void Gun(float kick){
            float end=51-5*kick;
            Strip(outline,11,-20,4,6,0);Strip(shade,7,-18,4,6,0);
            Strip(outline,17,4,0,end,0);Strip(night,13,4,0,end-1,0);
            Strip(blue,3,6,-4,end-2,-4);Strip(silver,1,8,-5,end-4,-5);
            Strip(outline,7,end,-10,end,10);Strip(gold,4,end,-9,end,9);
            Strip(gold,3,30,-8,30,8);Strip(gold,3,7,-8,7,8);
            Jewel(outline,18,0,10,10);Jewel(gold,18,0,8,8);Jewel(blue,18,0,5,6);
            Jewel(silver,17,-1,2,3);
            Strip(light,1.5f,end-1,-7,end-1,-2);
        }
        void Pump(bool longForm,bool poison,float k){
            float end=longForm?31:16,point=end+(longForm?12+19*k:10-5*k);
            int fluid=poison?0xa0d780:longForm?0xe48d84:0x8ed4e7;
            Strip(outline,4,end,0,point,0);Strip(silver,1.8f,end,0,point,0);
            Strip(outline,12,-9,0,end,0);Strip(night,9,-8,0,end,0);
            Strip(fluid,6,2,0,end-3,0);Strip(silver,1,3,-2,end-4,-2);
            Strip(gold,3,end-2,-6,end-2,6);Strip(gold,2,5,-6,5,6);
            Strip(outline,4,-15+5*k,0,-8,0);
            Strip(gold,3,-15+5*k,-5,-15+5*k,5);
            if(longForm)Jewel(gold,22,0,4,5);
        }
    }
}
