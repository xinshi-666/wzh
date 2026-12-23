using UnityEngine;
using System.Collections.Generic;

// All dimensions are for the demonstration, in arbitrary scene units.
public sealed class Station
{
    readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
    readonly Transform root;
    public readonly Transform robot;
    public readonly Vector3[] points = {new Vector3(0,0,-4), Vector3.zero, new Vector3(0,0,4)};
    public readonly List<Transform> wheels = new List<Transform>();
    readonly GameObject[] pads = new GameObject[3];
    readonly Transform scanner;
    const string Blue="133452", White="E8F1F4", Teal="04B7AC", Black="0B1929", Gold="FFBA42";

    Material Paint(string color)
    {
        if (palette.TryGetValue(color,out var mat)) return mat;
        ColorUtility.TryParseHtmlString("#"+color,out var c);
        mat = new Material(Resources.Load<Material>("StationSurface")) {color=c};
        mat.SetFloat("_Glossiness",.25f);
        if(color==Teal || color==Gold || color=="FFFFFF") {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * .6f);
        }
        palette[color]=mat;
        return mat;
    }

    GameObject Part(Transform parent,string name,string color,float x,float y,float z,
        float width,float height,float depth,bool cylinder=false)
    {
        var obj=GameObject.CreatePrimitive(cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=new Vector3(x,y,z);
        obj.transform.localScale=new Vector3(width,cylinder ? height/2 : height,depth);
        obj.GetComponent<Renderer>().sharedMaterial=Paint(color);
        obj.GetComponent<Collider>().enabled=false;
        return obj;
    }

    void Sign(string label,float x,float y,float z,float size,float angle=0)
    {
        var o=new GameObject("Wayfinding");
        o.transform.SetParent(root);
        o.transform.position=new Vector3(x,y,z);
        o.transform.rotation=Quaternion.Euler(0,angle,0);
        var t=o.AddComponent<TextMesh>();
        t.text=label; t.fontSize=72; t.characterSize=size/7.2f;
        t.anchor=TextAnchor.MiddleCenter; t.alignment=TextAlignment.Center;
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        o.GetComponent<Renderer>().sharedMaterial=t.font.material;
    }

    public Station(Transform parent)
    {
        root=parent;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.77f,.81f,.86f);
        var light=new GameObject("Skylight").AddComponent<Light>();
        light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(48,-32,0);
        light.intensity=.86f;
        light.shadows=LightShadows.Soft;
        Part(root,"Grout",Blue,0,-.13f,0,20,.18f,24);
        for(int x=-5;x<5;x++) for(int z=-6;z<6;z++)
            Part(root,"Tile", x==-1 || x==0 ? "B5CBD3":"D7E2E5",x*2+1,-.06f,z*2+1,1.99f,.12f,1.99f);
        for(int side=-1; side<=1; side+=2) {
            Part(root,"Wall",White,side*10,2.4f,0,.2f,4.8f,24);
            Part(root,"Line",Teal,side*9.88f,1.8f,0,.05f,.3f,24);
            Part(root,"Wall",White,0,2.4f,side*12,20,4.8f,.2f);
            Part(root,"Stripe",Blue,0,1.7f,side*11.85f,20,.8f,.06f);
            Part(root,"Walkway","E3AA48",side*2.7f,.01f,0,.28f,.02f,24);
            Part(root,"Lane",Teal,side*1.18f,.01f,0,.05f,.02f,18);
            for(int z=-9;z<=9;z+=6) {
                Part(root,"Pillar",White,side*4,2.4f,z,.82f,4.8f,.82f);
                Part(root,"Base",Blue,side*4,.22f,z,.88f,.44f,.88f);
                Part(root,"Band",Teal,side*4,2.8f,z,.85f,.22f,.85f);
                Part(root,"Map",Blue,side*9.8f,1.9f,z,.14f,2.2f,3.8f);
                for(int k=0;k<4;k++) Part(root,"Route",k==1?Gold:Teal,side*9.69f,1.3f+k*.35f,z,.05f,.07f,2.7f);
                Part(root,"Bench",Blue,side*6.6f,.46f,z,1,.18f,3);
                foreach(int s in new[]{-1,1})Part(root,"Leg",Black,side*6.6f,.21f,z+s,.74f,.42f,.13f);
            }
        }
        for(int i=-5;i<=5;i++) {
            Part(root,"Gate",Blue,i*1.55f,.52f,9,.43f,1.04f,1.7f);
            Part(root,"Reader",Teal,i*1.55f,1.05f,8.56f,.34f,.08f,.36f);
        }
        Part(root,"Board",Black,0,3.16f,8,7,.94f,.13f);
        Sign("01    |    METRO     /     EXIT   A    >",0,3.16f,7.92f,.46f);
        for(int i=0;i<3;i++) {
            float z=points[i].z;
            pads[i]=Part(root,"Point "+i,Gold,0,.024f,z,2.3f,.04f,2.3f,true);
            Part(root,"Inset",Blue,0,.048f,z,2,.02f,2,true);
            Part(root,"Beacon",Blue,1.82f,.85f,z,.62f,1.7f,.32f);
            Part(root,"Signal",i==1?Gold:Teal,1.82f,1.58f,z-.17f,.55f,.13f,.06f);
            Sign("0"+(i+1),1.82f,1.18f,z-.18f,.36f);
        }
        robot=new GameObject("Training rover").transform;
        robot.SetParent(root);
        Part(robot,"Bumper",Black,0,.24f,0,.91f,.25f,1.12f);
        Part(robot,"Housing",White,0,.51f,0,.82f,.38f,1.02f);
        Part(robot,"Trim",Teal,0,.67f,0,.84f,.08f,1.05f);
        Part(robot,"Panel",Blue,0,.48f,-.52f,.64f,.21f,.04f);
        for(int i=0;i<4;i++) Part(robot,"LED",Teal,-.21f+i*.14f,.48f,-.55f,.08f,.065f,.03f);
        foreach(int x in new[]{-1,1}) foreach(int z in new[]{-1,1}){
            var tire=Part(robot,"Wheel",Black,x*.46f,.21f,z*.35f,.43f,.15f,.43f,true).transform;
            tire.localEulerAngles=new Vector3(0,0,90);
            wheels.Add(tire);
            Part(tire,"Hub",White,0,-x*.52f,0,.58f,.1f,.58f,true);
            Part(tire,"Spoke",Blue,0,-x*.6f,0,.1f,.1f,.51f);
        }
        Part(robot,"Mast",Blue,0,.9f,0,.17f,.45f,.17f,true);
        Part(robot,"Sensor",Black,0,1.14f,0,.54f,.23f,.32f);
        Part(robot,"Lens",Teal,0,1.13f,.17f,.29f,.09f,.03f);
        scanner=Part(robot,"Scanner",White,0,1.34f,0,.3f,.14f,.3f,true).transform;
        Part(scanner,"Scan light",Teal,0,0,.48f,.27f,.5f,.12f);
    }

    public void Animate(float distance,int current)
    {
        foreach(var wheel in wheels) wheel.Rotate(Vector3.right, distance/.215f*Mathf.Rad2Deg,Space.World);
        scanner.Rotate(0,120*Time.deltaTime,0);
        for(int i=0;i<3;i++) pads[i].GetComponent<Renderer>().sharedMaterial=Paint(i<current?Teal:i==current?Gold:"839BA8");
    }
}
