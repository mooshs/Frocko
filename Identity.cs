using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;

sealed class Identity : Form {
    readonly Timer timer=new Timer{Interval=400};
    readonly Label engineStatus=new Label(),appStatus=new Label();
    readonly Button check=new Button(),download=new Button();
    static readonly Color mint=Color.FromArgb(176,232,147);
    readonly Bitmap frog;
    void TextLine(Label label,string value,int x,int y,int width,int height,float size,bool bold,Color color){
        label.SetBounds(x,y,width,height);
        label.Text=value;
        label.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);
        label.ForeColor=color;
        Controls.Add(label);
    }
    void ActionButton(Button b,string value,int x,int width,EventHandler handler){
        b.SetBounds(x,403,width,40);
        b.FlatStyle=FlatStyle.Flat;
        b.FlatAppearance.BorderSize=0;
        b.BackColor=Color.FromArgb(50,61,72);
        b.Text=value;b.Click+=handler;
        Controls.Add(b);
    }
    void RefreshState(){
        engineStatus.Text=Updates.Engine;
        appStatus.Text=Updates.App;
        check.Enabled=!Updates.Busy;
        download.Enabled=!Updates.Busy && Updates.Available;
    }
    internal Identity(){
        Text="About Frocko";
        Font=new Font("Segoe UI",10);
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false;
        ClientSize=new Size(578,468);
        ForeColor=Color.WhiteSmoke;BackColor=Color.FromArgb(25,29,37);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using(var graphic=new Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"frog.ico"),64,64))
            frog=graphic.ToBitmap();
        Controls.Add(new PictureBox{Image=frog,Bounds=new Rectangle(26,22,74,74),SizeMode=PictureBoxSizeMode.Zoom});
        var muted=Color.FromArgb(197,207,219);
        TextLine(new Label(),"Frocko",112,17,420,46,26,true,ForeColor);
        TextLine(new Label(),"Based on Mozilla Firefox",115,63,430,26,11,true,mint);
        TextLine(new Label(),"Frocko "+Distribution.Version+"  ·  Windows x64",115,91,430,24,10,false,muted);
        TextLine(new Label(),"Mozilla and Firefox contributors built the browser and its Gecko engine.",28,129,530,36,10,false,muted);
        TextLine(new Label(),"Frocko updates",28,169,510,25,11,true,ForeColor);
        TextLine(appStatus,"",28,196,522,47,10,false,muted);
        TextLine(new Label(),Privacy.EngineName+" engine  ·  "+Privacy.Engine,28,245,522,26,11,true,ForeColor);
        TextLine(engineStatus,"",28,273,522,47,10,false,muted);
        TextLine(new Label(),"Check now contacts GitHub and Mozilla. Install verified Frocko updates manually. "+Privacy.EngineHelp,28,332,522,62,10,false,muted);
        ActionButton(check,"Check now",28,135,delegate{Updates.Check(true);RefreshState();});
        check.BackColor=mint;check.ForeColor=BackColor;
        ActionButton(download,"Download signed update",173,213,delegate{Updates.Download();RefreshState();});
        ActionButton(new Button(),"Verify installer…",396,154,delegate{
            try{Distribution.VerifyDialog();}
            catch(Exception e){MessageBox.Show(this,e.Message,"Verification failed",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        });
        RefreshState();timer.Tick+=delegate{RefreshState();};timer.Start();
    }
    protected override void Dispose(bool disposing){
        if(disposing){timer.Dispose();if(frog!=null)frog.Dispose();}
        base.Dispose(disposing);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape){Close();return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}
