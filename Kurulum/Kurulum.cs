using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;

class Kurulum : Form {
 readonly string root;
 readonly string test;
 readonly Label title=new Label(),body=new Label(),location=new Label();
 readonly Button next=new Button(),cancel=new Button();
 readonly ProgressBar progress=new ProgressBar();
 bool busy,done;
 string app;
 [STAThread] static void Main(string[] args){
   if(args.Length==1 && args[0]=="--check"){
     try{ Gereksinimler(); Environment.ExitCode=0; }
     catch(Exception e){
       File.WriteAllText(Path.Combine(Environment.CurrentDirectory,"gereksinimler.txt"),e.Message);
       Environment.ExitCode=2;
     }
     return;
   }
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new Kurulum(args.Length==1 && args[0]=="--test" ? Path.Combine(Path.GetTempPath(),"HaliTest-"+Guid.NewGuid().ToString("N")) : null));
 }
 Kurulum(string testDir){
  test=testDir;
  root=test??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","HalisahaRezervasyon");
  Text="Halı Saha Rezervasyon Sistemi | Kurulum";
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  BackColor=Color.White;Font=new Font("Segoe UI",10); ClientSize=new Size(655,410);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  title.SetBounds(0,0,655,78);title.BackColor=Color.FromArgb(12,51,63);title.ForeColor=Color.White;title.Font=new Font("Segoe UI",16,FontStyle.Bold);title.TextAlign=ContentAlignment.MiddleLeft;title.Padding=new Padding(24,0,0,0);
  body.SetBounds(26,98,606,125);location.SetBounds(26,225,602,58);location.ForeColor=Color.Teal;
  progress.SetBounds(26,291,600,8);cancel.SetBounds(350,320,116,40);next.SetBounds(478,320,148,40);
  cancel.Text="Vazgeç";next.Text="Kur";next.BackColor=Color.Teal;next.ForeColor=Color.White;next.FlatStyle=FlatStyle.Flat;
  Controls.AddRange(new Control[]{title,body,location,progress,next,cancel});
  AutoScaleMode=AutoScaleMode.None;
  title.Text="Halı Saha Rezervasyon Sistemi";
  body.Text="Kurulum programı uygulamayı bu bilgisayarda kaynak koddan derler.\n\nGerekenler: 64 bit Windows, .NET SDK, .NET Framework 4.8 Developer Pack,\nDevExpress WinForms ve Office File API 26.1 ile NuGet paketlerine erişim.\nİlk derleme birkaç dakika sürebilir.";
  location.Text="Kurulum dizini\n%LOCALAPPDATA%\\Programs\\HalisahaRezervasyon";
  cancel.Click+=delegate{Close();};next.Click+=delegate{if(done){try{Process.Start(app);Close();}catch(Exception e){MessageBox.Show(e.Message);}}else Install();};
  FormClosing+=delegate(object s,FormClosingEventArgs e){e.Cancel=busy;};
  Shown+=delegate{if(test!=null){Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"son-test.txt"),root);SavePreview("kur1");Install();}};
 }
 void SavePreview(string name){
  if(test==null)return;
  Refresh();using(Bitmap b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save(Path.Combine(root,name+".png"),System.Drawing.Imaging.ImageFormat.Png);}
 }
 async void Install(){
  busy=true;next.Enabled=cancel.Enabled=false;
  progress.Style=ProgressBarStyle.Marquee;title.Text="Uygulama hazırlanıyor";
  body.Text="Kurulum programı gerekli bileşenleri kontrol eder, kaynak dosyalarını açar\nve Release sürümünü derler.\n\nBu işlem mevcut müşteri ve rezervasyon verilerini değiştirmez.";
  SavePreview("kur2");
  try{
    await Task.Run((Action)Build);
    done=true;title.Text="Kurulum tamamlandı";body.Text="Uygulamayı başlatmak için Aç düğmesine basın.\n\nİlk kullanımda yönetici parolanızı belirleyin. Daha önce hesap\noluşturduysanız kayıtlı parolanızla giriş yapın.";
    location.Text="Uygulama\n"+(test==null?app:"%LOCALAPPDATA%\\Programs\\HalisahaRezervasyon\\"+Path.GetFileName(Path.GetDirectoryName(app))+"\\HalisahaRezervasyon.exe");
    next.Enabled=cancel.Enabled=true;next.Text="Aç";cancel.Text="Kapat";progress.Style=ProgressBarStyle.Blocks;progress.Value=100;SavePreview("kur3");
  }catch(Exception e){
    title.Text="Kurulum tamamlanamadı";body.Text=e.Message.Length>180 ? "Ayrıntı penceresinde belirtilen bileşenleri kontrol edin." : e.Message;
    if(e.Message.Length>180 && test==null) MessageBox.Show(this,e.Message,"Kurulum",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    progress.Style=ProgressBarStyle.Blocks;next.Text="Tekrar dene";
    if(test!=null){File.WriteAllText(Path.Combine(root,"error.txt"),e.ToString());Environment.ExitCode=1;}
  }finally{busy=false;next.Enabled=cancel.Enabled=true;if(test!=null)Close();}
 }
 static string[] Bilesenler(){
   using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("dx.txt")))
     return reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 }
 static string Gereksinimler(){
   string pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
   string sdk=Path.Combine(pf,"dotnet","dotnet.exe");
   string dx=Path.Combine(pf,@"DevExpress 26.1\Components\Bin\Framework");
   string pack=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
       @"Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\mscorlib.dll");
   var eksik=new System.Collections.Generic.List<string>();
   if(!Environment.Is64BitOperatingSystem || !File.Exists(sdk)) eksik.Add("64 bit Windows ve x64 .NET SDK");
   else {
     var info=new ProcessStartInfo(sdk,"--list-sdks"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
     using(var p=Process.Start(info)){
       string surumler=p.StandardOutput.ReadToEnd();p.WaitForExit();
       if(p.ExitCode!=0 || String.IsNullOrWhiteSpace(surumler))eksik.Add("x64 .NET SDK");
     }
   }
   if(!File.Exists(pack))eksik.Add(".NET Framework 4.8 Developer Pack");
   var dll=new System.Collections.Generic.List<string>();
   foreach(string name in Bilesenler())if(!File.Exists(Path.Combine(dx,name)))dll.Add(name);
   if(dll.Count!=0)eksik.Add("DevExpress WinForms ve Office File API 26.1\n"+dx+"\n"+String.Join(", ",dll));
   if(eksik.Count!=0)throw new Exception("Eksik bileşenleri kurup tekrar deneyin.\n\n"+String.Join("\n\n",eksik));
   return sdk;
 }
 void Build(){
   string sdk=Gereksinimler();
   Directory.CreateDirectory(root);
   string stage=Path.Combine(root,"build-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
   string log=Path.Combine(root,"kurulum.log");
   try{
    using(Stream source=Assembly.GetExecutingAssembly().GetManifestResourceStream("app.zip"))
    using(ZipArchive zip=new ZipArchive(source,ZipArchiveMode.Read))zip.ExtractToDirectory(stage);
    var start=new ProcessStartInfo(sdk,@"build HalisahaRezervasyon\HalisahaRezervasyon.csproj -c Release -o output --nologo -v:q"){WorkingDirectory=stage,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
    using(var p=Process.Start(start)){
     var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();p.WaitForExit();
     File.WriteAllText(log,output.Result+Environment.NewLine+errors.Result);
     if(p.ExitCode!=0)throw new Exception("Derleme başarısız. .NET SDK, .NET Framework 4.8 Developer Pack ve NuGet bağlantısını kontrol edin.\n\nAyrıntılar: "+log);
    }
    string bin=Path.Combine(stage,"output");
    foreach(string name in Bilesenler())
     if(!File.Exists(Path.Combine(bin,name)))throw new Exception("Eksik derleme dosyası: "+name);
    foreach(string f in new[]{"HalisahaRezervasyon.exe","PdfSharp-gdi.dll","Microsoft.ML.Data.dll",@"x64\SQLite.Interop.dll"})
     if(!File.Exists(Path.Combine(bin,f)))throw new Exception("Eksik derleme dosyası: "+f);
    string target=Path.Combine(root,"Uygulama");
    for(int i=2;Directory.Exists(target);i++)target=Path.Combine(root,"Uygulama-"+i);
    Directory.Move(bin,target);app=Path.Combine(target,"HalisahaRezervasyon.exe");
    var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    string menu=test??Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    string link=Path.Combine(menu,"Halı Saha Rezervasyon ("+Path.GetFileName(target)+").lnk");
    if(File.Exists(link))link=Path.Combine(menu,"Halı Saha Rezervasyon "+DateTime.Now.ToString("yyyyMMddHHmmss")+".lnk");
    var shortcut=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{link});
    shortcut.GetType().InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcut,new object[]{app});
    shortcut.GetType().InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcut,new object[]{target});
    shortcut.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);
   }finally{try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}
