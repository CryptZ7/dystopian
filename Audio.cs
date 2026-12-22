using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

// Small software synthesizer. A dedicated thread feeds PCM to the Windows mixer.
sealed class Audio : IDisposable {
    const int Rate=44100, Samples=512;
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {
        public ushort Tag,Channels;
        public uint Hz,Bytes;
        public ushort Align,Bits,Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public IntPtr Data;
        public uint Length,Recorded;
        public IntPtr User;
        public uint Flags,Loops;
        public IntPtr Next,Reserved;
    }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr device,uint id,ref Format fmt,IntPtr callback,IntPtr user,uint flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr d,IntPtr h,int len);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr d,IntPtr h,int len);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr d,IntPtr h,int len);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr d);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr d);
    class Note {public int Age,End;public double Phase,Freq,Sweep,Level,Decay;public bool Hiss;}
    readonly List<Note> voices=new List<Note>();
    readonly Random rng=new Random();
    readonly double[] echo=new double[11907];
    readonly short[] buffer=new short[Samples];
    int head;
    Thread worker;
    volatile bool running;
    public volatile bool Muted;
    public void Start(){
        running=true;worker=new Thread(Mix);worker.IsBackground=true;worker.Start();
    }
    public void Tone(double hz,double end,double duration,double level,double delay=0){
        if(Muted||!running)return;
        var n=new Note{Age=-(int)(delay*Rate),End=(int)(duration*Rate),Freq=hz*(2*Math.PI/Rate),
            Hiss=hz==0,Level=level,Decay=Math.Exp(-7/(duration*Rate)),Sweep=hz==0?1:Math.Pow(end/hz,1/(duration*Rate))};
        lock(voices){if(voices.Count<80)voices.Add(n);}
    }
    public void Noise(double duration,double level){Tone(0,0,duration,level);}
    public void Bell(double hz){
        int i=0;
        foreach(double k in new[]{1,2.01,2.98,4.16,5.4}){
            Tone(hz*k,hz*k*.997,2.6/(1+i*.7),.27/(1+i));i++;
        }
    }
    static readonly double[] Notes={1,2,1.5,3,2,1.5,3,4,1.5,3,2,1.5,2,3,1.5,2};
    static readonly double[] Bass={146.83,116.54,130.81,110};
    public void Beat(int beat,int phase){
        int i=beat%16;double f=Bass[beat/16%4];
        if(i%4==0){Tone(f*.5,f*.501,1.36,.12);Tone(97,37,.34,.18);}
        if(i%2==0||phase>1)Tone(f*Notes[i],f*Notes[i],.42,i%2==0?.045:.024);
        if(i==0)Tone(f*3,f*3,3,.055);
    }
    void Fill(){
        lock(voices){
            for(int i=0;i<Samples;i++){
                double value=0;
                for(int v=voices.Count-1;v>=0;v--){
                    var n=voices[v];
                    if(++n.Age<0)continue;
                    if(n.Age>=n.End){voices.RemoveAt(v);continue;}
                    n.Phase+=n.Freq;n.Freq*=n.Sweep;n.Level*=n.Decay;
                    value+=n.Level*Math.Min(1,n.Age/180.0)*(n.Hiss?rng.NextDouble()*2-1:Math.Sin(n.Phase));
                }
                value+=echo[head];echo[head]=value*.22;head=(head+1)%echo.Length;
                buffer[i]=Muted?(short)0:(short)(Math.Tanh(value*.68)*31000);
            }
        }
    }
    void Mix(){
        var fmt=new Format{Tag=1,Channels=1,Hz=Rate,Bytes=Rate*2,Align=2,Bits=16};
        IntPtr dev;
        if(waveOutOpen(out dev,0xffffffff,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0){running=false;return;}
        int len=Marshal.SizeOf(typeof(Header)),off=(int)Marshal.OffsetOf(typeof(Header),"Flags");
        IntPtr[] slots=new IntPtr[4];
        try{
            for(int i=0;i<slots.Length;i++){
                slots[i]=Marshal.AllocHGlobal(len+Samples*2);
                Marshal.StructureToPtr(new Header{Data=slots[i]+len,Length=Samples*2},slots[i],false);
                if(waveOutPrepareHeader(dev,slots[i],len)!=0)return;
            }
            int slot=0;
            while(running){
                IntPtr h=slots[slot];
                if((Marshal.ReadInt32(h,off)&16)!=0){Thread.Sleep(2);continue;}
                Fill();Marshal.Copy(buffer,0,h+len,Samples);
                if(waveOutWrite(dev,h,len)!=0)break;
                slot=(slot+1)%slots.Length;
            }
        }finally{
            running=false;waveOutReset(dev);
            foreach(var h in slots)if(h!=IntPtr.Zero){waveOutUnprepareHeader(dev,h,len);Marshal.FreeHGlobal(h);}
            waveOutClose(dev);
        }
    }
    public void Dispose(){running=false;if(worker!=null)worker.Join(500);}
}
