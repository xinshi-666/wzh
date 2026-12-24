using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Static geometry is accumulated directly as instanced meshes at build-up time.
// Only the combined batches, the text and the moving parts have scene objects.
public sealed class HallKit
{
    public const int Floor=8, Overhead=9, Signs=10, Contacts=11;
    public const string Steel="AAB5BA", Edge="515F68", Charcoal="16212E", White="F6F7F5",
        Red="D5234D", Green="38F3A3", Yellow="FFDA4E", Black="0E1720", Ivory="EEEAE3";
    public const int Metal=1, Wall=2, Print=3, Glow=4, Roof=5, Stone=6;
    public readonly Font font;
    public readonly Transform root;
    readonly Shader shader,shadowShader;
    readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    readonly Dictionary<PrimitiveType,Mesh> primitives=new Dictionary<PrimitiveType,Mesh>();
    readonly Dictionary<(Material,int),List<CombineInstance>> batches=new Dictionary<(Material,int),List<CombineInstance>>();
    public readonly Material lake;
    readonly Material labels;
    public HallKit(Transform root,Font font)
    {
        this.root=root;this.font=font;
        shader=Resources.Load<Shader>("Concourse");
        shadowShader=Resources.Load<Shader>("SoftFootprint");
        if(!shader || !shadowShader)throw new System.Exception("Missing station shader");
        foreach(var type in new[]{PrimitiveType.Cube,PrimitiveType.Cylinder,PrimitiveType.Sphere,PrimitiveType.Quad,PrimitiveType.Capsule}){
            var p=GameObject.CreatePrimitive(type);
            primitives[type]=p.GetComponent<MeshFilter>().sharedMesh;
            p.SetActive(false); Object.Destroy(p);
        }
        lake=new Material(shader);
        lake.SetFloat("_Kind",Print);
        lake.mainTexture=WestLake.Paint();
        labels=new Material(Resources.Load<Shader>("Wayfinding"));
        SyncFont(font);
        Font.textureRebuilt+=SyncFont;
    }
    void SyncFont(Font f){if(f==font && labels)labels.mainTexture=font.material.mainTexture;}
    readonly List<Mesh> clothing=new List<Mesh>();
    Material fabric;
    public void Dress(Transform segment,Mesh mesh)
    {
        if(!fabric)fabric=new Material(Resources.Load<Shader>("Commuter"));
        clothing.Add(mesh);
        RenderMesh(segment,mesh,fabric,0);
    }
    public void Release()
    {
        foreach(var mesh in clothing)Object.Destroy(mesh);
        if(fabric)Object.Destroy(fabric);
        Font.textureRebuilt-=SyncFont;
        Object.Destroy(labels);Object.Destroy(lake.mainTexture);Object.Destroy(lake);
        foreach(var m in materials.Values)Object.Destroy(m);
    }
    public static Color RGB(string code)
    {
        if(!ColorUtility.TryParseHtmlString("#"+code,out var c))throw new System.Exception(code);
        return c;
    }
    public Material Paint(string code,int kind=0)
    {
        string key=code+":"+kind;
        if(materials.TryGetValue(key,out var m))return m;
        m=new Material(kind==-1?shadowShader:shader);
        m.name=key;
        m.color=RGB(code);
        if(kind!=-1)m.SetFloat("_Kind",kind);
        m.enableInstancing=true;
        materials[key]=m;
        return m;
    }

    public static Transform Node(Transform parent,string name,float x=0,float y=0,float z=0)
    {
        Transform t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        return t;
    }
    public static void RenderMesh(Transform t,Mesh mesh,Material material,int layer)
    {
        t.gameObject.layer=layer;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    public Transform Part(Transform parent,string name,string color,float x,float y,float z,
        float w,float h,float d,PrimitiveType type=PrimitiveType.Cube,int kind=0)
    {
        var t=Node(parent,name,x,y,z);
        t.localScale=new Vector3(w,type==PrimitiveType.Cylinder || type==PrimitiveType.Capsule ? h*.5f:h,d);
        RenderMesh(t,primitives[type],Paint(color,kind),kind==-1?Contacts:0);
        return t;
    }
    public void Shadow(Transform parent,float w,float d)
    {
        var t=Part(parent,"Contact","081423AA",0,.021f,0,w,d,1,PrimitiveType.Quad,-1);
        t.localRotation=Quaternion.Euler(90,0,0);
    }
    public void Stamp(PrimitiveType type,Material surface,Vector3 position,Vector3 size,Quaternion rotation,int layer=0)
    {
        if(type==PrimitiveType.Cylinder)size.y*=.5f;
        var key=(surface,layer);
        if(!batches.TryGetValue(key,out var batch)){
            batch=new List<CombineInstance>();batches[key]=batch;
        }
        batch.Add(new CombineInstance{mesh=primitives[type],transform=Matrix4x4.TRS(position,rotation,size)});
    }
    public void Box(string code,float x,float y,float z,float w,float h,float d,
        int kind=0,int layer=0,float angle=0,float pitch=0)
    {
        Stamp(PrimitiveType.Cube,Paint(code,kind),new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.Euler(pitch,angle,0),layer);
    }
    public void Rod(string code,float x,float y,float z,float diam,float h,int kind=Metal,int layer=0)
    {
        Stamp(PrimitiveType.Cylinder,Paint(code,kind),new Vector3(x,y,z),new Vector3(diam,h,diam),Quaternion.identity,layer);
    }
    public void Panel(Material m,float x,float y,float z,float width,float height,float yaw)
    {
        Stamp(PrimitiveType.Quad,m,new Vector3(x,y,z),new Vector3(width,height,1),Quaternion.Euler(0,yaw,0));
    }
    public void Contact(float x,float z,float w,float d)
    {
        Stamp(PrimitiveType.Quad,Paint("0A15236E",-1),new Vector3(x,.009f,z),new Vector3(w,d,1),Quaternion.Euler(90,0,0),Contacts);
    }
    public TextMesh Text(string value,float x,float y,float z,float height,float yaw=0,string color=White,int layer=Signs)
    {
        var obj=Node(root,"Sign · "+value,x,y,z);
        obj.gameObject.layer=layer;obj.rotation=Quaternion.Euler(0,yaw,0);
        var m=obj.gameObject.AddComponent<TextMesh>();
        m.anchor=TextAnchor.MiddleCenter;m.alignment=TextAlignment.Center;
        m.font=font;m.fontSize=72;m.characterSize=height/7.2f;
        m.color=RGB(color);m.text=value;
        obj.GetComponent<MeshRenderer>().sharedMaterial=labels;
        return m;
    }
    public void Bake()
    {
        foreach(var slot in batches){
            var mesh=new Mesh{name="Batch "+slot.Key.Item1.name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(slot.Value.ToArray());
            mesh.UploadMeshData(true);
            RenderMesh(Node(root,mesh.name),mesh,slot.Key.Item1,slot.Key.Item2);
        }
        batches.Clear();
    }
}
