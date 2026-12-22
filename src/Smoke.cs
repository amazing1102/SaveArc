#if SMOKE
using System.Text;
using System.Drawing.Imaging;
static class Smoke {
 public static void Run(){
    var root=Directory.CreateTempSubdirectory("SaveArc-Test-").FullName;
    var data=Path.Combine(root,"demo");
    var profile=Path.Combine(data,"saves","0000000000000000","00000000-0000-0000-0000-00007952987a");
    Directory.CreateDirectory(profile);
    var v=new Vault(data,Path.Combine(root,"archive"));
    string slot="SARC0015~0000000000000000";
    var names=new[]{"元交","姐妹出游","姐妹出游","摩西","摩西","摩西","稳操“邓”券"};
    Entry? last=null;
    for(int i=0;i<names.Length;i++){
        byte[] b=new byte[1024+i],h=new byte[296];
        void Write(byte[] part,int at,int val)=>BitConverter.GetBytes(val).CopyTo(part,at);
        "ASAV"u8.CopyTo(b);Write(b,4,2);Write(b,8,1);Write(b,12,3);Write(b,20,368);
        Write(b,360,b.Length);Write(h,0,6);Write(h,4,b.Length);
        Encoding.ASCII.GetBytes(slot[..8]).CopyTo(b,296);
        BitConverter.GetBytes(4.6f+i*4.2f).CopyTo(b,344);
        Encoding.Unicode.GetBytes(names[i]).CopyTo(b,40);Array.Copy(b,40,h,36,256);
        using var buf=new MemoryStream();using var w=new BinaryWriter(buf);
        foreach(var s in new[]{slot[..8],slot[..8],"Save Game Data","Save Game Header"}){w.Write(s.Length);w.Write(Encoding.ASCII.GetBytes(s));}
        var set=Vault.Decode(slot,"v"+(121+i),new DateTime(2026,8,15,13+i,17,30,DateTimeKind.Local).ToUniversalTime(),[b,h,[2,0,0,0],buf.ToArray()],"自动备份");
        var e=v.Keep(set);
        v.SetFlags(e,new(i==2,false,0));last=e;
        if(i==names.Length-1){
            var dir=Path.Combine(profile,slot,e.Version);Directory.CreateDirectory(dir);
            for(int j=0;j<4;j++){var file=Path.Combine(dir,Vault.Names[j]);File.WriteAllBytes(file,set.Parts[j]);File.SetLastWriteTimeUtc(file,e.Saved);}
        }
    }
    for(int i=0;i<4;i++){
        Language.Locale=i;Missions.Verify();
        if(i>=2 && T("暂无截图\n可从本机添加").Contains('图'))throw new InvalidDataException("Translation");
        if(v.Plan(v.Policy(),[last!.Id]).Count!=7)throw new InvalidDataException("Archive");
        using var ui=new MainWindow(v){StartPosition=FormStartPosition.Manual,Location=new Point(-5000,-5000),ShowInTaskbar=false};
        using var timer=new System.Windows.Forms.Timer{Interval=650};
        timer.Tick+=(_,_)=>{
           timer.Stop();
           var panel=(TableLayoutPanel)ui.Controls[0];
           var list=(DataGridView)panel.GetControlFromPosition(0,3)!;
           if(!list.Rows[0].Cells[1].Value!.ToString()!.Contains(Missions.Display(names[^1]))||list.Rows.Count!=4||!list.Rows[0].Cells[0].Value!.ToString()!.Contains('●'))throw new Exception("render");
           void Snap(Form f,string file){
             using var img=new Bitmap(f.Width,f.Height);f.DrawToBitmap(img,new Rectangle(0,0,f.Width,f.Height));img.Save(file,ImageFormat.Png);
           }
           Snap(ui,"ui"+i+".png");
           var row=(TableLayoutPanel)panel.GetControlFromPosition(0,1)!;
           var search=(TextBox)((TableLayoutPanel)row.GetControlFromPosition(0,0)!).GetControlFromPosition(1,0)!;
           foreach(var term in new[]{"姐妹出游","姊妹淘之旅","Girls’ Trip","Девчачьи дела"}){
               search.Text=term;if(list.Rows.Count!=2)throw new Exception("Search "+term);
           }
           search.Clear();
           var bar=(TableLayoutPanel)panel.GetControlFromPosition(0,2)!;
           using var end=new System.Windows.Forms.Timer{Interval=200};
           end.Tick+=(_,_)=>{end.Stop();var dialog=Application.OpenForms.Cast<Form>().Last();Snap(dialog,"space"+i+".png");dialog.Close();};end.Start();
           ((Button)bar.GetControlFromPosition(2,0)!).PerformClick();
           ui.ExitNow();
        };
        timer.Start();Application.Run(ui);
    }
    File.WriteAllText("result.txt","OK");
 }
}
#endif
