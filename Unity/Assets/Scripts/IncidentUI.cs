using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Phase=PatrolSession.Phase;

public partial class MetroDemo
{
    enum FileView { Closed, List, Preview, Detail }
    FileView fileView;
    IncidentLog incidents;
    IncidentLog.Record incident;
    List<IncidentLog.Record> records;
    Texture2D photo;
    bool fromList,confirmDiscard,zoomPhoto;
    int page,category;
    string fileMessage="";
    static readonly string[] types={"设备状态","画面异常","通行受阻","其他情况"};

    void FreePhoto(){
        if(photo)Destroy(photo);
        photo=null;
    }
    void CloseFiles(){
        resetFocus=true;
        FreePhoto();incident=null;fileView=FileView.Closed;
        zoomPhoto=confirmDiscard=false;fileMessage="";
    }
    bool resetFocus;
    void BackFile(){
        if(zoomPhoto){zoomPhoto=false;return;}
        if(confirmDiscard){confirmDiscard=false;return;}
        if(fileView==FileView.Preview){confirmDiscard=true;return;}
        if(fileView==FileView.Detail && fromList){ListFiles(page);return;}
        CloseFiles();
    }
    void FileInput(){
        if(Input.GetKeyDown(KeyCode.Escape))BackFile();
        if(fileView==FileView.List){
            if(Input.GetKeyDown(KeyCode.LeftArrow))page=Math.Max(0,page-1);
            if(Input.GetKeyDown(KeyCode.RightArrow) && (page+1)*7<records.Count)page++;
        }
    }
    Texture2D CaptureEvidence(bool scene){
        var cam=hall.rig.cam;
        var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
        var old=cam.targetTexture;
        var active=RenderTexture.active;
        Texture2D shot=null;
        try{
            scan.Hide();
            cam.targetTexture=target;
            if(scene)hall.rig.FrameEvent(hall.rover.head.position,hall.sceneEvent);
            else{
                hall.rig.Frame(hall.rover.body,hall.zone,Current,view,false,true,false);
                cam.transform.Rotate(0,13,0,Space.World);
            }
            cam.Render();
            RenderTexture.active=target;
            shot=new Texture2D(1280,720,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,1280,720),0,0,false);
            shot.Apply(false);
            return shot;
        }catch{
            if(shot)Destroy(shot);
            throw;
        }finally{
            cam.targetTexture=old;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            hall.rig.Frame(hall.rover.body,hall.zone,Current,view,false,!scene,false);
        }
    }
    string Exercise=>exam==null?"单区练习":"全站考核 LX-"+exam.set.Code;
    void TakePhoto(){
        if(run.State!=Phase.Review || guiding)return;
        Texture2D shot=null;
        try{
            shot=CaptureEvidence(false);
            if(fileView!=FileView.Preview){
                category=0;
                incident=new IncidentLog.Record{
                    zone=hall.zone.title,device=Current.title,notes="",
                    exercise=Exercise,
                    x=hall.Position.x,z=hall.Position.y,distance=hall.Remaining,
                    crowd=hall.crowd.Mode
                };
            }
            scan.Sample(hall);
            incident.nearest=scan.hits[scan.nearest]??"无目标";
            incident.range=scan.distances[scan.nearest];
            incident.captured=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            FreePhoto();photo=shot;shot=null;
            fromList=zoomPhoto=confirmDiscard=false;
            fileView=FileView.Preview;fileMessage="";
        }catch(Exception e){
            if(shot)Destroy(shot);
            hint=fileMessage="拍照失败，请重试。";
            Debug.LogWarning(e.Message);
        }
    }
    void SavePhoto(bool submit){
        if(fileView!=FileView.Preview || photo==null)return;
        incident.category=types[category];incident.notes=incident.notes.Trim();
        incident.id=IncidentLog.NewId();
        try{
            incidents.Save(incident,photo);
            fileView=FileView.Detail;fileMessage="已保存至本机，可在异常记录中继续上报。";
            resetFocus=true;
        }catch(Exception e){
            Debug.LogWarning(e.Message);fileMessage="保存失败，请检查磁盘空间和文件权限。";return;
        }
        if(submit)SubmitPhoto();
    }
    void SubmitPhoto(){
        if(fileView!=FileView.Detail || incident.Submitted)return;
        try{
            incidents.Submit(incident);
            fileMessage="本机已生成回执，未发送至运营单位。";
            if(eventRow!=null && incident.id==eventRow.id)eventRow=incident;
            if(!fromList && !incident.scene)hint="已模拟上报，请继续选择 1 或 2 完成判断。";
        }catch(Exception e){
            Debug.LogWarning(e.Message);fileMessage="提交失败，草稿保留。请检查照片与文件权限。";
        }
    }
    void ListFiles(int index=0){
        CloseFiles();
        fileView=FileView.List;
        try{
            records=incidents.Read(out int skipped);
            if(skipped>0)fileMessage=$"已跳过 {skipped} 条不完整记录。";
        }catch(Exception e){
            Debug.LogWarning(e.Message);records=new List<IncidentLog.Record>();fileMessage="本地记录读取失败。";
        }
        page=Mathf.Clamp(index,0,Math.Max(0,(records.Count-1)/7));
    }
    void OpenFile(IncidentLog.Record row){
        FreePhoto();
        try{
            photo=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(!photo.LoadImage(incidents.Image(row)))throw new InvalidDataException();
            incident=row;fileView=FileView.Detail;fromList=true;fileMessage="";
        }catch(Exception e){
            FreePhoto();Debug.LogWarning(e.Message);fileMessage="无法打开该记录的照片。";
        }
    }

    void FileUI(){
        Blank();Plate(51,41,1338,728);
        if(fileView==FileView.List){ListUI();return;}
        if(zoomPhoto){
            GUI.DrawTexture(new Rect(80,45,1280,720),photo,ScaleMode.ScaleToFit);
            if(Button(1155,65,182,"缩小    Esc"))zoomPhoto=false;
            return;
        }
        bool edit=fileView==FileView.Preview;
        if(confirmDiscard){
            Plate(425,258,590,283);
            Label(465,301,508,"放弃尚未保存的照片和备注？",25,Paper,55,true);
            if(Button(464,429,238,"继续编辑",true))confirmDiscard=false;
            if(Button(725,429,245,"放弃照片"))CloseFiles();
            return;
        }
        Label(92,70,800,edit?"异常设备取证":incident.Submitted?"模拟上报回执":"异常记录   /   草稿",32,Paper,57,true);
        if(Button(1162,73,183,"返回    Esc")){BackFile();return;}
        GUI.DrawTexture(new Rect(94,156,752,423),photo,ScaleMode.ScaleToFit);
        if(GUI.Button(new Rect(94,156,752,423),"",GUIStyle.none))zoomPhoto=true;
        Label(94,593,775,$"{incident.captured}     ·     {incident.crowd}     ·     {incident.exercise}",18,Soft);
        if(incident.scene)
            Label(94,630,775,$"目标 X {incident.targetX:F2}   Z {incident.targetZ:F2} m     中心距 {incident.distance:F2} m     目标回波 {incident.range:F2} m",17,Soft);
        else Label(94,630,775,$"机器人 X {incident.x:F2}   Z {incident.z:F2} m      距点位 {incident.distance:F2} m     最近回波 {incident.nearest} {incident.range:F2} m",17,Soft);
        Label(94,684,760,fileMessage!=""?fileMessage:"点击照片放大。只保存在本机，记录与考核判断分开。",17,Accent,48);
        Label(892,145,445,incident.zone,18,Accent);
        Label(890,190,471,incident.device,28,Paper,48,true);
        if(edit){
            Label(892,252,445,"情况分类",18,Soft);
            for(int i=0;i<types.Length;i++){
                if(Button(892+i%2*232,301+i/2*57,220,types[i],category==i))category=i;
            }
            Label(892,426,445,"观察备注   /   选填，最多 80 字",17,Soft);
            var input=new GUIStyle(GUI.skin.textArea){font=font,fontSize=18,wordWrap=true,padding=new RectOffset(10,10,7,7)};
            incident.notes=GUI.TextArea(new Rect(892,469,454,113),incident.notes,80,input);
            if(Button(892,600,220,"重新拍照")){TakePhoto();return;}
            if(Button(1124,600,222,"保存为草稿")){SavePhoto(false);return;}
            if(Button(892,663,454,"保存并模拟上报",true,56))SavePhoto(true);
        }else{
            Label(892,260,449,incident.category+"    /    "+(incident.Submitted?"已模拟上报":"待上报"),19,Accent);
            Label(892,312,448,string.IsNullOrEmpty(incident.notes)?"无补充备注":incident.notes,18,Paper,152);
            if(incident.Submitted){
                Label(892,485,449,"模拟回执编号",17,Soft);
                Label(892,532,449,"SIM-"+incident.id,18,Accent);
                string[] lines=incident.receipt.Split('\n');
                if(lines.Length>1)Label(892,573,449,"提交时间    "+lines[1].Trim(),17,Soft);
            }else if(Button(892,543,454,"模拟上报",true))SubmitPhoto();
            if(Button(892,663,454,fromList?"返回记录列表":incident.scene?"返回巡检":"返回现场判断",true,56))BackFile();
        }
    }
    void ListUI(){
        Label(94,73,720,"异常记录    /    "+records.Count+" 条",30,Paper,49,true);
        if(Button(1162,73,183,"返回    Esc")){CloseFiles();return;}
        if(Directory.Exists(incidents.folder) && Button(953,73,187,"打开本地目录"))
            Application.OpenURL(new Uri(incidents.folder).AbsoluteUri);
        Label(96,150,293,"采集时间",17,Soft);Label(373,150,510,"所在区域及对象",17,Soft);
        Label(844,150,168,"分类",17,Soft);Label(1024,150,175,"本地状态",17,Soft);
        if(records.Count==0)Center(130,341,1180,80,"暂无记录。在点位按 E 观察，再按 K 拍照。",22,Soft);
        for(int i=0;i<7 && page*7+i<records.Count;i++){
            var r=records[page*7+i];float y=195+63*i;
            Box(94,y,1251,1,HallKit.RGB("345261"));
            Label(96,y+12,275,r.captured,18,Paper);
            Label(373,y+12,465,r.zone+"    ·    "+r.device,18,Paper);
            Label(844,y+12,173,r.category,18,Soft);
            Label(1024,y+12,155,r.Submitted?"已模拟上报":"待上报",18,r.Submitted?Accent:Warning);
            if(Button(1208,y+9,136,"查看",false,43)){OpenFile(r);return;}
        }
        Label(95,670,738,fileMessage!=""?fileMessage:"本机练习记录，未接入企业系统。",17,Soft);
        if(page>0 && Button(905,666,125,"上一页"))page--;
        Center(1042,666,164,48,$"{page+1} / {Math.Max(1,(records.Count+6)/7)}",17,Soft);
        if((page+1)*7<records.Count && Button(1218,666,125,"下一页"))page++;
    }
}
