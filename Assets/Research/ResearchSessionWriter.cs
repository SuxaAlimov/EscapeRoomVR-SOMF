using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;

namespace EscapeRoom.Research
{
    // No scene, XR or Unity objects here. One bounded queue and a single background writer.
    public sealed class ResearchWriterStats
    {
        public long eventsWritten,framesWritten,framesFailed,writesRejected;
        public string error="";
    }
    public sealed class ResearchFrameResult
    {
        public string frameId;
        public double captureTime;
    }
    public sealed class ResearchSessionWriter
    {
        private sealed class Job
        {
            public string line,failureLine,file,frameId;
            public double captureTime;
            public byte[] pixels;
            public bool flush;
        }
        private readonly BlockingCollection<Job> jobs;
        private readonly Func<byte[],byte[]> encode;
        private readonly string directory,initialMetadata;
        private readonly Thread thread;
        private readonly ResearchWriterStats stats=new ResearchWriterStats();
        private readonly ConcurrentQueue<ResearchFrameResult> results=new ConcurrentQueue<ResearchFrameResult>();
        private Func<ResearchWriterStats,string> finishMetadata;
        private int accepting=1,completeCalled,pendingFrames,metadataFinalized;
        private volatile string error="";
        public string Error=>error;
        public int PendingFrames=>Volatile.Read(ref pendingFrames);
        public long Rejected=>Interlocked.Read(ref stats.writesRejected);
        public bool IsComplete=>!thread.IsAlive;
        public ResearchSessionWriter(string directory,int capacity,string metadata,Func<byte[],byte[]> encoder)
        {
            if(File.Exists(Path.Combine(directory,"events.jsonl")) || File.Exists(Path.Combine(directory,"session_metadata.json")))throw new IOException("Session directory already contains a recording");
            this.directory=directory;initialMetadata=metadata;encode=encoder;
            Directory.CreateDirectory(Path.Combine(directory,"frames"));
            jobs=new BlockingCollection<Job>(new ConcurrentQueue<Job>(),capacity);
            thread=new Thread(Run){IsBackground=true,Name="Research session writer"};thread.Start();
        }
        public bool TryEvent(string line)=>Enqueue(new Job{line=line});
        public bool TryFlush()=>Enqueue(new Job{flush=true});
        public bool TryFrame(string file,string id,double captureTime,byte[] pixels,string successLine,string failureLine)
        {
            if(string.IsNullOrEmpty(file) || Path.GetFileName(file)!=file)throw new ArgumentException("Frame filename must be a basename");
            Interlocked.Increment(ref pendingFrames);
            bool accepted=Enqueue(new Job{file=file,frameId=id,captureTime=captureTime,pixels=pixels,line=successLine,failureLine=failureLine});
            if(!accepted)Interlocked.Decrement(ref pendingFrames);return accepted;
        }
        public bool TryResult(out ResearchFrameResult result)=>results.TryDequeue(out result);
        private bool Enqueue(Job job)
        {
            if(Volatile.Read(ref accepting)==0){Interlocked.Increment(ref stats.writesRejected);return false;}
            try {if(jobs.TryAdd(job))return true;}catch(InvalidOperationException){}
            Interlocked.Increment(ref stats.writesRejected);return false;
        }
        public bool Complete(Func<ResearchWriterStats,string> finalMetadata,int waitMilliseconds)
        {
            if(Interlocked.Exchange(ref completeCalled,1)==0)
            {
                finishMetadata=finalMetadata;Volatile.Write(ref accepting,0);jobs.CompleteAdding();
            }
            bool joined=thread.Join(waitMilliseconds);if(joined)FinalizeMetadata();return joined;
        }
        private void Run()
        {
            try
            {
                WriteMetadata(initialMetadata);
                using(StreamWriter events=new StreamWriter(Path.Combine(directory,"events.jsonl"),false,new UTF8Encoding(false),8192))
                {
                    var flushClock=System.Diagnostics.Stopwatch.StartNew();
                    foreach(Job job in jobs.GetConsumingEnumerable())
                    {
                        if(job.flush){events.Flush();flushClock.Restart();continue;}
                        if(job.pixels!=null)
                        {
                            try
                            {
                                byte[] jpg=encode(job.pixels);
                                if(jpg==null || jpg.Length==0)throw new InvalidOperationException("Empty JPEG");
                                string path=Path.Combine(directory,"frames",job.file),temp=path+".tmp";
                                File.WriteAllBytes(temp,jpg);File.Move(temp,path);
                                stats.framesWritten++;
                            }
                            catch(Exception ex)
                            {
                                stats.framesFailed++;events.WriteLine(job.failureLine);stats.eventsWritten++;
                                // An encoding failure is visible in the journal; disk failures stop this session.
                                if(ex is IOException || ex is UnauthorizedAccessException)throw;
                                continue;
                            }
                            finally{Interlocked.Decrement(ref pendingFrames);}
                        }
                        events.WriteLine(job.line);stats.eventsWritten++;
                        if(job.pixels!=null)results.Enqueue(new ResearchFrameResult{frameId=job.frameId,captureTime=job.captureTime});
                        if(flushClock.ElapsedMilliseconds>=1000){events.Flush();flushClock.Restart();}
                    }
                    events.Flush();
                }
            }
            catch(Exception ex){error=ex.GetType().Name;stats.error=error;Volatile.Write(ref accepting,0);}
            finally
            {
                FinalizeMetadata();
            }
        }
        private void FinalizeMetadata()
        {
            if(finishMetadata==null || Interlocked.CompareExchange(ref metadataFinalized,1,0)!=0)return;
            try{WriteMetadata(finishMetadata(stats));}catch(Exception ex){error=ex.GetType().Name;}
        }
        private void WriteMetadata(string json)
        {
            string path=Path.Combine(directory,"session_metadata.json"),temp=path+".tmp";
            File.WriteAllText(temp,json,new UTF8Encoding(false));
            if(!File.Exists(path)){File.Move(temp,path);return;}
            try{File.Replace(temp,path,null);}
            catch(PlatformNotSupportedException){File.Copy(temp,path,true);File.Delete(temp);}
        }
    }
}
