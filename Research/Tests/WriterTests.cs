using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using EscapeRoom.Research;

// Synthetic I/O fixtures only. No participant images, no experimental observations.
public static class WriterTests
{
    private static string root;
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static string Finish(ResearchWriterStats stats)=>JsonSerializer.Serialize(new {synthetic_test=true,state=stats.error.Length==0?"closed":"failed",events_written=stats.eventsWritten,frames_written=stats.framesWritten,frames_failed=stats.framesFailed,writes_rejected=stats.writesRejected,error=stats.error});
    private static ResearchSessionWriter New(string name,Func<byte[],byte[]> encode,int capacity=16)=>new ResearchSessionWriter(Path.Combine(root,name),capacity,"{\"synthetic_test\":true,\"state\":\"recording\"}",encode);
    private static JsonDocument Meta(string name)=>JsonDocument.Parse(File.ReadAllText(Path.Combine(root,name,"session_metadata.json")));
    public static int Main()
    {
        root=Path.Combine(Path.GetTempPath(),"somf-research-synthetic-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        try
        {
            RoundTrip();EncodingFailure();Overflow();EarlyIoFailure();NoOverwrite();InvalidFilename();
            Console.WriteLine("PASS 6 actual C# writer tests: FIFO/drain, encoding failure, bounded overflow, early I/O failure, no overwrite and path rejection.");
            Console.WriteLine("Synthetic temporary fixtures only; not Unity/headset validation or experimental results.");return 0;
        }
        finally{Directory.Delete(root,true);}
    }
    private static void RoundTrip()
    {
        var writer=New("roundtrip",bytes=>Encoding.UTF8.GetBytes("synthetic encoded payload"));
        Check(writer.TryEvent("{\"synthetic_test\":true,\"event\":\"start\"}"),"start rejected");
        Check(writer.TryFrame("frame_1.jpg","f1",.5,new byte[]{1,2,3},"{\"event\":\"frame_saved\"}","{\"event\":\"frame_failed\"}"),"frame rejected");
        Check(writer.TryEvent("{\"event\":\"end\"}"),"end rejected");Check(writer.Complete(Finish,3000),"drain timeout");
        string[] lines=File.ReadAllLines(Path.Combine(root,"roundtrip","events.jsonl"));Check(lines.Length==3 && lines[1].Contains("frame_saved"),"wrong FIFO journal");
        foreach(string line in lines)using(JsonDocument.Parse(line)){}
        Check(File.ReadAllText(Path.Combine(root,"roundtrip","frames","frame_1.jpg"))=="synthetic encoded payload","payload corrupted");
        Check(writer.TryResult(out ResearchFrameResult result) && result.frameId=="f1" && result.captureTime==.5,"missing synchronized result");
        using(var meta=Meta("roundtrip")){Check(meta.RootElement.GetProperty("frames_written").GetInt64()==1 && meta.RootElement.GetProperty("events_written").GetInt64()==3,"wrong finalized stats");}
        Check(writer.Complete(Finish,100),"idempotent completion failed");
    }
    private static void EncodingFailure()
    {
        var writer=New("encode_failure",bytes=>throw new FormatException("synthetic encoder failure"));
        writer.TryFrame("bad.jpg","bad",0,new byte[]{0},"{\"event\":\"frame_saved\"}","{\"event\":\"frame_failed\"}");
        writer.Complete(Finish,3000);Check(!File.Exists(Path.Combine(root,"encode_failure","frames","bad.jpg")),"failed frame published");
        Check(File.ReadAllText(Path.Combine(root,"encode_failure","events.jsonl")).Contains("frame_failed"),"failure hidden");
        using(var meta=Meta("encode_failure"))Check(meta.RootElement.GetProperty("frames_failed").GetInt64()==1,"failure count wrong");
    }
    private static void Overflow()
    {
        using(var entered=new ManualResetEventSlim())using(var release=new ManualResetEventSlim())
        {
            var writer=New("overflow",bytes=>{entered.Set();if(!release.Wait(3000))throw new Exception("test release timeout");return bytes;},2);
            writer.TryFrame("fixture.jpg","f",0,new byte[]{1},"{}","{}");Check(entered.Wait(3000),"worker did not start");
            Check(writer.TryEvent("{}") && writer.TryEvent("{}") && !writer.TryEvent("{}"),"queue is unbounded or blocks");
            release.Set();Check(writer.Complete(Finish,3000),"overflow drain timeout");
            using(var meta=Meta("overflow"))Check(meta.RootElement.GetProperty("writes_rejected").GetInt64()==1,"dropped write not exposed");
        }
    }
    private static void EarlyIoFailure()
    {
        string dir=Path.Combine(root,"io_failure");Directory.CreateDirectory(Path.Combine(dir,"events.jsonl"));
        var writer=New("io_failure",bytes=>bytes);Check(SpinWait.SpinUntil(()=>writer.Error.Length>0,3000),"I/O failure not surfaced");
        Check(writer.Complete(Finish,3000),"failed writer did not finish");
        using(var meta=Meta("io_failure"))Check(meta.RootElement.GetProperty("state").GetString()=="failed","early failure left provisional metadata");
    }
    private static void NoOverwrite()
    {
        var writer=New("collision",bytes=>bytes);writer.TryEvent("{\"first\":true}");writer.Complete(Finish,3000);
        bool refused=false;try{New("collision",bytes=>bytes);}catch(IOException){refused=true;}
        Check(refused && File.ReadAllText(Path.Combine(root,"collision","events.jsonl")).Contains("first"),"existing session overwritten");
    }
    private static void InvalidFilename()
    {
        var writer=New("path",bytes=>bytes);bool refused=false;
        try{writer.TryFrame("../escape.jpg","f",0,new byte[]{1},"{}","{}");}catch(ArgumentException){refused=true;}
        Check(refused,"frame escaped frames directory");writer.Complete(Finish,3000);
    }
}
