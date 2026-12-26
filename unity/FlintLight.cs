using UnityEngine;
using System.Collections.Generic;

public sealed partial class SakikoMotion {
    sealed partial class SceneView {
        // The pooled use effect follows the hero, not the equipped weapon.
        // Leave its timers, particles, audio and tool logic running. Only mask
        // the renderers claimed by this view, never charge slashes or other FX.
        FlintUseEffects flintSource;
        Transform firstLight,secondLight;
        List<Renderer> maskedLight;
        void ReleaseFlint(){
            if(maskedLight!=null){
                foreach(var r in maskedLight)if(r)r.forceRenderingOff=false;
                maskedLight.Clear();
            }
            firstLight=secondLight=null;
            flintSource=null;
            stage.FlintFlash=0;
        }
        void TrackFlint(Renderer src){
            if(!flintSource||!flintSource.isActiveAndEnabled||!firstLight||!secondLight){
                ReleaseFlint();
                foreach(var fx in UnityEngine.Object.FindObjectsByType<FlintUseEffects>(
                        FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
                    if(!fx.isActiveAndEnabled)continue;
                    Vector2 delta=fx.transform.position-src.transform.position;
                    if(delta.sqrMagnitude>1f)continue;
                    Transform one=fx.transform.Find("Flint Effect Pt1");
                    Transform two=fx.transform.Find("Flint Effect Pt2");
                    if(!one||!two)continue;
                    flintSource=fx;firstLight=one;secondLight=two;
                    stage.FlintPoison=fx.name.Contains("Poison");
                    if(maskedLight==null)maskedLight=new List<Renderer>(10);
                    foreach(var r in fx.GetComponentsInChildren<Renderer>(true)){
                        if(r.forceRenderingOff)continue;
                        if(!(r is MeshRenderer||r is SpriteRenderer||r is ParticleSystemRenderer))continue;
                        maskedLight.Add(r);
                        r.forceRenderingOff=true;
                    }
                    break;
                }
            }
            stage.FlintFlash=secondLight&&secondLight.gameObject.activeInHierarchy?2:
                             firstLight&&firstLight.gameObject.activeInHierarchy?1:0;
        }
    }
}
