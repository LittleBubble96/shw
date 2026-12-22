using System.Linq;
using TMPro;
using ForestMap;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.Collections.Generic;

public static class ForestPrefabBuilder
{
    const string Folder="Assets/AssetRaw/UI/Forest/";
    static Dictionary<string,Sprite> sprites;
    static TMP_FontAsset font;
    static readonly Vector2 C=new(.5f,.5f), TL=new(0,1), TR=new(1,1), BL=Vector2.zero, BR=new(1,0), T=new(.5f,1), B=new(.5f,0);
    static RectTransform Node(Transform parent,string name,Vector2 anchor,float x,float y,float w,float h,Vector2? pivot=null)
    {
        var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer=5;
        rt.SetParent(parent,false);
        rt.anchorMin=rt.anchorMax=anchor;
        rt.pivot=pivot??C; rt.sizeDelta=new Vector2(w,h); rt.anchoredPosition=new Vector2(x,y);
        return rt;
    }
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
        rt.offsetMin=rt.offsetMax=Vector2.zero;
    }
    static Image Paint(RectTransform rt,string art,bool hit=false)
    {
        var image=rt.gameObject.AddComponent<Image>();
        if(art!=null) image.sprite=sprites[art];
        image.raycastTarget=hit;
        if(image.sprite && image.sprite.border!=Vector4.zero) image.type=Image.Type.Sliced;
        else image.preserveAspect=true;
        return image;
    }
    static Image Icon(Transform parent,string key,float x,float y,float w,float h,string name="icon") =>
        Paint(Node(parent,name,C,x,y,w,h),key);
    static Image Back(Transform parent,string art="Paper")
    {
        var rt=Node(parent,"bg",C,0,0,0,0);Stretch(rt);
        return Paint(rt,art,true);
    }
    static TextMeshProUGUI Label(Transform parent,string text,float x,float y,float w,float h,int size=26,string name="text")
    {
        var t=Node(parent,name,C,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.fontSize=size;t.text=text;t.alignment=TextAlignmentOptions.Center;
        t.color=new Color(.29f,.145f,.047f);t.raycastTarget=false;
        t.enableAutoSizing=true;t.fontSizeMin=Mathf.Max(15,size-6);t.fontSizeMax=size;
        return t;
    }
    static Button Btn(Transform parent,string name,Vector2 a,float x,float y,float w,float h,string label="",string art="Paper")
    {
        var rt=Node(parent,"m_"+name,a,x,y,w,h);
        var b=rt.gameObject.AddComponent<Button>();
        b.targetGraphic=Back(rt,art);
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        if(label!="")
        {
            var txt=Label(rt,label,0,0,w-10,h-6,26,"m_text");
            if(art=="Green")txt.color=Color.white;
        }
        return b;
    }
    static Button Round(Transform parent,string name,Vector2 a,float x,float y,string key)
    {
        var b=Btn(parent,name,a,x,y,66,66,"","Round");
        Icon(b.transform,key,0,0,40,40);
        return b;
    }
    static TextMeshProUGUI Title(Transform root,string value,bool close=true)
    {
        var row=Node(root,"titleRoot",T,0,-42,root.GetComponent<RectTransform>().sizeDelta.x-24,60);
        Back(row,"Green");
        var txt=Label(row,value,0,0,close?190:230,55,30,"m_title");
        txt.color=Color.white;return txt;
    }
    static Button Close(Transform root,string name) => Btn(root,name,TR,-35,-38,52,52,"×","Round");

    [MenuItem("Tools/Forest Map/Rebuild UI prefab")]
    public static void Run()
    {
        sprites=AssetDatabase.LoadAllAssetsAtPath(Folder+"ForestSprites.png").OfType<Sprite>().ToDictionary(s=>s.name);
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/AssetRaw/Fonts/ResourceHanRoundedCN-Medium SDF.asset");
        if(!font)throw new System.Exception("Missing forest TMP font");
        var host=new GameObject("UI Preview",typeof(RectTransform),typeof(Canvas));
        var root=Node(host.transform,"UIForestMain",C,0,0,1600,900);
        var go=root.gameObject;
        go.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        go.AddComponent<GraphicRaycaster>();
        var v=go.AddComponent<ForestHudView>();
        v.m_residentFont=font;
        var safe=v.m_safeRoot=Node(root,"m_safeRoot",C,0,0,1600,900);
        v.m_normal=sprites["Paper"];v.m_green=sprites["Green"];v.m_selected=sprites["Selected"];
        var civ=Node(safe,"civilizationRoot",TL,16,-16,290,142,TL);
        var title=Node(civ,"titleRoot",T,0,-43,285,78);
        Back(title,"Green");
        var txt=v.m_civName=Label(title,"森林开拓者",34,10,190,40,29,"m_name");
        txt.color=Color.white;
        var line=v.m_progress=Icon(title,"Fill",38,-18,165,5);line.color=new Color(1,.78f,.35f);
        var tree=Node(title,"crestRoot",C,-102,0,91,91);
        Back(tree,"Round");Icon(tree,"Tree",0,0,76,76);
        var day=Node(civ,"dateRoot",B,0,26,204,50);
        Back(day);Icon(day,"Sun",-76,0,36,36);
        v.m_day=Label(day,"春季 · 第12天",16,0,152,42,22,"m_day");
        var res=Node(safe,"m_resourceRoot",T,-8,-14,640,64,T);
        v.m_resourceRoot=res.gameObject;
        Back(res);
        var icons=new[]{"Food","Wood","Stone","Iron","People"};
        for(int i=0;i<5;i++)
        {
            var part=Node(res,icons[i]+"Root",C,(i-2)*124,0,121,54);
            Icon(part,icons[i],-33,0,45,43);
            Label(part,new[]{"120","85","42","12","8/12"}[i],23,0,70,49,26,"m_amount");
        }
        var time=Node(safe,"m_timeRoot",TR,-94,-30,224,64,TR);
        v.m_timeRoot=time.gameObject;
        Back(time);Label(time,"II",-70,0,52,45);
        Icon(time,"Green",0,0,68,49);
        Label(time,"1×",0,0,60,45).color=Color.white;
        Label(time,"2×",70,0,60,45);
        v.m_settings=Round(safe,"settings",TR,-53,-62,"Gear");
        v.m_bell=Round(safe,"bell",TL,54,-212,"Bell");
        v.m_status=Label(safe,"",0,0,245,58,24,"m_status");
        var status=v.m_status.rectTransform;
        status.anchorMin=status.anchorMax=TL;status.anchoredPosition=new Vector2(215,-212);
        var settings=Node(safe,"m_settingsRoot",TR,-22,-111,228,162,TR);
        v.m_settingsRoot=settings.gameObject;Back(settings);
        v.m_restart=Btn(settings,"restart",C,0,34,196,60,"换图");
        v.m_exit=Btn(settings,"exit",C,0,-34,196,60,"返回主页");
        settings.gameObject.SetActive(false);

        Mini(v,safe);
        Menu(v,safe);
        Catalog(v,safe);
        Detail(v,safe);
        settings.SetAsLastSibling();
        Stretch(root);
        PrefabUtility.SaveAsPrefabAsset(go,Folder+"UIForestMain.prefab");
        Object.DestroyImmediate(host);
        AssetDatabase.SaveAssets();
        Debug.Log("FOREST UI PREFAB PASS");
    }
    static void Mini(ForestHudView v,RectTransform safe)
    {
        var mini=Node(safe,"m_miniRoot",BL,16,18,276,242,BL);
        v.m_miniRoot=mini.gameObject;Back(mini);
        var map=v.m_miniMap=mini.gameObject.AddComponent<ForestMiniMap>();
        var surface=Node(mini,"m_surface",C,0,-6,246,213);
        map.m_surface=surface.gameObject.AddComponent<RawImage>();
        var frame=map.m_viewport=Node(surface,"m_viewport",C,0,0,0,0);
        for(int i=0;i<4;i++)
        {
            var edge=Node(frame,"edge"+i,C,0,0,0,0);
            Stretch(edge);
            if(i<2){edge.anchorMin=new Vector2(i,0);edge.anchorMax=new Vector2(i,1);edge.sizeDelta=new Vector2(2,0);}
            else{edge.anchorMin=new Vector2(0,i-2);edge.anchorMax=new Vector2(1,i-2);edge.sizeDelta=new Vector2(0,2);}
            Paint(edge,null).preserveAspect=false;
        }
        map.m_unit=Node(surface,"m_unit",C,0,0,12,12);
        Paint(map.m_unit,"Round");
        var tools=v.m_toolsRoot=Node(safe,"m_mapToolsRoot",BL,154,270,238,68);
        v.m_showLayers=Round(tools,"showLayers",C,-76,0,"Layers");
        v.m_home=Round(tools,"home",C,0,0,"Home");
        v.m_collapse=Btn(tools,"collapse",C,76,0,66,66,"−","Round");
        var layers=Node(safe,"m_layersRoot",BL,16,316,272,152,BL);
        v.m_layersRoot=layers.gameObject;Back(layers);
        v.m_full=Btn(layers,"full",C,-63,32,120,60,"全图");
        v.m_grid=Btn(layers,"grid",C,63,32,120,60,"网格");
        v.m_territory=Btn(layers,"territory",C,-63,-32,120,60,"领土");
        v.m_resources=Btn(layers,"resources",C,63,-32,120,60,"资源");
        layers.gameObject.SetActive(false);
    }
    static void Menu(ForestHudView v,RectTransform safe)
    {
        var bar=Node(safe,"m_menuRoot",B,0,18,760,118,B);
        v.m_menuRoot=bar.gameObject;Back(bar);
        var keys=new[]{"Hammer","Residents","Village","Bag","Faction"};
        var labels=new[]{"建造","居民","村庄","仓库","势力"};
        for(int i=0;i<5;i++)
        {
            var rt=Node(bar,"m_"+keys[i]+"Root",C,(i-2)*147,0,144,112);
            Icon(rt,keys[i],0,15,94,72);
            Label(rt,labels[i],0,-34,134,38,26);
            var hit=Paint(rt,null,true);hit.color=Color.clear;
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=hit;
            if(i==0)v.m_build=button;
            else if(i==1)v.m_scout=button;
            else if(i==2)v.m_center=button;
            else { button.interactable=false;rt.gameObject.AddComponent<CanvasGroup>().alpha=.54f; }
        }
    }

    static void Catalog(ForestHudView v,RectTransform safe)
    {
        var bar=v.m_buildRoot=Node(safe,"m_buildRoot",BR,-16,14,1266,294,BR);
        bar.anchorMin=BL;
        bar.offsetMin=new Vector2(315,14);
        bar.offsetMax=new Vector2(-16,308);
        Back(bar);
        var title=Node(bar,"titleRoot",TL,100,-41,174,62);
        Icon(title,"Hammer",-49,0,54,54);Label(title,"建造",25,0,110,56,34);
        var tabs=new[]{"全部","基础","生产","公共","防御","特殊"};
        v.m_tabs=new Button[6];
        for(int i=0;i<6;i++){
            v.m_tabs[i]=Btn(bar,"tab"+i,TL,271+i*155,-41,142,53,tabs[i]);
            var tab=(RectTransform)v.m_tabs[i].transform;
            tab.anchorMin=tab.anchorMax=new Vector2((i+.5f)/6f,1);
            tab.anchoredPosition=new Vector2(190-260*(i+.5f)/6f,-41);
            v.m_tabs[i].interactable=i!=3&&i!=5;
        }
        v.m_closeBuild=Close(bar,"closeBuild");
        var keys=new[]{"House","Farm","Lumber","Quarry","Tower","Warehouse"};
        var names=new[]{"民居","农场","伐木场","采石场","瞭望塔","仓库"};
        v.m_cards=new Button[6];
        for(int i=0;i<6;i++)
        {
            var card=v.m_cards[i]=Btn(bar,"card"+keys[i],BL,112+i*202,110,194,196);
            var slot=(RectTransform)card.transform;
            slot.anchorMin=new Vector2(i/6f,0);
            slot.anchorMax=new Vector2((i+1)/6f,0);
            slot.offsetMin=new Vector2(16,12);
            slot.offsetMax=new Vector2(-16,208);
            Icon(card.transform,keys[i],0,35,158,100,"m_icon");
            Label(card.transform,names[i],0,-33,166,39,26,"m_name");
            var cost=Node(card.transform,"m_costRoot",C,0,-69,170,37);
            Icon(cost,"Wood",-29,0,36,30,"m_wood").gameObject.SetActive(false);
            Label(cost,i==4?"免费":"未开放",0,0,160,36,21,"m_cost");
        }
        var tip=v.m_tipRoot=Node(bar,"m_tipRoot",BL,315,310,354,402,B);
        Back(tip);
        v.m_arrow=Node(tip,"m_arrow",B,0,1,22,22);
        v.m_arrow.SetAsFirstSibling();
        v.m_arrow.localRotation=Quaternion.Euler(0,0,45);
        Paint(v.m_arrow,null).color=new Color(1,.92f,.74f);
        v.m_tipTitle=Title(tip,"农场");
        v.m_tipIcon=Icon(tip.Find("titleRoot"),"Food",-118,0,48,48,"m_icon");
        v.m_closeTip=Close(tip,"closeTip");
        var description=Node(tip,"infoRoot",C,0,0,308,242);
        v.m_tipBody=Label(description,"",0,99,308,40,23,"m_description");
        v.m_tipValues=Label(description,"",0,-22,308,197,23,"m_values");
        v.m_tipValues.alignment=TextAlignmentOptions.Top;
        v.m_tipValues.color=new Color(.19f,.32f,.13f);
        v.m_tipValues.lineSpacing=12f;
        v.m_choose=Btn(tip,"choose",B,0,48,294,63,"选择位置","Green");
        v.m_chooseLabel=v.m_choose.GetComponentInChildren<TextMeshProUGUI>();
        bar.gameObject.SetActive(false);
    }
    static void Detail(ForestHudView v,RectTransform safe)
    {
        var detail=v.m_detailRoot=Node(safe,"m_detailRoot",new Vector2(1,.5f),-18,-6,334,522,new Vector2(1,.5f));
        Back(detail);v.m_title=Title(detail,"探索者");
        v.m_closeDetail=Close(detail,"closeDetail");
        v.m_icon=Icon(detail,"Village",0,92,215,167,"m_icon");
        v.m_body=Label(detail,"",0,-76,286,164,25,"m_body");
        var crew=Node(detail,"m_crewRoot",C,0,-78,306,166);
        v.m_crewRoot=crew.gameObject;
        v.m_siteOutput=Label(crew,"",0,61,293,44,23,"m_output");
        v.m_crewMinus=Btn(crew,"crewMinus",C,-105,2,74,64,"-","Green");
        v.m_crewCount=Label(crew,"",0,2,126,55,30,"m_staff");
        v.m_crewPlus=Btn(crew,"crewPlus",C,105,2,74,64,"+","Green");
        v.m_crewIdle=Label(crew,"",0,-60,292,48,22,"m_idle");
        crew.gameObject.SetActive(false);
        v.m_action=Btn(detail,"action",B,0,54,274,68,"移动","Green");
        v.m_actionLabel=v.m_action.GetComponentInChildren<TextMeshProUGUI>();
        detail.gameObject.SetActive(false);
    }
}
