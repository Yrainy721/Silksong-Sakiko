using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A short lateral impulse and a slower opening of the lining. Both
        // are in character space, so a facing change reflects only the drag.
        struct CrestFabric {
            public Swing liner,rim,lockTip,open,spinOut;
            public float weight;
        }
        CrestFabric fabric;
        float Flutter {get{return fabric.rim.x*fabric.weight;}}
        float HairWake {get{return fabric.lockTip.x*fabric.weight;}}
        float PanelLoad {get{return fabric.open.x*fabric.weight;}}
        float WheelLoad {get{return fabric.spinOut.x*fabric.weight;}}
        void GestureMaterials(Input u,float dt,bool init,bool turn){
            Clip c=u.clip;
            bool shaman=c.crest==Crest.Shaman||u.equipped==Crest.Shaman;
            bool beast=c.Feral||u.equipped==Crest.Beast||u.equipped==Crest.Rage;
            bool witch=c.Family==Crest.Witch||u.equipped==Crest.Witch;
            bool sea=c.Family==Crest.Seafarer||u.equipped==Crest.Seafarer;
            bool builder=c.Family==Crest.Architect||u.equipped==Crest.Architect;
            bool finale=u.score.linked&&(u.score.load>0||u.score.Cut(c));
            bool first=FirstThree(jump.crest)||clothMotion||u.score.linked;
            if(init||!(first||beast||shaman||witch||sea||builder)||Special||InRecovery||Interaction(activity)||
                activity==Act.Water||activity==Act.Seat||activity==Act.Music)fabric=new CrestFabric();
            bool stroke=c.NewStyle||c.Expansion||clothMotion||finale;
            if(!stroke&&fabric.weight==0)return;
            if(stroke)fabric.weight=1;
            else{
                // Preserve the wake after the sword is already in guard.
                fabric.weight=Math.Max(0,fabric.weight-dt*(shaman?2.75f:witch?2.95f:sea?3.12f:builder?4.05f:3.37f));
                if(fabric.weight==0){fabric=new CrestFabric();return;}
            }
            if(turn){
                fabric.liner.Reflect(0,1.28f);
                fabric.rim.Reflect(0,1.42f);
                fabric.lockTip.Reflect(0,1.45f);
            }
            float speed=0;
            if(c.wheel!=null){
                float elapsed=c==before.clip&&!init?u.frame-before.frame:1;
                if(elapsed<0)elapsed+=c.Count;
                // Stop forcing the hem on a held frame. True pauses retain
                // the exact spring position because dt remains zero.
                speed=elapsed<=.0001f?0:c.route==12?1:.86f;
                if(c.name.StartsWith("SpinBall Grind",StringComparison.Ordinal))speed*=1.13f;
            }
            float rotor=fabric.spinOut.Follow(speed,6.6f,.79f,dt,init);
            float arc=clothBeat-.28f*rotor;
            float air=clothLoad+.29f*rotor;
            float k=jump.crest==Crest.Wanderer?7.36f:jump.crest==Crest.Reaper?5.04f:
                shaman?4.45f:witch?4.93f:sea?5.56f:builder?7.28f:6.45f;
            float lining=fabric.liner.Follow(arc,k,.80f,dt,init);
            float rim=fabric.rim.Follow(.73f*lining+.27f*arc,k*.78f,.68f,dt,init);
            fabric.lockTip.Follow(.39f*rim+.61f*arc,k*.68f,.74f,dt,init);
            fabric.open.Follow(air,k*.82f,.75f,dt,init);
        }
    }
}
