using UnityEngine;
using System;
using Phase=PatrolSession.Phase;
using static ConcoursePlan;

public partial class MetroDemo : MonoBehaviour
{
    PatrolSession run;
    Station hall;
    AudioSource speaker;
    AudioClip chime;
    Font font;
    bool library,chart,paused,testing,leaving;
    string search="",hint="";
    int view,area;
    float seconds;
    readonly string[] views={"跟随","车载","俯视"};
    Item Current => exam!=null?exam.set.At(area,Mathf.Min(run.Completed,run.Count-1)):hall.zone.items[Mathf.Min(run.Completed,run.Count-1)];


    void Start()
    {
        enabled=false;
        Application.targetFrameRate=60;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","DengXian","SimHei","Arial"},24);
        hall=new Station(transform,font);
        scan=new RangeScan(hall);
        LoadVoice();
        speaker=gameObject.AddComponent<AudioSource>();
        var samples=new float[7200];
        for(int i=0;i<samples.Length;i++)samples[i]=.11f*(1-i/7200f)*Mathf.Sin(i*2*Mathf.PI*780/44100);
        chime=AudioClip.Create("Confirm",samples.Length,1,44100,false);
        chime.SetData(samples,0);
        Home(0);
        enabled=true;
        testing=Array.IndexOf(Environment.GetCommandLineArgs(),"-patrolSmoke")>=0;
        incidents=new IncidentLog(testing
            ?System.IO.Path.Combine(Application.temporaryCachePath,"Test-"+Guid.NewGuid().ToString("N"))
            :Application.persistentDataPath);
        if(testing)StartCoroutine(Smoke());
        else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-patrolLesson")>=0){
            testing=true;StartCoroutine(RecordLesson());
        }
        else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-patrolFilm")>=0){
            testing=touring=true;StartCoroutine(RecordPreview());
        }
    }
    void OnDestroy()
    {
        ResetEvent();FreePhoto();scan?.Dispose();
        if(hall!=null){hall.rig.Dispose();hall.kit.Release();}
        if(chime)Destroy(chime);
        if(font)Destroy(font);
    }
    void Home(int zone)
    {
        ResetEvent();nextScan=0;recap=-1;retryNote="";narrator.Stop();cue=-1;
        exam=null;hall.evidence.Show(InspectionSet.Practice);area=zone;view=0;seconds=0;hint="";
        library=chart=paused=leaving=false;
        hall.Place(area);
        hall.rover.body.rotation=Quaternion.Euler(0,hall.zone.yaw+144,0);
        run=hall.zone.Session();
    }
    void Begin(){Home(area);hall.Place(area);DeployEvent();run.Begin();Speak(0);}
    void Observe()
    {
        if(run.Observe(run.Completed,hall.Remaining)){
            hall.Stop();hint="";speaker.PlayOneShot(chime);Speak(1);
        }else hint="靠近目标至 1.5 m 以内再观察";
    }
    void Choose(bool flag)
    {
        var point=Current;
        if(run.Submit(flag,exam==null)){
            if(exam!=null){
                exam.rows.Add((point,flag,area,hall.crowd.Mode));
                if(run.State==Phase.Finished){
                    exam.metres+=hall.distanceTravelled;
                    exam.driveTime+=seconds;
                }
            }
            hint="";speaker.PlayOneShot(chime);
            narrator.Stop();
            if(run.State==Phase.Driving)hall.SetTarget(run.Completed);

        }else hint="再查看一次记录，检查信息是否完整、一致。";
    }
    void Update()
    {
        if(testing)return;
        float dt=Mathf.Min(Time.deltaTime,.1f);
        if(guiding){
            if(Input.GetKeyDown(KeyCode.Escape)){EndLesson();return;}
            if(Input.GetKeyDown(KeyCode.Space))hold=!hold;
            if(!hold)TickLesson(dt);
            return;
        }
        if(fileView!=FileView.Closed){FileInput();return;}
        if(comparison>=0){ComparisonInput();return;}
        if(recap>=0){RecapInput();return;}
        if(watch){WatchInput(dt);return;}
        if(inStudio){StudioInput();return;}
        if(touring){TourTick(dt);return;}
        bool esc=Input.GetKeyDown(KeyCode.Escape);
        if(library){
            if(esc || Input.GetKeyDown(KeyCode.Tab))library=false;
            return;
        }
        if(chart){
            if(esc || Input.GetKeyDown(KeyCode.M))chart=false;
            return;
        }
        if(esc){leaving=false;paused=!paused;if(paused)narrator.Pause();else narrator.UnPause();return;}
        if(paused)return;
        if(Input.GetKeyDown(KeyCode.U)){ListFiles();return;}
        if(Input.GetKeyDown(KeyCode.B)){OpenStudio();return;}
        if(Input.GetKeyDown(KeyCode.Tab)){library=true;return;}
        if(Input.GetKeyDown(KeyCode.M)){chart=true;return;}
        if(Input.GetKeyDown(KeyCode.P))hall.crowd.Set((hall.crowd.Density+1)%3);
        if(Input.GetKeyDown(KeyCode.H)){if(Unsaved)ConfirmLeave(false);else Home(area);return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.N)){eventMode=(eventMode+1)%3;return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.C)){StartWatch();return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.T)){StartTour();return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.Y)){StartLesson();return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.J)){CompareAt(area*3,2);return;}
        if(run.State==Phase.Ready && Input.GetKeyDown(KeyCode.F)){StartExam();return;}
        if(Input.GetKeyDown(KeyCode.R)){if(Unsaved)ConfirmLeave(true);else if(exam!=null)StartExam();else Begin();return;}
        if(exam!=null && run.State==Phase.Finished){
            if(Input.GetKeyDown(KeyCode.Return))ContinueExam();
            return;
        }
        hall.rover.Scan(dt);
        if(run.State!=Phase.Review)hall.crowd.Tick(dt,hall.rover.body.position);
        if(run.State==Phase.Ready || run.State==Phase.Finished){
            for(int j=0;j<Zones.Length;j++)if(Input.GetKeyDown(KeyCode.Alpha1+j)){Home(j);return;}
            if(Input.GetKeyDown(KeyCode.Return))Begin();
            return;
        }
        if(run.State==Phase.Review){
            if(Input.GetKeyDown(KeyCode.K)){TakePhoto();return;}
            if(Input.GetKeyDown(KeyCode.Alpha1))Choose(false);
            else if(Input.GetKeyDown(KeyCode.Alpha2))Choose(true);
            return;
        }
        if(Input.GetKeyDown(KeyCode.K) && (eventRow!=null || eventError)){EventAction();return;}
        if(hall.sceneEvent.Active)hall.sceneEvent.Tick(dt);
        seconds+=dt;
        if(Input.GetKeyDown(KeyCode.L)){scanning=!scanning;nextScan=0;}
        if(Input.GetKeyDown(KeyCode.V))view=(view+1)%3;
        if(Input.GetKeyDown(KeyCode.G))hall.TogglePilot();
        float steer=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float drive=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        hall.Move(drive,steer,dt);
        if(Mathf.Abs(hall.speed)>.01f)hint="";
        if(Input.GetKeyDown(KeyCode.E))Observe();
    }

    void LateUpdate()
    {
        UpdateScan();
        if(comparison>=0){ComparisonCamera();return;}
        if(recap>=0){RecapCamera();return;}
        if(watch){hall.rig.Showcase(cameras[focus],look[focus]);return;}
        if(step==LessonStep.Introduction)return;
        if(inStudio){if(!guiding)lab.Pose(hall.rig.cam,Time.deltaTime);return;}
        if(touring)return;
        hall.rig.Frame(hall.rover.body,hall.zone,Current,view,run.State==Phase.Ready,run.State==Phase.Review,run.State==Phase.Finished);
    }
}
