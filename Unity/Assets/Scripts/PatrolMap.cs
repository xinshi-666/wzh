using UnityEngine;
using static ConcoursePlan;
using static HallKit;

public partial class MetroDemo
{
    void MiniMap()
    {
        float cz=hall.zone.side==0?Mathf.Clamp(hall.Position.y,-11,11):hall.zone.side*29;
        Plate(1130,142,282,288);
        var rect=new Rect(1146,159,250,233);
        GUI.BeginGroup(rect);
        PlanView(125,116.5f,10.15f,cz,false);
        GUI.EndGroup();
        Label(1146,393,254,"N ↑     "+hall.zone.title+"     M 地图",15,Soft);
    }

    void PlanView(float cx,float cy,float scale,float cz,bool full)
    {
        Vector2 Point(Vector2 p)=>new Vector2(cx+p.x*scale,cy-(p.y-cz)*scale);
        void Area(float x,float z,float w,float d,Color color){
            var v=Point(new Vector2(x,z));Box(v.x-scale*w/2,v.y-scale*d/2,w*scale,d*scale,color);
        }
        Area(0,0,24,76,RGB("304B56"));
        Area(0,0,24,42,RGB("28585D"));
        foreach(var b in hall.plan.blocks){
            var r=b.area;
            Area(r.center.x,r.center.y,r.width,r.height,RGB("10222E"));
        }
        if(eventRow!=null){
            Vector2 marker=Point(new Vector2(eventRow.targetX,eventRow.targetZ));
            Box(marker.x-7,marker.y-7,14,14,RangeScan.Signal);
            if(full)Label(635,469,500,"粉色方块   "+eventRow.device+"    /    "+(eventRow.Submitted?"已模拟上报":"草稿"),17,RangeScan.Signal);
        }
        foreach(var b in Banks){
            int s=b.side;
            for(int i=0;i<b.Count;i++){
                float x=b.Lane(i);
                Area(x,b.Z,b.Gap(i)*.78f,1.22f,b.Wide(i)?RGB("57C5FA"):Soft);
            }
            float stream=b.east>0?7.34f:-8.45f;
            Vector2 from=Point(new Vector2(stream,s*32.1f)),to=Point(new Vector2(stream,s*16.8f));
            if(b.east<0)(from,to)=(to,from);
            var col=b.east>0?Accent:Warning;
            Line(from,to,2,col);
            Vector2 offset=(from-to).normalized*8;
            Line(to,to+offset+Vector2.right*5,2,col);Line(to,to+offset-Vector2.right*5,2,col);
            var tag=Point(new Vector2(b.east*6.71f,s*36f));
            Center(tag.x-12,tag.y-11,24,22,b.Letter,full?18:14,Paper,true);
        }
        if(full){
            foreach(int s in new[]{1,-1}){
                var stair=Point(new Vector2(0,s*11.25f));
                Center(stair.x-22,stair.y-25,44,50,"楼梯\n扶梯",13,Soft);
            }
        }
        if(run.Completed<run.Count){
            Vector2 last=Point(hall.Position);
            foreach(var v in hall.route){Vector2 next=Point(v);Line(last,next,3,Accent);last=next;}
        }
        for(int i=0;i<3;i++){
            Vector2 u=Point(hall.zone.items[i].stop);
            var c=i==run.Completed?Warning:i<run.Completed?Accent:Soft;
            Box(u.x-9,u.y-9,18,18,c);
            Center(u.x-9,u.y-9,18,18,(i+1).ToString(),13,Night,true);
        }
        Vector2 pos=Point(hall.Position);Vector2 tip=Point(hall.Position+hall.Facing*1.42f);
        Line(pos,tip,4,Paper);
        Box(pos.x-6,pos.y-6,12,12,LineOne);
        Box(pos.x-3,pos.y-3,6,6,Paper);
    }
    void DrawPlan()
    {
        Blank();
        Plate(230,28,980,754);
        PlanView(443,405,9.28f,0,true);
        Label(274,52,42,"N ↑",17,Accent);
        Label(635,65,525,"龙翔桥站    /    B1 站厅",31,Paper,60,true);
        Label(635,135,530,"功能关系示意    ·    不用于现场导航或疏散",17,Warning);
        Label(635,208,510,"38  条闸机通道      18  条双向      6  条宽通道",20,Paper,54,true);
        Label(635,286,509,"A / B 北厅和 C / D 南厅的非付费区不贯通。本次演练采用东进、西出模拟客流，箭头只表示演练方向。",19,Soft,94);
        Label(635,403,510,"青色箭头   进站          黄色箭头   出站",18,Paper);
        Label(635,442,510,"蓝色通道   宽闸机       红色方块   机器人",18,Paper);
        Label(635,505,484,"数字标记为当前区域的巡检点。路线按模型障碍生成，切换区域会重新部署机器人。",19,Soft,82);
        Label(635,600,510,"根据公开资料重构，具体位置、尺寸和客流待实测。",16,Soft);
        if(Button(636,674,235,"返回    M / Esc",true))chart=false;
    }
}
