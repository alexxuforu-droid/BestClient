using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Hopline {
 // WASAPI. Application loopback has no system-wide fallback.
 [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 public interface IClient {
  [PreserveSig]int Initialize(int share,uint flags,long duration,long period,ref Wave format,IntPtr session);
  [PreserveSig]int GetBufferSize(out uint frames);
  [PreserveSig]int GetStreamLatency(out long time);
  [PreserveSig]int GetCurrentPadding(out uint frames);
  [PreserveSig]int IsFormatSupported(int share,IntPtr format,IntPtr closest);
  [PreserveSig]int GetMixFormat(out IntPtr format);
  [PreserveSig]int GetDevicePeriod(out long normal,out long min);
  [PreserveSig]int Start();
  [PreserveSig]int Stop();
  [PreserveSig]int Reset();
  [PreserveSig]int SetEventHandle(IntPtr e);
  [PreserveSig]int GetService(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 }
 [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IReader {
  [PreserveSig]int GetBuffer(out IntPtr p,out uint frames,out uint flags,out ulong position,out ulong clock);
  [PreserveSig]int ReleaseBuffer(uint frames);
  [PreserveSig]int GetNextPacketSize(out uint frames);
 }
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevices {
  [PreserveSig]int EnumAudioEndpoints(int flow,int state,out IntPtr collection);
  [PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice {
  [PreserveSig]int Activate(ref Guid iid,int cls,IntPtr opt,[MarshalAs(UnmanagedType.IUnknown)]out object client);
 }
 [ComImport,Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 public interface IOperation {
  [PreserveSig]int GetActivateResult(out int result,[MarshalAs(UnmanagedType.IUnknown)]out object client);
 }
 [ComVisible(true),Guid("41D949AB-9862-444A-80F6-C261334DA5EB"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 public interface IReady {
  [PreserveSig]int ActivateCompleted(IOperation op);
 }
 [StructLayout(LayoutKind.Sequential, Pack=2)]
 public struct Wave {
  public ushort format,channels;
  public int rate,bytes;
  public ushort align,bits,extra;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Blob { public long type;public int length;public IntPtr data; }
 [ComVisible(true),Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 public interface IAgileObject {}
 [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
 public sealed class Activation:IReady,IAgileObject {
  [DllImport("Mmdevapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
  static extern int ActivateAudioInterfaceAsync(string path,ref Guid iid,ref Blob variant,IReady handler,out IOperation op);
  readonly TaskCompletionSource<bool> ready=new TaskCompletionSource<bool>();
  IClient result;
  public int ActivateCompleted(IOperation op){
   try{
    int hr;object obj;
    Marshal.ThrowExceptionForHR(op.GetActivateResult(out hr,out obj));Marshal.ThrowExceptionForHR(hr);
    result=(IClient)obj;
    ready.TrySetResult(true);
   }catch(Exception e){ready.TrySetException(e);}
   return 0;
  }
  internal IClient ForPlayer(int pid,Func<bool> cancelled){
   if(pid<=0)throw new InvalidOperationException("No Player process.");
   Guid iid=typeof(IClient).GUID;
   var blob=new Blob{type=65,length=12,data=Marshal.AllocCoTaskMem(12)};
   IOperation op=null;
   try{
    // AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK, PID, INCLUDE_TARGET_PROCESS_TREE
    Marshal.Copy(new int[]{1,pid,0},0,blob.data,3);
    Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback",ref iid,ref blob,this,out op));
    for(int n=0;!ready.Task.Wait(50);n++){
     if(cancelled())throw new OperationCanceledException();
     if(n>=100)throw new TimeoutException();
    }
    return result;
   }finally{
    Marshal.FreeCoTaskMem(blob.data);if(op!=null)Marshal.ReleaseComObject(op);GC.KeepAlive(this);
   }
  }
 }
 internal sealed class AudioChannel:IDisposable {
  IClient client; IReader reader;
  readonly short[] data=new short[48000];
  int offset,count;
  bool running;
  static IClient DefaultMic(){
   var list=(IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   IDevice device=null;
   try{
    Marshal.ThrowExceptionForHR(list.GetDefaultAudioEndpoint(1,1,out device));
    Guid iid=typeof(IClient).GUID;object o;
    Marshal.ThrowExceptionForHR(device.Activate(ref iid,23,IntPtr.Zero,out o));
    return (IClient)o;
   }finally{if(device!=null)Marshal.ReleaseComObject(device);Marshal.ReleaseComObject(list);}
  }
  public void Open(bool mic,int pid,Func<bool> cancelled){
   if(cancelled())throw new OperationCanceledException();
   client=mic?DefaultMic():new Activation().ForPlayer(pid,cancelled);
   var fmt=new Wave{format=1,channels=2,rate=48000,bytes=192000,align=4,bits=16};
   // Shared PCM conversion. Only the virtual process device is initialized for loopback.
   Marshal.ThrowExceptionForHR(client.Initialize(0,mic?0x80000000u:0x80020000u,1000000,0,ref fmt,IntPtr.Zero));
   var id=typeof(IReader).GUID;object obj;
   Marshal.ThrowExceptionForHR(client.GetService(ref id,out obj));reader=(IReader)obj;
  }
  public void Begin(){Marshal.ThrowExceptionForHR(client.Start());running=true;}
  public void Read(short[] block){
   uint n;
   for(int i=0;i<64;i++){
    Marshal.ThrowExceptionForHR(reader.GetNextPacketSize(out n));if(n==0)break;
    uint flags;IntPtr p;ulong pos,qpc;
    int hr=reader.GetBuffer(out p,out n,out flags,out pos,out qpc);
    Marshal.ThrowExceptionForHR(hr);if(n==0)break;
    try{
     int len=checked((int)n*2);
     if(len>data.Length)throw new IOException("Unexpected audio packet size.");
     if(offset+count+len>data.Length){
      int drop=Math.Max(0,count+len-data.Length);offset+=drop;count-=drop;
      Array.Copy(data,offset, data,0,count);offset=0;
     }
     if((flags&2)!=0||p==IntPtr.Zero)Array.Clear(data,offset+count,len);
     else Marshal.Copy(p,data,offset+count,len);
     count+=len;
    }finally{Marshal.ThrowExceptionForHR(reader.ReleaseBuffer(n));}
   }
   // Bound latency after stalls. Maintain the video clock across periods of silence.
   if(count>block.Length*8){offset+=count-block.Length*3;count=block.Length*3;}
   int read=Math.Min(count,block.Length);Array.Copy(data,offset,block,0,read);
   offset+=read;count-=read;if(count==0)offset=0;
   if(read<block.Length)Array.Clear(block,read,block.Length-read);
  }
  public void Dispose(){
   if(running){running=false;try{client.Stop();}catch{}}
   if(reader!=null){Marshal.ReleaseComObject(reader);reader=null;}
   if(client!=null){Marshal.ReleaseComObject(client);client=null;}
  }
 }
}


