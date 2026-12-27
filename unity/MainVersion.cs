using System;
using UnityEngine;
using UnityEngine.UI;
using GlobalEnums;

public sealed partial class SakikoMotion {
    Text menuBuild;
    bool buildLabelError;
    void DropMenuBuild(){
        if(menuBuild){menuBuild.enabled=false;Destroy(menuBuild.gameObject);}
        menuBuild=null;
    }
    void SyncMenuBuild(UIManager ui){
        if(buildLabelError)return;
        try{
            if(!ui||!ui.mainMenuScreen){if(menuBuild)DropMenuBuild();return;}
            var parent=ui.mainMenuScreen.transform;
            if(menuBuild&&!menuBuild.transform.IsChildOf(parent))DropMenuBuild();
            bool visible=ui.menuState==MainMenuState.MAIN_MENU&&ui.mainMenuScreen.gameObject.activeInHierarchy;
            if(!visible){if(menuBuild)menuBuild.enabled=false;return;}
            if(!menuBuild){
                // Share the native version's anchor, font, scaling and transition
                // fades. Never replace or append to the game's version string.
                var link=parent.Find("TeamCherryLogo/VersionNumber");
                var source=link?link.GetComponent<Text>():null;
                if(!source||!source.font)return;
                var label=new GameObject("Sakiko | Version",typeof(RectTransform),typeof(Text));
                label.hideFlags=HideFlags.HideAndDontSave;label.layer=link.gameObject.layer;
                menuBuild=label.GetComponent<Text>();menuBuild.raycastTarget=false;
                var rect=menuBuild.rectTransform;rect.SetParent(link,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
                rect.sizeDelta=new Vector2(370,42);rect.anchoredPosition=new Vector2(0,-39);
                menuBuild.font=source.font;menuBuild.fontSize=24;
                menuBuild.alignment=TextAnchor.UpperCenter;menuBuild.supportRichText=false;
                menuBuild.horizontalOverflow=HorizontalWrapMode.Overflow;menuBuild.verticalOverflow=VerticalWrapMode.Overflow;
                menuBuild.color=new Color(.91f,.79f,.59f,.9f);
                menuBuild.text="SAKISONG   v"+Info.Metadata.Version.ToString(3);
            }
            menuBuild.enabled=true;
        }catch(Exception e){
            buildLabelError=true;DropMenuBuild();Logger.LogWarning("Menu label unavailable. "+e.Message);
        }
    }
}
