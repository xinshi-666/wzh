using UnityEngine;
using System.IO;
using System.Collections;
using Phase=PatrolSession.Phase;

public partial class MetroDemo
{
    static void Require(bool ok,string condition)
    {
        if(!ok)throw new System.Exception("Patrol smoke: "+condition);
    }
    IEnumerator Smoke()
    {
        Application.logMessageReceived+=ExitFailedSmoke;
        yield return new WaitForSecondsRealtime(.55f);
        yield return Capture("home");
        for(int i=0;i<9;i++){
            for(int state=0;state<3;state++){
                CompareAt(i,state);
                Require(ExamplePoint.flag==(state!=0) && hall.evidence.VisibleState(i)==state,"comparison state");
                for(int other=0;other<9;other++)
                    if(other!=i)Require(!hall.evidence.IsFault(other),"comparison isolation");
            }
            yield return Capture("compare"+i);
        }
        CompareAt(9,0);
        Require(comparison==0,"comparison next");
        CompareAt(-1,1);
        Require(comparison==8,"comparison previous");
        CloseComparison();
        Require(comparison==-1 && exam==null && run.State==Phase.Ready,"comparison exit");
        for(int i=0;i<9;i++)Require(hall.evidence.VisibleState(i)==((InspectionSet.Practice>>i)&1),"comparison reset");
        Debug.Log("COMPARE_CHECKS_OK 27");
        if(speech[0]){
            for(int i=0;i<speech.Length;i++){
                Require(speech[i] && speech[i].length>1 && speech[i].length<5,"voice asset");
                Speak(i);
                Require(cue==i && narrator.clip==speech[i],"voice binding");
            }
            narrator.Stop();
            Debug.Log("VOICE_BINDINGS_OK");
        }
        var sensorPoint=new Vector2(9,28);
        var targets=new[]{new Vector2(10,28),new Vector2(11.5f,28)};
        float distance=RangeScan.Measure(hall.plan,sensorPoint,Vector2.right,targets,0,out var label);
        Require(label=="售票机" && Mathf.Abs(distance-1.87f)<.002f,"scanner fixed return");
        distance=RangeScan.Measure(hall.plan,sensorPoint,Vector2.right,targets,2,out label);
        Require(label=="乘客" && Mathf.Abs(distance-.73f)<.002f,"scanner first return");
        distance=RangeScan.Measure(hall.plan,new Vector2(10,10),Vector2.right,targets,0,out label);
        Require(label=="站厅边界" && Mathf.Abs(distance-1.86f)<.002f,"scanner wall");
        distance=RangeScan.Measure(hall.plan,new Vector2(-6,8),Vector2.up,targets,0,out label);
        Require(label==null && distance==6,"scanner max range");
        Debug.Log("RANGE_SCAN_OK");
        var item=hall.sceneEvent;
        int fixedCount=hall.plan.blocks.Count;
        for(int z=0;z<3;z++){
            item.Select(z);hall.Place(z);
            var origin=hall.Position;
            if(z==0){scan.Sample(hall);Require(!scan.visible,"no fall alert while standing");}
            item.Tick(2);
            scan.Sample(hall);
            Require(scan.visible && scan.eventRange>0 && scan.eventRange<6,"direct event "+z);
            Require(hall.plan.Contact(item.Center)==item.Target.label,"event footprint");
            Vector2 delta=(item.Center-origin).normalized;
            var screen=Vector2.Lerp(origin,item.Center,.45f);
            var occluders=new[]{screen,item.Center+Vector2.right*.85f};
            Require(!RangeScan.InSight(hall.plan,item,origin,occluders,1,out _),"passenger in sightline");
            if(z==1)Require(!RangeScan.InSight(hall.plan,item,origin,new[]{occluders[1]},1,out _),"attended bag");
            Require(!RangeScan.InSight(hall.plan,item,item.Center-delta*7,occluders,0,out _),"out of range");
            var wall=new ConcoursePlan.Block(screen.x,screen.y,.6f,.6f,"测试遮挡");
            hall.plan.blocks.Add(wall);
            scan.Sample(hall);Require(!scan.visible,"blocked by wall");
            hall.plan.blocks.Remove(wall);
            foreach(var stop in hall.zone.items){
                var route=hall.plan.Route(origin,stop.stop);
                Require(route.Count>0,"event detour");
                foreach(var stepPos in route){
                    Require(hall.plan.Clear(origin,stepPos),"event clearance");
                    origin=stepPos;
                }
            }
            item.Select(-1);
            Require(hall.plan.blocks.Count==fixedCount && hall.plan.Contact(occluders[1],.01f)==null,"reset footprint");
        }
        Home(0);
        Debug.Log("EVENT_SIGHT_OK 3");
        eventMode=0;
        Require(hall.crowd.CheckFooting(),"stair clearance and turn continuity");
        Debug.Log("FOOTING_OK");
        var stream=hall.crowd;
        foreach(int load in new[]{1,2}){
            stream.Set(load);
            int maxWaiting=0;
            for(int i=0;i<1600;i++){
                stream.Tick(.05f,Vector3.zero);
                maxWaiting=Mathf.Max(maxWaiting,stream.Waiting);
                if(i==799 || i==1599)Debug.Log($"FLOW {load} {i} screened={stream.Screened} sold={stream.Sold} in={stream.Entries} out={stream.Exits} wait={maxWaiting}");
            }
            Require(stream.Screened>=6 && stream.Sold>=3 && stream.Entries>=6 && stream.Exits>=6,"passenger service");
            Require(load==1 || maxWaiting>0,"queue");
            Require(stream.AllLanesUsed,"all six lanes must cycle twice");
        }
        stream.Set(0);stream.Tick(.1f,Vector3.zero);
        Require(stream.VisibleCount==0 && !stream.Buying && !stream.Passing && !stream.Checking,"empty station");
        stream.Set(1);
        StartWatch();
        for(int i=0;i<18;i++)stream.Tick(.05f,hall.rover.body.position);
        for(int i=0;i<4;i++){
            if(i==2)for(int j=0;j<11;j++)stream.Tick(.05f,hall.rover.body.position);
            focus=i;
            yield return Capture("flow"+i);
        }
        focus=1;
        for(int i=0;i<45;i++)stream.Tick(.05f,hall.rover.body.position);
        yield return Capture("pay");
        for(int i=0;i<43;i++)stream.Tick(.05f,hall.rover.body.position);
        yield return Capture("collect");
        EndWatch();
        Require(!watch && stream.Density==1,"return from observation");
        chart=true;yield return Capture("map");chart=false;
        library=true;yield return Capture("index");
        Require(matches.Count==12,"topic count");
        search="雷达 lidar";FindTopics();
        Require(selected==4 && matches.Count==1,"multiple keywords and case");
        yield return Capture("knowledge");
        search="常州地铁车辆检修";FindTopics();
        Require(selected==7,"case by name");
        search="不存在的资料";FindTopics();
        Require(selected==-1 && matches.Count==0,"empty search");
        search="";group=4;FindTopics();Require(matches.Count==3,"category");
        group=0;FindTopics();previousQuery="";
        Debug.Log("INDEX_CHECKS_OK");
        OpenStudio();
        var initial=hall.rover.body.position;
        for(int part=0;part<4;part++){
            lab.Select(part);
            lab.Pose(hall.rig.cam,1);
            yield return Capture("studio"+part);
            var pt=hall.rig.cam.WorldToViewportPoint(lab.Anchor());
            Require(pt.x>.33f && pt.x<1 && pt.y>.1f && pt.y<.9f,"studio focus");
        }
        lab.split=false;lab.Pose(hall.rig.cam,1);
        yield return Capture("assembled");
        Require(Vector3.Distance(lab.sample.laser.localPosition,hall.rover.laser.localPosition)<.001f,"assembly");
        CloseStudio();
        Require(library && hall.rover.body.position==initial && !lab.sample.body.gameObject.activeSelf,"studio restore");
        library=false;
        Debug.Log("ROBOT_STUDIO_OK");
        for(int j=0;j<3;j++){
            Home(j);Begin();
            hall.crowd.Set(2);
            view=0;scan.Sample(hall);yield return Capture("hall"+j);
            if(j==0){view=2;yield return Capture("scanTop");view=0;}
            for(int i=0;i<run.Count;i++){
                view=i;
                Observe();hint="";
                Require(run.State==Phase.Driving,"premature observation");
                hall.TogglePilot();
                for(int n=0;n<2400 && hall.assisted;n++){
                    hall.crowd.Tick(.025f,hall.rover.body.position);
                    hall.Move(0,0,.025f);
                    seconds+=.025f;
                    Require(hall.plan.Contact(hall.Position)==null,"crossed barrier");
                    if(n%40==0)hall.rover.Scan(.1f);
                }
                Debug.Log($"PILOT {j}/{i} remaining={hall.Remaining:F2} location={hall.Position} {hall.blocked}");
                Require(hall.Remaining<.32f,"route did not finish");
                hint="";
                if(j==0)yield return Capture("view"+i);
                Observe();
                Require(run.State==Phase.Review,"cannot inspect");
                if(j==1 && i==1)yield return Capture("service");
                if(j==2 && i==0)yield return Capture("stairs");
                bool right=Current.flag;
                if(i==1){
                    Choose(!right);
                    Require(run.Errors==1,"retry");
                    if(j==0)yield return Capture("retry");
                }
                if(j==1 && i==2){
                    yield return Capture("ticket");
                    TakePhoto();
                    Require(photo && photo.width==1280 && photo.height==720,"photo size");
                    category=0;incident.notes="模拟检查：D02 显示暂停服务。";
                    yield return Capture("camera");
                    TakePhoto();
                    Require(incident.notes.Contains("D02"),"retake notes");
                    SavePhoto(false);
                    Require(fileView==FileView.Detail && !incident.Submitted,"draft");
                    string id=incident.id;
                    CloseFiles();
                    incidents=new IncidentLog(System.IO.Directory.GetParent(incidents.folder).FullName);
                    ListFiles();
                    Require(records.Count==1 && records[0].id==id,"reload local draft");
                    OpenFile(records[0]);SubmitPhoto();
                    Require(incident.Submitted && incident.receipt==incidents.Submit(incident),"idempotent receipt");
                    yield return Capture("receipt");
                    ListFiles();
                    Require(records.Count==1 && records[0].Submitted,"reload receipt");
                    yield return Capture("incidents");
                    CloseFiles();
                    Require(run.State==Phase.Review && run.Completed==2,"preserve inspection");
                    Debug.Log("INCIDENT_LOG_OK "+incidents.folder);
                }
                if(j==2 && i==2)yield return Capture("lift");
                Choose(right);
            }
            Require(run.State==Phase.Finished && run.Completed==3,"completion");
            if(j==0)yield return Capture("summary");
        }
        for(int mask=0;mask<512;mask++){
            var variant=new InspectionSet(mask);
            hall.evidence.Show(mask);
            for(int z=0;z<3;z++){
                var check=variant.Session(z);
                check.Begin();
                for(int k=0;k<3;k++){
                    bool flag=hall.evidence.IsFault(z*3+k);
                    Require(flag==variant.At(z,k).flag && check.Observe(k,.5f) && check.Submit(flag) && check.Errors==0,"scene scoring");
                }
            }
        }
        Debug.Log("SCENARIO_CHECKS_OK 512");
        for(int bits=1;bits<512;bits++){
            var mixed=InspectionSet.Draw(bits);
            Require(mixed.mask!=bits && mixed.mask!=InspectionSet.Practice &&
                mixed.alternate!=0 && mixed.alternate!=mixed.mask,"random mix");
            var set=new InspectionSet(bits,bits);
            hall.evidence.Show(set);
            for(int i=0;i<9;i++){
                int expected=(bits&(1<<i))==0?0:2;
                Require(hall.evidence.VisibleState(i)==expected && set.At(i/3,i%3).flag==(expected!=0),"alternate state");
            }
        }
        Debug.Log("ALTERNATE_CHECKS_OK 511");
        StartExamWith(new InspectionSet(0b100010101,0b100000001));
        for(int j=0;j<3;j++){
            for(int i=0;i<3;i++){
                hall.TogglePilot();
                for(int n=0;n<2400 && hall.assisted;n++){
                    hall.crowd.Tick(.025f,hall.rover.body.position);
                    hall.Move(0,0,.025f);seconds+=.025f;
                }
                Observe();
                Require(run.State==Phase.Review,"assessment arrival");
                int slot=j*3+i;
                Require(exam.set.State(slot)==hall.evidence.VisibleState(slot),"visible fault");
                if(slot==0){
                    TakePhoto();SavePhoto(true);
                    Require(incident.exercise.EndsWith("LX-115-101"),"incident scenario");
                    Require(incident.Submitted && exam.rows.Count==0 && run.State==Phase.Review,"report independent of score");
                    CloseFiles();
                }
                hall.evidence.Show(new InspectionSet(511,511));
                yield return Capture("variant"+slot);
                hall.evidence.Show(511);
                yield return Capture("fault"+slot);
                hall.evidence.Show(0);
                yield return Capture("clear"+slot);
                hall.evidence.Show(exam.set);
                if(i==2){
                    var pos=hall.Position;
                    OpenStudio();lab.Pose(hall.rig.cam,.1f);CloseStudio();
                    Require(hall.Position==pos && run.State==Phase.Review && exam.rows.Count==3*j+i,"preserve exam");
                }
                Choose(i==1?!Current.flag:Current.flag);
                Require(exam.rows.Count==j*3+i+1,"first answer");
            }
            Require(run.State==Phase.Finished && run.Errors==1,"assessment zone");
            if(MoreZones){yield return Capture("transfer");ContinueExam();}
        }
        Require(exam.Correct==6 && exam.metres>0 && exam.driveTime>0,"total");
        yield return Capture("assessment");
        OpenRecap(3);
        yield return Capture("recap");
        StartCorrection();
        Require(recap==1,"only missed questions");
        yield return Capture("correction");
        for(int k=0;k<3;k++){
            Require(recap==1+k*3,"missed sequence");
            bool expected=exam.rows[recap].point.flag;
            Retry(expected);Retry(!expected);
            if(k==0)yield return Capture("explained");
            NextError();
        }
        Require(recap==-1 && mastered==3 && repeated==3 && exam.Correct==6 && exam.rows.Count==9,"immutable result");
        Debug.Log("RECAP_CHECKS_OK");
        exam.Export(Application.temporaryCachePath);
        var lines=File.ReadAllLines(exam.saved);
        Require(lines.Length==12 && lines[1].Contains("A12") && lines[9].Contains("无显示"),"CSV rows");
        for(int row=1;row<=9;row++)Require(lines[row].Contains("LX-115-101"),"CSV scenario");
        StartExam();
        Require(exam.rows.Count==0 && area==0 && exam.set.mask!=0b100010101,"reset");
        Home(0);
        Require(exam==null,"practice restored");
        for(int idx=0;idx<9;idx++)
            Require(hall.evidence.IsFault(idx)==ConcoursePlan.Zones[idx/3].items[idx%3].flag,"practice devices");
        Debug.Log("ASSESSMENT_OK");
        yield return TestEvents();
        eventMode=2;
        Home(2);hall.crowd.Set(1);
        StartLesson();TickLesson(4.05f);EndLesson();
        Require(area==2 && !inStudio && hall.crowd.Density==1,"cancel lesson");
        foreach(float dt in new[]{1f/30,1f/60,.1f}){
            StartLesson();
            for(int n=0;n<100/dt && guiding;n++)TickLesson(dt);
            Require(!guiding && area==2 && hall.crowd.Density==1 && run.State==Phase.Ready,"lesson finish");
        }
        Application.logMessageReceived-=ExitFailedSmoke;
        Debug.Log("PATROL_SMOKE_OK");
        Application.Quit();
    }
    IEnumerator TestEvents(){
        int before=incidents.Read(out _).Count;
        hall.crowd.Set(2);
        for(int z=0;z<3;z++){
            Home(z);eventMode=z==1?1:2;
            Begin();
            var target=hall.sceneEvent;
            Require(target.Index==z && eventRow==null,"fresh deployment");
            scanning=false;
            for(int i=0;i<8;i++){scan.Sample(hall);CheckEvent(.1f);}
            Require(tracking==0 && eventRow==null,"scanner off");
            scanning=true;
            for(int i=0;i<36;i++){
                target.Tick(.1f);
                hall.crowd.Tick(.1f,hall.rover.body.position);
                scan.Sample(hall);CheckEvent(.1f);
                if(i==2)Require(eventRow==null,"no instant alert");
            }
            Require(eventRow!=null && eventRow.scene && thumbnail && eventRow.Submitted==(eventMode==2),"detected "+z);
            Require(eventRow.device==target.Target.label && eventRow.range>0 &&
                eventRow.targetX==target.Center.x && eventRow.targetZ==target.Center.y,"target metadata");
            yield return Capture("alert"+z);
            EventAction();
            Require(fileView==FileView.Detail && photo && photo.width==1280 && photo.height==720,"photo detail");
            File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,"event"+z+".png"),incidents.Image(incident));
            if(!incident.Submitted){
                CloseFiles();ListFiles();OpenFile(records.Find(x=>x.id==eventRow.id));
                SubmitPhoto();
            }
            Require(eventRow.Submitted && eventRow.receipt.Contains(target.Target.label),"event receipt");
            yield return Capture("evidence"+z);
            CloseFiles();
            for(int n=0;n<15;n++)CheckEvent(.1f);
            Require(incidents.Read(out _).Count==before+z+1 && run.Completed==0,"one per deployment");
            hall.TogglePilot();
            for(int n=0;n<2400 && hall.assisted;n++){
                hall.crowd.Tick(.025f,hall.rover.body.position);
                hall.Move(0,0,.025f);
            }
            Require(hall.Remaining<.32f,"pilot with event");
            Observe();TakePhoto();
            Require(!incident.scene && incident.device==Current.title,"device capture after event");
            CloseFiles();
        }
        Home(0);
        Require(!hall.sceneEvent.Active && eventRow==null,"event cleanup");
        Debug.Log("EVENT_REPORT_OK 3");
        // Exercise the actual LateUpdate scan clock while the assisted rover moves.
        eventMode=2;hall.crowd.Set(1);
        StartExamWith(new InspectionSet(0x115,0x101));
        for(int z=0;z<3;z++){
            Require(area==z && hall.sceneEvent.Index==z && eventRow==null,"transfer event");
            hall.TogglePilot();
            float limit=Time.realtimeSinceStartup+7;
            while(eventRow==null && Time.realtimeSinceStartup<limit){
                float dt=Mathf.Min(.1f,Time.deltaTime);
                hall.sceneEvent.Tick(dt);
                hall.rover.Scan(dt);
                hall.crowd.Tick(dt,hall.rover.body.position);
                hall.Move(0,0,dt);
                yield return null;
            }
            Require(eventRow!=null && eventRow.Submitted && eventRow.exercise.EndsWith("115-101"),"moving capture "+z);
            Require(exam.rows.Count==0 && exam.set.State(0)==2,"event preserves scoring");
            File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,"moving"+z+".png"),incidents.Image(eventRow));
            if(MoreZones)ContinueExam();
        }
        Require(incidents.Read(out _).Count==before+6,"one capture per exam zone");
        Home(0);
        Debug.Log("EVENT_DRIVE_OK 3");
    }
    void ExitFailedSmoke(string message,string trace,LogType type)
    {
        if(type==LogType.Exception || type==LogType.Error)Application.Quit(1);
    }
    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,name+".png"),tex.EncodeToPNG());
        Debug.Log("Capture "+Application.temporaryCachePath);
        Destroy(tex);
    }
}
