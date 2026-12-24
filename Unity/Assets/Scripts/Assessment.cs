using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using static ConcoursePlan;

public partial class MetroDemo
{
    sealed class Assessment
    {
        public readonly InspectionSet set;
        public Assessment(InspectionSet scenario){set=scenario;}
        public readonly List<(Item point,bool answer,int zone,string flow)> rows=new();
        public float metres,driveTime;
        public int Correct => rows.FindAll(r=>r.answer==r.point.flag).Count;
        public string saved;
        static string Verdict(bool flag)=>flag?"待复核":"一致";
        public void Export(string folder)
        {
            if(saved!=null)return;
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"Patrol-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".csv");
            var csv=new StringBuilder("模拟区域,点位,提交时模拟客流,核对要求,首次判断,参考判断,判定,依据,场次编号\r\n");
            foreach(var r in rows){
                var t=r.point;
                string[] cells={Zones[r.zone].title,t.title,r.flow,t.prompt,Verdict(r.answer),
                    Verdict(t.flag),r.answer==t.flag?"正确":"误判",t.reason,"LX-"+set.Code};
                csv.AppendLine(string.Join(",",Array.ConvertAll(cells,c=>"\""+c.Replace("\"","\"\"")+"\"")));
            }
            csv.AppendLine("正确数,总点数,行驶距离(m),驾驶阶段(s)");
            csv.AppendLine(FormattableString.Invariant($"{Correct},{rows.Count},{metres:F1},{driveTime:F1}"));
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var w=new StreamWriter(stream,new UTF8Encoding(true)))w.Write(csv.ToString());
            saved=path;
        }
    }
    Assessment exam;
    bool confirmReset;
    bool Unsaved => exam!=null && exam.rows.Count>0 && exam.saved==null;
    void ConfirmLeave(bool restart){
        leaving=true;confirmReset=restart;
        paused=true;
    }
    void LeavePanel(){
        Blank();Plate(414,242,612,323);
        Label(461,275,535,confirmReset?"重新开始全站考核？":"退出全站考核？",29,Paper,53,true);
        Label(461,345,523,$"已提交 {exam.rows.Count} 项。继续操作将丢失本次未保存的成绩。",18,Soft,64);
        if(Button(461,450,242,"取消    Esc",true))leaving=paused=false;
        if(Button(731,450,245,confirmReset?"放弃并重新考核":"放弃并返回首页")){
            if(confirmReset)StartExam();else Home(0);
        }
    }
    bool MoreZones => area+1<Zones.Length;
    int previousSet=-1;
    void StartExam(){StartExamWith(InspectionSet.Draw(previousSet));}
    void StartExamWith(InspectionSet scenario){
        Home(0);
        exam=new Assessment(scenario);
        previousSet=scenario.mask;
        hall.evidence.Show(scenario);
        run=scenario.Session(area);
        run.Begin();
        hall.Place(0);DeployEvent();Speak(2);
    }
    void ContinueExam(){
        if(!MoreZones)return;
        var ongoing=exam;
        Home(area+1);
        exam=ongoing;
        hall.evidence.Show(exam.set);
        run=exam.set.Session(area);
        hall.Place(area);DeployEvent();
        run.Begin();
    }
    void SaveExam(){
        try{
            exam.Export(Path.Combine(Application.persistentDataPath,"Reports"));
            hint="已保存到本机";
        }catch(Exception e){
            hint="保存失败，请检查磁盘空间与目录权限后重试";
            Debug.LogWarning(e.Message);
        }
    }
    void ExamResult(){
        Blank();
        if(MoreZones){
            Plate(398,241,644,328);
            Label(446,279,553,hall.zone.title+"   /   已完成",29,Paper,52,true);
            Label(446,346,552,$"已提交 {exam.rows.Count} 项，全部完成后公布结果。",20,Accent);
            Label(446,392,552,"下一站区将重新部署机器人，保留已有判断。",18,Soft);
            if(Button(446,461,548,"前往 "+Zones[area+1].title+"     Enter",true))ContinueExam();
            return;
        }
        Plate(104,40,1232,730);
        Label(151,64,560,$"全站考核    /    {exam.Correct} 项正确",32,Paper,58,true);
        Label(760,77,533,$"误判 {exam.rows.Count-exam.Correct} 项     行驶 {exam.metres:F1} m     驾驶阶段 {exam.driveTime:F1} s",19,Accent);
        Label(152,137,270,"区域   /   观察点",17,Soft);
        Label(420,137,230,"你的判断       参考判断",17,Soft);
        Label(660,137,560,"判读依据",17,Soft);
        for(int i=0;i<exam.rows.Count;i++){
            var r=exam.rows[i];float y=181+i*50;
            bool ok=r.answer==r.point.flag;
            Box(150,y,1138,1,HallKit.RGB("36515B"));
            if(!ok)Box(137,y+8,4,34,Warning);
            Label(152,y+7,255,new[]{"北厅","南厅","中央"}[r.zone]+"   "+r.point.title,18,Paper);
            Label(420,y+7,110,r.answer?"待复核":"一致",18,ok?Accent:Warning);
            Label(535,y+7,115,r.point.flag?"待复核":"一致",18,Paper);
            Label(660,y+7,497,r.point.reason,17,ok?Soft:Warning);
            if(Button(1177,y+6,111,"回看",false,38)){OpenRecap(i);return;}
        }
        string note=hint!=""?hint:retryNote!=""?retryNote:"黄色表示误判。点击回看可重现本题的设备状态。";
        Label(152,636,1100,$"题组 LX-{exam.set.Code}     /     {note}",16,Soft);
        if(exam.Correct<exam.rows.Count && Button(632,692,236,"错题再练")){StartCorrection();return;}
        if(Button(152,692,220,"返回首页   H")){if(Unsaved)ConfirmLeave(false);else Home(0);return;}
        if(Button(392,692,220,"重新考核   R")){if(Unsaved)ConfirmLeave(true);else StartExam();return;}
        if(exam.saved==null){
            if(Button(991,692,296,"导出成绩   CSV",true))SaveExam();
        }else if(Button(991,692,296,"打开成绩目录",true)){
            Application.OpenURL(new Uri(Path.GetDirectoryName(exam.saved)).AbsoluteUri);
        }
    }
}
