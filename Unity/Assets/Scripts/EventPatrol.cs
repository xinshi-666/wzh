using System;
using UnityEngine;
using Phase=PatrolSession.Phase;

public partial class MetroDemo
{
    // Each deployment can create at most one record. An existing draft keeps
    // its ID even if automatic submission fails or the user submits it via U.
    int eventMode=2;
    static readonly string[] eventModes={"关闭","自动拍照存草稿","自动拍照并模拟上报"};
    static readonly string[] eventTypes={"乘客状况","遗留物品","通行受阻"};
    IncidentLog.Record eventRow;
    Texture2D thumbnail;
    float tracking,lastSample;
    bool eventError;
    void ResetEvent(){
        if(thumbnail)Destroy(thumbnail);
        thumbnail=null;eventRow=null;
        tracking=0;lastSample=-1;eventError=false;
        if(hall!=null)hall.sceneEvent.Select(-1);
    }
    void DeployEvent(){
        if(eventMode==0 || guiding)return;
        hall.sceneEvent.Select(area);
        hall.SetTarget(0);
    }
    void CheckEvent(float dt){
        if(eventRow!=null || eventError)return;
        var item=hall.sceneEvent;
        if(!item.Ready || !scan.visible || !scanning){tracking=0;return;}
        tracking+=Mathf.Min(dt,.15f);
        if(tracking<item.Dwell)return;
        var row=new IncidentLog.Record{
            id=IncidentLog.NewId(),scene=true,device=item.Target.label,zone=hall.zone.title,
            category=eventTypes[area],notes=item.Notes,crowd=hall.crowd.Mode,exercise=Exercise,
            x=hall.Position.x,z=hall.Position.y,targetX=item.Center.x,targetZ=item.Center.y,
            distance=Vector2.Distance(hall.Position,item.Center),range=scan.eventRange,
            nearest=scan.hits[scan.nearest]??"无目标",captured=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };
        try{
            thumbnail=CaptureEvidence(true);
            incidents.Save(row,thumbnail);
            eventRow=row;
            if(eventMode==2)incidents.Submit(row);
            Debug.Log("EVENT_CAPTURE "+row.device+" "+row.id+" submitted="+row.Submitted);
        }catch(Exception e){
            if(eventRow==null){
                eventError=true;
                if(thumbnail)Destroy(thumbnail);
                thumbnail=null;
            }
            Debug.LogWarning(e.Message);
        }
    }
    void EventAction(){
        if(eventRow!=null){
            OpenFile(eventRow);fromList=false;
            if(fileView!=FileView.Detail)hint="无法打开照片，请查看本地记录。";
        }else if(eventError){
            eventError=false;tracking=0;lastSample=-1;
        }
    }
    void EventSettings(){
        Plate(1117,393,295,118);
        Label(1137,400,265,"站厅事件    /    仅在本机模拟",16,Soft);
        if(Button(1130,448,269,eventModes[eventMode]+"    N",eventMode!=0))
            eventMode=(eventMode+1)%3;
    }
    void MarkEvent(HallEvent item){
        if(!scanning || !scan.visible || (eventRow==null && tracking<=0))return;
        var anchor=ToCanvas(item.Focus+Vector3.up*(item.Index==0?.33f:.77f));
        if(anchor.x<440 || anchor.x>1010 || anchor.y<166 || anchor.y>612)return;
        var c=RangeScan.Signal;
        float x=anchor.x,y=anchor.y;
        Box(x-105,y-73,210,36,Night);
        Center(x-105,y-73,210,36,(eventRow==null?"核对中":item.Target.label)+$"   {scan.eventRange:F1} m",16,Paper,true);
        Box(x-105,y-73,4,36,c);
        Box(x-1,y-37,2,34,c);
        Box(x-5,y-6,10,10,c);
        Box(x-2,y-3,4,4,Night);
    }
    void EventPanel(){
        var item=hall.sceneEvent;
        if(!item.Active)return;
        MarkEvent(item);
        if(eventRow==null){
            Plate(28,310,271,99);
            if(eventError){
                Label(46,316,246,"取证失败，请检查存储空间",16,Warning);
                if(Button(43,354,241,"重新扫描    K",true,43))EventAction();
                return;
            }
            bool trackingNow=scanning && tracking>0;
            Label(46,317,244,trackingNow?"现场目标    /    正在核对":"站厅事件    /    模拟巡查",17,trackingNow?Warning:Soft);
            Label(46,352,245,!scanning?"开启扫描后可发现事件":trackingNow?$"目标回波 {scan.eventRange:F2} m":"等待连续可见的目标",16,Paper);
            Box(46,392,234,4,HallKit.RGB("435962"));
            if(trackingNow)Box(46,392,234*Mathf.Min(1,tracking/item.Dwell),4,RangeScan.Signal);
            return;
        }
        Plate(28,310,301,315);
        Label(45,319,270,eventRow.device,22,Warning,38,true);
        GUI.DrawTexture(new Rect(45,365,267,150),thumbnail,ScaleMode.ScaleToFit);
        Label(45,518,280,$"回波 {eventRow.range:F2} m    /    "+(eventRow.Submitted?"已模拟上报":"草稿待上报"),16,Accent);
        if(Button(45,563,267,eventRow.Submitted?"查看回执    K":"查看并补报    K",true,46))EventAction();
    }
}
