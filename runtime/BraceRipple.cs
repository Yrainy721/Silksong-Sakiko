using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // One travelling pulse from the paid impact, evaluated on the game's
        // scaled clock. No per-frame kicks, and no residual velocity written
        // back into the gait, aim or ordinary air springs.
        struct BraceRipple {
            internal float ribs,chin,root,tips,lining,hem,train,lift,drop;
            internal bool blink;
        }
        BraceRipple recoilCloth;
        void ReadBrace(Input u){
            recoilCloth=new BraceRipple();
            HarvestCue f=u.score;
            float t=f.guard;
            if(!f.resonance||!f.fx||t<0||t>.49f||f.weight<=0||Special||InRecovery||
               !(HarvestCue.Supports(u.clip.kind)||f.Cut(u.clip)))return;
            float force=f.weight;
            float side=f.side.x*u.face;
            float wave=side*force;
            // The shoulder may yield only while holding. At release the
            // leading stroke and its arm solver own the entire upper body.
            float hold=f.Attack?0:M.Smooth(current.harvestDraw/.72f);
            float lean=Accent(t,-.009f,.043f,.164f)-.105f*Accent(t,.137f,.183f,.238f);
            recoilCloth.ribs=-2.85f*wave*lean*hold;
            recoilCloth.chin=-4.45f*wave*hold*Accent(t,0,.056f,.199f);
            recoilCloth.drop=-f.side.y*force*hold*2.3f*lean;
            recoilCloth.blink=hold>.55f&&t<(force>.8f?.072f:.047f);
            // Lighter hair peels away first. The free ends catch up later,
            // overshoot once and settle. Lateral motion reflects on a turn,
            // while lift from the billowing fabric does not change sides.
            recoilCloth.root=wave*(Accent(t,.004f,.056f,.176f)-.15f*Accent(t,.154f,.223f,.30f));
            recoilCloth.tips=wave*(Accent(t,.022f,.108f,.267f)-.23f*Accent(t,.239f,.316f,.442f));
            recoilCloth.lining=wave*Accent(t,.008f,.065f,.203f);
            recoilCloth.hem=wave*(Accent(t,.038f,.139f,.305f)-.16f*Accent(t,.274f,.345f,.455f));
            recoilCloth.train=force*(Accent(t,.054f,.164f,.337f)-.15f*Accent(t,.30f,.39f,.49f));
            recoilCloth.lift=force*(.68f+.32f*Math.Abs(f.side.y))*Accent(t,.022f,.104f,.295f);
        }
    }
}
