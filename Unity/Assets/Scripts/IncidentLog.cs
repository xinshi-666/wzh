using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Application-local training records only. No transport, account, or system camera.
public sealed class IncidentLog
{
    [Serializable]
    public sealed class Record
    {
        public string id, captured, zone, device, exercise, crowd, category, notes;
        public float x,z,distance;
        public bool scene;
        public float targetX,targetZ;
        public string nearest;
        public float range;
        [NonSerialized] public string receipt;
        public bool Submitted=>!string.IsNullOrEmpty(receipt);
    }
    public readonly string folder;
    public IncidentLog(string root){folder=Path.Combine(root,"Incidents");}
    public static string NewId()=>DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
    string FolderOf(Record row){
        if(string.IsNullOrEmpty(row.id) || Path.GetFileName(row.id)!=row.id || row.id.Contains(".") || row.id.Contains(":"))
            throw new InvalidDataException("Invalid incident ID");
        return Path.Combine(folder,row.id);
    }
    static void WriteNew(string path,string text){
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
        using(var writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.Write(text);
    }
    public void Save(Record row,Texture2D image){
        Directory.CreateDirectory(folder);
        string dest=FolderOf(row);
        if(Directory.Exists(dest))throw new IOException("Duplicate record");
        string staging=Path.Combine(folder,"."+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        File.WriteAllBytes(Path.Combine(staging,"device.png"),image.EncodeToPNG());
        WriteNew(Path.Combine(staging,"record.json"),JsonUtility.ToJson(row,true));
        Directory.Move(staging,dest);
    }
    public string Submit(Record row){
        string dir=FolderOf(row);
        string slip=Path.Combine(dir,"receipt.txt");
        if(!File.Exists(Path.Combine(dir,"record.json")) || !File.Exists(Path.Combine(dir,"device.png")))
            throw new IOException("Missing incident evidence");
        if(!File.Exists(slip)){
            string when=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            WriteNew(temp,"模拟上报   /   SIM-"+row.id+"\r\n"+when+"\r\n"+row.zone+" · "+row.device+
                "\r\n"+row.category+"\r\n"+row.notes+"\r\n仅用于本机练习，未发送至运营单位。");
            File.Move(temp,slip);
        }
        row.receipt=File.ReadAllText(slip);
        return row.receipt;
    }
    public List<Record> Read(out int skipped){
        skipped=0;
        var list=new List<Record>();
        if(!Directory.Exists(folder))return list;
        foreach(string dir in Directory.GetDirectories(folder)){
            if(Path.GetFileName(dir).StartsWith("."))continue;
            try{
                var row=JsonUtility.FromJson<Record>(File.ReadAllText(Path.Combine(dir,"record.json")));
                if(row==null || row.id!=Path.GetFileName(dir) || !File.Exists(Path.Combine(dir,"device.png"))){
                    skipped++;continue;
                }
                string receipt=Path.Combine(dir,"receipt.txt");
                if(File.Exists(receipt))row.receipt=File.ReadAllText(receipt);
                list.Add(row);
            }catch(Exception){skipped++;}
        }
        list.Sort((a,b)=>string.CompareOrdinal(b.id,a.id));
        return list;
    }
    public byte[] Image(Record row)=>File.ReadAllBytes(Path.Combine(FolderOf(row),"device.png"));
}
