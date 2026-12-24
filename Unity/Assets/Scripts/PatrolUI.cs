using UnityEngine;
using Phase=PatrolSession.Phase;
using static ConcoursePlan;
using static HallKit;

public partial class MetroDemo
{
    static readonly Color Night=new Color(.026f,.075f,.118f,.94f), Paper=RGB("F1F5F7"),
        Accent=RGB("59E3CC"), Soft=RGB("BBCDD3"), Warning=RGB("FFD17D"), LineOne=RGB("D72550");
    static readonly string[,] Entries={
        {"车站  /  分区与客流","A、B 同侧，C、D 同侧，两端非付费区不贯通。切换任务代表重新部署机器人。"},
        {"分类  /  轮式与足式","轮式平台以轮驱动，足式平台交替落脚。示意机器人只在本层的可通行范围活动。"},
        {"原理  /  观察视野","跟随镜头可看清车身与障碍物的位置。切换到车载镜头后，可检查低视点下的遮挡。"},
        {"案例  /  信息屏离线","内容还在显示不等于数据仍在更新。观察时间戳，再判断现有信息能否支持结论。"},
        {"操作  /  安全让行","W、S 前进与后退，A、D 转向。G 启停辅助行驶。请留意行人、柱体与楼梯边界。"}
    };
    float screenScale,xInset,yInset;
    GUIStyle style;
    void Box(float x,float y,float w,float h,Color color)
    {
        GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Caption(float x,float y,float w,float h,string value,int size,Color color,
        TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false)
    {
        style.fontSize=size;style.normal.textColor=color;style.alignment=anchor;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        GUI.Label(new Rect(x,y,w,h),value,style);
    }
    void Label(float x,float y,float width,string value,int size=20,Color? ink=null,float height=36,bool bold=false)
    { Caption(x,y,width,height,value,size,ink??Paper,TextAnchor.MiddleLeft,bold); }
    void Center(float x,float y,float width,float h,string value,int size,Color ink,bool bold=false)
    { Caption(x,y,width,h,value,size,ink,TextAnchor.MiddleCenter,bold); }
    bool Button(float x,float y,float w,string value,bool active=false,float height=48)
    {
        var r=new Rect(x,y,w,height);
        bool hover=!guiding && r.Contains(Event.current.mousePosition);
        Box(x,y,w,height,hover?Paper:active?Accent:RGB("243D4C"));
        Center(x,y,w,height,value,18,hover||active?Night:Paper,active);
        return !guiding && GUI.Button(r,"",GUIStyle.none);
    }
    void Line(Vector2 a,Vector2 b,float thickness,Color color)
    {
        var old=GUI.matrix;
        var vec=b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(vec.y,vec.x)*Mathf.Rad2Deg,a);
        Box(a.x,a.y-thickness/2,vec.magnitude,thickness,color);
        GUI.matrix=old;
    }
    void Plate(float x,float y,float w,float h)
    {
        Box(x,y,w,h,Night);
        Box(x,y,w,1,new Color(1,1,1,.22f));
    }
    void Blank()
    {
        Box(-xInset/screenScale,-yInset/screenScale,Screen.width/screenScale,Screen.height/screenScale,new Color(.012f,.035f,.066f,.52f));
    }
    void OnGUI()
    {
        if(hall==null || run==null)return;
        screenScale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
        xInset=(Screen.width-1440*screenScale)*.5f;yInset=(Screen.height-810*screenScale)*.5f;
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(xInset,yInset,0),Quaternion.identity,Vector3.one*screenScale);
        if(style==null)style=new GUIStyle(GUI.skin.label){font=font,wordWrap=true,padding=new RectOffset()};
        if(step==LessonStep.Introduction){LessonHUD();GUI.matrix=old;return;}
        if(resetFocus){GUI.FocusControl(null);resetFocus=false;}
        if(fileView!=FileView.Closed)FileUI();
        else if(recap>=0)RecapUI();
        else if(watch)WatchUI();
        else if(inStudio)StudioUI();
        else if(touring)TourHUD();
        else if(leaving)LeavePanel();
        else if(paused)DrawPause();
        else if(chart)DrawPlan();
        else if(library)DrawIndex();
        else{
            if(run.State==Phase.Ready)DrawHome();
            else{
                if(run.State==Phase.Driving)DrawDriving();
                else if(run.State==Phase.Review)DrawReview();
                else if(exam!=null)ExamResult();else DrawResult();
            }
            if(exam==null || run.State!=Phase.Finished){Plate(1098,27,314,47);
            Box(1118,46,8,8,Accent);
            Label(1139,32,261,exam==null?"模拟数据   /   非实测复刻    ·    B1":$"模拟考核    /    已提交 {exam.rows.Count} 项 · 共 9 项",16,Soft);}
        }
        if(guiding)LessonHUD();
        GUI.matrix=old;
    }
    void Brand(float x,float y)
    {
        Box(x,y,44,44,LineOne);
        Center(x,y,44,44,"1",28,Color.white,true);
        Label(x+59,y-2,313,"杭州地铁    /    龙翔桥站",23,Paper,27,true);
        Label(x+60,y+24,310,"LONGXIANGQIAO    ·    LINE 1",13,Soft,22);
    }
    void DrawHome()
    {
        Plate(43,47,491,712);
        Brand(80,84);
        Label(78,162,424,"站厅机器人巡检",49,Paper,78,true);
        Label(81,244,404,"选择任务区域，在模拟客流中完成三项检查。",18,Soft,56);
        Box(80,316,416,1,RGB("354D5C"));
        for(int i=0;i<3;i++){
            int y=342+i*82;
            bool selected=area==i;
            var rect=new Rect(80,y,416,72);
            Box(80,y,416,72,selected?RGB("184747"):rect.Contains(Event.current.mousePosition)?RGB("294150"):RGB("172E3D"));
            if(selected)Box(80,y,4,72,Accent);
            Label(100,y+16,48,"0"+(i+1),22,selected?Accent:Soft);
            Label(153,y+5,314,Zones[i].title,23,Paper,32,true);
            Label(153,y+37,298,Zones[i].info,16,Soft,28);
            if(selected)Label(458,y+15,30,"●",16,Accent);
            if(GUI.Button(rect,"",GUIStyle.none))Home(i);
        }
        if(Button(80,606,232,"开始巡检    Enter",true,57))Begin();
        if(Button(325,606,171,"漫游展示    T",false,57))StartTour();
        if(Button(80,681,201,"全站平面图   M"))chart=true;
        if(Button(295,681,201,"知识索引   Tab"))library=true;
        if(Button(1117,93,295,"机器人结构    B"))OpenStudio();
        if(Button(1117,152,295,"巡检示范    Y",true))StartLesson();
        if(Button(1117,211,295,"客流观察    C"))StartWatch();
        if(Button(1117,270,295,"异常记录    U"))ListFiles();
        Plate(1068,545,344,153);
        Label(1090,558,305,"北厅 → 南厅 → 中央付费区",19,Paper,35,true);
        Label(1090,595,302,"随机设备状态，完成九项后统一复盘",16,Soft);
        if(Button(1090,637,300,"全站考核    F",true))StartExam();
        Plate(1068,715,344,44);
        Label(1087,719,313,"P   "+hall.crowd.Mode+"       Esc   选项与退出",16,Paper);
    }
    void DrawDriving()
    {
        DrawTarget();
        Plate(28,27,394,207);Brand(49,46);
        int i=run.Completed;
        Label(49,106,330,$"{hall.zone.title}      /      {i+1:D2}  ·  03",16,Accent,30);
        Label(48,139,356,Current.title,26,Paper,39,true);
        Label(49,182,345,$"{hall.Remaining:F1} m     {Compass()}     {views[view]}视角",18,Soft);
        for(int j=0;j<run.Count;j++)Box(28+j*132,230,129,4,j<i?Accent:j==i?Warning:RGB("415768"));
        Plate(1130,86,282,44);
        Label(1148,90,254,$"{hall.crowd.Mode}    /    {Mathf.Abs(hall.speed):F1} m/s",17,Paper);
        Radar();
        if(view!=2 && (!scanning || guiding))MiniMap();
        bool near=hall.Remaining<=1.5f;
        string msg=guiding?(hall.blocked!=""?hall.blocked:"正在前往    /    "+Current.title):hall.blocked!=""?hall.blocked:hint!=""?hint:hall.assisted?"辅助行驶中    G 暂停":near?"已进入观察范围":"按 G 辅助行驶，或手动靠近目标";
        if(near && !guiding){
            if(Button(583,631,274,"查看现场记录    E",true))Observe();
        }
        Plate(501,689,438,42);
        Center(501,689,438,42,msg,17,hall.blocked!=""?Warning:Paper);
        Plate(28,745,1384,45);
        if(guiding){
            Center(28,745,1384,45,view==0?"跟随视角    /    按 G 可辅助行驶，遇到模拟乘客先停车让行":
                view==1?"车载视角    /    按 V 切换视角，留意前方行人和设备":"俯视视角    /    观察路线与目标位置，靠近后按 E 查看记录",19,Paper);
            return;
        }
        Center(28,745,1384,45,"W / S  移动      A / D  转向      G  辅助行驶      V  视角      M  地图      P  客流      Tab  知识      B  结构      H  首页      R  重练      Esc  暂停",18,Paper);
    }
    string Compass()
    {
        float angle=hall.Bearing;
        if(hall.Remaining<.25f)return "已到达";
        if(Mathf.Abs(angle)<11)return "前方";
        if(Mathf.Abs(angle)>161)return "后方";
        return (angle>0?"右转 ":"左转 ")+Mathf.Abs(angle).ToString("F0")+"°";
    }
    Vector2 ToCanvas(Vector3 p)
    {
        Vector3 pt=hall.rig.cam.WorldToScreenPoint(p);
        if(pt.z<0)return new Vector2(-300,-300);
        return new Vector2((pt.x-xInset)/screenScale,(Screen.height-pt.y-yInset)/screenScale);
    }
    void DrawTarget()
    {
        var pt=ToCanvas(Station.World(Current.stop)+Vector3.up*.38f);
        if(pt.x<18||pt.x>1422||pt.y<40||pt.y>737)return;
        if(view==2) {
            Vector2 last=ToCanvas(hall.rover.body.position);
            foreach(var p in hall.route){
                var dest=ToCanvas(Station.World(p));Line(last,dest,3,RGB("007B70"));last=dest;
            }
        }
        if(hall.Remaining<1.0f && view!=2)return;
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(45,pt);
        Box(pt.x-15,pt.y-15,30,30,Night);
        Box(pt.x-11,pt.y-11,22,22,Warning);
        GUI.matrix=old;
        Center(pt.x-18,pt.y-18,36,36,(run.Completed+1).ToString(),16,Night,true);
    }
    void DrawReview()
    {
        Plate(45,106,507,580);
        if(!guiding){
            if(Button(45,699,295,"拍照与上报    K",true,54)){TakePhoto();return;}
            if(Button(353,699,199,"异常记录    U",false,54)){ListFiles();return;}
        }
        Label(83,143,409,exam==null?$"模拟观察记录    /    点位  0{run.Completed+1}":$"现场核对    /    第 {area*3+run.Completed+1} 项",18,Accent);
        Label(81,190,436,Current.title,32,Paper,56,true);
        Box(82,268,425,1,RGB("435962"));
        Label(82,284,424,Current.prompt,23,Paper,105);
        Label(82,400,420,exam==null?"根据这条记录，是否需要进一步复核？":"观察右侧现场，与左侧要求是否一致？",18,Soft,44);
        if(Button(82,462,430,"1     信息一致",false,53))Choose(false);
        else if(Button(82,526,430,"2     标为待复核",false,53))Choose(true);
        Label(82,590,433,guiding?"先阅读模拟记录，再对照示范判断。":hint!=""?hint:exam!=null?"提交后不可修改，全部完成后显示依据":"Tab   查阅知识索引",16,hint==""?Soft:Warning,61);
    }
    void DrawResult()
    {
        Plate(54,73,642,659);
        Label(97,110,535,"完成巡检   /   "+hall.zone.title,34,Paper,62,true);
        Label(98,182,540,$"行驶 {hall.distanceTravelled:F1} m    ·    用时 {seconds:F1} s    ·    误判 {run.Errors} 次",19,Accent);
        for(int i=0;i<run.Count;i++){
            var t=hall.zone.items[i];float y=244+114*i;
            Box(98,y,552,1,RGB("3A545D"));
            Label(98,y+14,405,$"0{i+1}    {t.title}",20,Paper,33,true);
            Label(548,y+14,104,t.flag?"需复核":"一致",19,t.flag?Warning:Accent);
            Label(98,y+45,536,t.reason,18,Soft,58);
        }
        if(guiding){Label(98,634,540,"以上为自动示范结果，不计入个人考核成绩。",18,Accent);return;}
        if(Button(98,615,255,"选择区域   H"))Home(area);
        if(Button(371,615,277,"下一任务   →",true)){Home((area+1)%3);Begin();}
        Label(98,673,531,"本次结果仅用于教学演示    /    R  重新练习",15,Soft);
    }
    void DrawPause()
    {
        Blank();Plate(487,167,466,473);
        Label(535,204,364,"暂停与选项",30,Paper,52,true);
        if(Button(535,279,366,"继续    Esc",true))paused=false;
        if(Button(535,343,366,"客流模式    /    "+hall.crowd.Mode))hall.crowd.Set((hall.crowd.Density+1)%3);
        if(Button(535,407,366,exam!=null?"退出考核":"返回区域选择")){if(Unsaved)ConfirmLeave(false);else Home(area);}
        if(Button(535,471,366,"退出程序"))Application.Quit();
        Label(536,548,368,"位置与客流为模拟值，请以现场指引为准。",15,Soft);
    }
    void DrawIndex()
    {
        Blank();Plate(211,39,1018,735);Label(252,66,420,"知识索引",32,Accent,52,true);
        if(Button(762,69,210,"查看机器人结构")){OpenStudio();return;}
        if(Button(1006,69,180,"返回    Esc"))library=false;
        Label(254,139,103,"检索",19,Paper);
        var input=new GUIStyle(GUI.skin.textField){font=font,fontSize=22,padding=new RectOffset(12,12,4,4)};
        search=GUI.TextField(new Rect(337,134,635,43),search,32,input);
        if(Button(1006,132,180,"清空"))search="";
        int n=0;
        for(int i=0;i<Entries.GetLength(0);i++){
            if(!(Entries[i,0]+Entries[i,1]).Contains(search.Trim()))continue;
            float y=197+n++*109;
            Box(252,y,934,1,RGB("3E545F"));
            Label(253,y+7,751,Entries[i,0],20,Accent);
            Label(253,y+42,759,Entries[i,1],18,Paper,57);
            Diagram(1050,y+16,i);
        }
        if(n==0)Label(253,258,795,"无匹配条目。试试“分区”“轮式”或“离线”。");
    }
    void Diagram(float x,float y,int i)
    {
        Box(x,y,125,78,RGB("213C4B"));
        if(i==0) {
            for(int j=0;j<3;j++)Box(x+17+31*j,y+13,28,51,j==1?Accent:Soft);
        }else if(i==1) {
            Box(x+22,y+31,81,19,Paper);
            Box(x+58,y+16,10,20,Accent);Box(x+47,y+10,32,10,Accent);
            Box(x+31,y+48,17,15,Accent);Box(x+76,y+48,17,15,Accent);
        }else if(i==2) {
            for(int j=0;j<5;j++)Box(x+26+15*j,y+33-5*j,10,10+j*10,Accent);
        }else if(i==3) {
            Box(x+26,y+15,73,48,Night);Center(x+26,y+15,73,48,"!",26,Warning,true);
        }else{
            Box(x+24,y+38,75,3,Accent);
            for(int j=0;j<3;j++)Box(x+19+36*j,y+32,14,14,j==1?Warning:Accent);
        }
    }
}
