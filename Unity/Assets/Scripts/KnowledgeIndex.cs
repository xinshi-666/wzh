using UnityEngine;
using System.Collections.Generic;
using static HallKit;

public partial class MetroDemo
{
    // Source keys and reading limits are listed in docs/requirements.md.
    static readonly string[] groups={"全部","分类","原理","案例","实操"};
    static readonly string[,] topics={
        {"轮式巡检机器人","底盘 轮胎 移动平台","轮式底盘通过车轮转动行驶。本机模型有四个车轮，活动范围限定在站厅平面。","观察车身两侧的驱动轮。进入机器人结构页选 4，比较两侧轮组的运动。","教材 01 · 第 13 章   /   本机示意模型","车轮支撑|轮组驱动|站厅平移"},
        {"足式与轮式","步足 四足 机器狗 腿","足式平台用腿交替支撑，轮式平台以车轮滚动前进。识别类型时先看机器人与地面的接触方式。","对照图中的关节和支撑点。本程序可驾驶轮式平台，足式仅用于比较。","分类示意   /   企业机型仍待核实","抬脚|摆动|落脚支撑"},
        {"按巡检对象分类","站厅 车辆 巡检对象","按工作对象区分站厅设施巡检和列车检修。前者关注乘客区域的设施状态，后者关注车体部件。","同一张故障图片需要对应正确的点位和设备。不要把列车检修步骤直接套到站厅。","本机教学分类   /   案例 04","确定场所|核对对象|匹配任务"},
        {"差速转向","轮速 左转 右转 旋转","理想差速模型中，两侧轮速相同且方向一致时直行，两侧轮速不同则转向。等速反向可原地转动。","本机按 A 或 D 转向。图中为左右轮相反运动的示意，未计算轮胎滑移。","教材 01 · 第 13 章   /   运动学简化","左轮后退|右轮前进|原地转向"},
        {"测距与遮挡","雷达 LiDAR 激光 扫描 回波","本机在水平面每隔 2° 发出一条模拟射线，保留 6 米内最近的交点。近处乘客可能挡住远处设备。","按 L 开关扫描。读数从车体中心计算。扫描只帮助观察，移动避障另行判断。","教材 02 · 感知概念   /   参数来自本程序","发出射线|近处相交|远处遮挡"},
        {"摄像头与视角","镜头 云台 车载 俯视 跟随","跟随视角能看见车身，车载视角反映前方遮挡，俯视视角便于理解通道边界。","按 V 切换。到点后按 E 使用固定观察机位，画面会与驾驶视角有所不同。","本机观察机制","跟随|车载|俯视"},
        {"龙翔桥站客流分区","杭州 地铁 安检 售票 闸机","公开改造报道提到 A、B 通道安检及 A、D 出入口附近的明装售票机。本程序按这些特征搭建示意站厅。","在首页按 C 对照排队、购票和验票。模拟时长、旅客比例和具体通道未实测。","公开资料 03   /   杭州网，2024-07-02","安检|购票或持码|进闸"},
        {"常州地铁车辆检修","铁宝 车辆 车底 图像 案例","常州地铁在 2 号线试运行电客车检修机器人，利用图像采集与分析辅助检查车辆部件。","思考哪些方法可以迁移到站厅。可以借鉴按部件记录图像的思路，车辆检查项目需要重新定义。","公开案例 04   /   江苏省国资委，2023-03-24","识别部件|采集图像|分析异常"},
        {"信息屏离线","断网 时间戳 屏幕 待更新","模拟案例中，信息屏保留旧画面但数据停止刷新。仅凭屏幕亮着无法判断信息是否为最新。","核对采集时刻、设备编号和画面提示。若证据不足，按本机练习要求标记待复核。","本机模拟案例   /   不代表真实车站故障","核对编号|比对时间|记录差异"},
        {"启动与安全让行","移动 操控 W A S D G 驾驶","选区后按 Enter，观察目标和地图。W、S 前进或后退，A、D 转向，G 切换辅助行驶。","前方有乘客时先松开移动键。观察通道，确认本次模拟路径可用后再前进。机器人不能穿过闸机。","本机操作说明   /   非实机规程","确认路线|观察通道|移动与让行"},
        {"到点判断与取证","异常 上报 拍照 记录 K U","靠近点位至 1.5 米内按 E。查看设备和要求，按 K 拍照，填写分类和备注，可保存草稿或模拟上报。","按 U 查看本机记录。取证不自动作答，返回后按 1 确认一致，按 2 标为待复核。","本机操作说明   /   不向外部发送","到点观察|拍照记录|提交判断"},
        {"考核与复盘","评分 错题 CSV 成绩","首页按 F 开始考核。每项只记录首次判断，完成九点后可逐项回看依据。","点击错题再练重新判断，复习不会覆盖原成绩。需要留存时请在离开前导出 CSV。","本机操作说明   /   非岗位认证","独立判断|回看依据|错题再练"}
    };
    int group,selected,bookPage;
    readonly List<int> matches=new();
    void FindTopics(){
        matches.Clear();
        string[] words=search.Trim().Split(new[]{' ','　'},System.StringSplitOptions.RemoveEmptyEntries);
        for(int i=0;i<topics.GetLength(0);i++){
            int category=1+i/3;
            if(group!=0 && category!=group)continue;
            string haystack=groups[category];
            for(int c=0;c<6;c++)haystack+=" "+topics[i,c];
            if(System.Array.TrueForAll(words,w=>haystack.IndexOf(w,System.StringComparison.OrdinalIgnoreCase)>=0))matches.Add(i);
        }
        selected=matches.Count==0?-1:matches[0];bookPage=0;
    }
    string previousQuery;
    void DrawIndex(){
        Blank();Plate(61,40,1318,729);
        Label(103,67,392,"巡检知识索引",32,Paper,54,true);
        if(Button(955,68,190,"机器人结构")){OpenStudio();return;}
        if(Button(1160,68,175,"返回   Esc")){library=false;return;}
        var input=new GUIStyle(GUI.skin.textField){font=font,fontSize=21,padding=new RectOffset(12,12,5,5)};
        Label(104,142,78,"检索",19,Soft);
        search=GUI.TextField(new Rect(170,139,398,44),search,36,input);
        if(Button(584,138,100,"清空",false,46)){search="";group=0;previousQuery=null;GUI.FocusControl(null);}
        for(int c=0;c<5;c++){
            if(Button(710+126*c,138,119,groups[c],group==c,46)){group=c;previousQuery=null;}
        }
        if(previousQuery!=search){FindTopics();previousQuery=search;}
        Label(104,208,426,$"检索到 {matches.Count} 条    /    空格分隔多个关键词",16,Soft);
        if(selected<0){Center(160,381,1120,62,"没有匹配条目，请清空筛选或试试“轮式”“雷达”“离线”。",23,Paper);return;}
        for(int j=0;j<6 && j+bookPage*6<matches.Count;j++){
            int i=matches[bookPage*6+j];float y=261+66*j;
            bool active=selected==i;
            Box(102,y,408,57,RGB(active?"175354":"203641"));
            if(active)Box(102,y,4,57,Accent);
            Label(122,y+10,60,groups[i/3+1],16,Accent);
            Label(184,y+10,313,topics[i,0],19,Paper);
            if(GUI.Button(new Rect(102,y,408,57),"",GUIStyle.none))selected=i;
        }
        if(bookPage>0 && Button(103,674,127,"上一页"))selected=matches[--bookPage*6];
        Center(237,675,134,45,$"{bookPage+1} / {(matches.Count+5)/6}",17,Soft);
        if((bookPage+1)*6<matches.Count && Button(380,674,130,"下一页"))selected=matches[++bookPage*6];
        Box(540,219,1,500,RGB("395565"));
        Label(585,212,731,topics[selected,0],30,Paper,57,true);
        Diagram(588,283,selected);
        Label(587,477,725,topics[selected,2],21,Paper,91);
        Label(587,575,725,topics[selected,3],19,Soft,93);
        Label(587,683,728,topics[selected,4],17,Accent);
    }
    void Diagram(float x,float y,int i){
        Box(x,y,731,182,RGB("162F3E"));
        string[] captions=topics[i,5].Split('|');
        for(int j=0;j<3;j++){
            float cx=x+123+240*j,cy=y+76;
            void Bar(float dx,float dy,float w,float h,Color c)=>Box(cx+dx,cy+dy,w,h,c);
            void Stroke(float ax,float ay,float bx,float by,Color c)=>Line(new Vector2(cx+ax,cy+ay),new Vector2(cx+bx,cy+by),4,c);
            if(i==0 || i==1){
                Bar(-45,-28,90,33,Paper);Bar(-9,-49,18,22,Soft);Bar(-24,-51,48,14,Accent);
                foreach(int a in new[]{-1,1}){
                    float u=31*a;
                    if(i==0){Bar(u-12,4,24,21,Soft);Bar(u-6,9,12,10,Accent);}
                    else{float v=u+(j-1)*14*a;Stroke(u,3,v+11,20,Soft);Stroke(v+11,20,v,j==1&&a<0?24:41,Accent);}
                }
                if(i==0 && j>0)Center(cx+44,cy-48,44,55,"→",30,Accent);
            }else if(i==3){
                Bar(-32,-31,64,61,Soft);Bar(-42,-28,15,56,Accent);Bar(27,-28,15,56,Accent);
                if(j!=1)Center(cx-80,cy-34,40,65,"↓",31,Paper);
                if(j!=0)Center(cx+40,cy-34,40,65,"↑",31,Paper);
            }else if(i==4){
                Bar(-73,-10,20,20,Paper);Bar(10,-27,10,54,Warning);Bar(62,-37,9,74,Soft);
                Stroke(-53,0,9,0,Accent);Stroke(-53,0,60,-34,Accent);
                if(j==1)Bar(3,-6,12,12,Warning);
                if(j==2)Center(cx+20,cy-18,40,35,"×",25,Warning);
            }else if(i==5 || i==9){
                Bar(-79,27,158,4,Soft);
                Bar(39,-33,23,59,Warning);
                Bar(-21,3,42,24,Accent);Bar(-6,-14,12,17,Accent);
                if(i==5){
                    float ex=j==0?-60:j==1?0:4,ey=j==0?-37:j==1?-14:-62;
                    Stroke(ex,ey,39,-32,Paper);Stroke(ex,ey,39,19,Soft);Bar(ex-6,ey-6,12,12,Paper);
                }else Center(cx-61,cy-54,104,39,new[]{"M","W / S","G"}[j],24,Paper,true);
            }else if(i==6){
                if(j==0){Bar(-60,-23,79,46,Soft);Bar(-37,-14,35,26,Night);Bar(-79,25,154,7,Accent);}
                if(j==1){Bar(-27,-45,54,87,Soft);Bar(-21,-31,42,28,Night);Bar(-15,16,30,5,Accent);}
                if(j==2){Bar(-52,-24,21,62,Soft);Bar(31,-24,21,62,Soft);Center(cx-28,cy-32,56,54,"↑",34,Accent);}
            }else if(i==2 || i==7){
                Bar(-66,-25,132,52,Paper);
                for(int k=0;k<4;k++)Bar(-57+30*k,-17,24,21,Night);
                Bar(-43,27,21,12,Soft);Bar(23,27,21,12,Soft);
                if(j>0){Bar(-6,6,56,4,Warning);Bar(-6,6,4,40,Warning);Bar(49,6,4,40,Warning);Bar(-6,45,59,4,Warning);}
                if(j==2)Center(cx+43,cy-55,50,45,"?",30,Warning,true);
            }else{
                Bar(-73,-43,146,87,Soft);Bar(-68,-38,136,77,Night);
                if(i==8)Center(cx-65,cy-35,130,70,new[]{"D02","08:16","离线"}[j],23,j==2?Warning:Accent,true);
                else if(i==10){
                    Center(cx-63,cy-33,126,63,new[]{"E","K","1 / 2"}[j],26,Accent,true);
                }else{
                    for(int k=0;k<3;k++){
                        Bar(-46,-22+k*17,12,12,k==1 && j>0?Warning:Accent);
                        Bar(-20,-19+k*17,56,6,Soft);
                    }
                    if(j==2)Center(cx+30,cy-33,36,66,"↺",21,Accent);
                }
            }
            if(j<2)Center(cx+90,cy-25,60,50,"→",26,Soft);
            Center(cx-101,cy+52,202,42,captions[j],19,Paper,true);
        }
    }
}
