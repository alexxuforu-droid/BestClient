using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Hopline {
public class Room {
    public Room(){playing=-1;maxPlayers=-1;}
    public string id {get;set;}
    public int playing {get;set;}
    public int maxPlayers {get;set;}
    public int? ping {get;set;}
    public double? fps {get;set;}
    public int Forecast=-1;
    public bool CapacityKnown {get{return maxPlayers>0&&playing>=0&&playing<=maxPlayers;}}
    public int Space {get{return CapacityKnown?maxPlayers-playing:0;}}
    // Provenance is local listing metadata, never a promise that Roblox reserved a seat.
    public DateTime ObservedUtc;
    public string ListingCursor;
    public int ListingDirection=-1;
    public string Short {get{return id.Substring(0,8).ToUpperInvariant();}}
}
public class Page { public List<Room> data {get;set;} public string nextPageCursor {get;set;} }
public class Universe {public long universeId {get;set;}}
public class Details {public string name {get;set;}}
public class Games {public List<Details> data {get;set;}}
public class Session {
    public string place,job;
    public bool active,accepted;
    public int serial,failures;
}
public class History {
    public readonly string folder;
    readonly string file;
    readonly Dictionary<Guid,int> ids=new Dictionary<Guid,int>();
    readonly Dictionary<string,int> counts=new Dictionary<string,int>();
    struct Entry {public long Place,When; public Guid Id;public byte Status;}
    static readonly string[] states={"From player log","Requested","Connected","Launch failed","Redirected","Unconfirmed","Join failed","Stopped"};
    readonly string stateFile;
    public string Status(string job){
        int pos;Guid id;
        return Guid.TryParse(job,out id)&&ids.TryGetValue(id,out pos)&&pos>=0?states[records[pos].Status]:states[0];
    }
    public bool Mark(string job,string state){
        int pos;Guid id;int code=Array.IndexOf(states,state);
        if(code<1||!Guid.TryParse(job,out id)||!ids.TryGetValue(id,out pos)||pos<0)return false;
        Entry row=records[pos];
        if(row.Status==code)return true;
        row.Status=(byte)code;records[pos]=row;
        try{
            File.AppendAllText(stateFile,id.ToString("N")+" "+code+"\r\n",Encoding.ASCII);
            return true;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    readonly List<Entry> records=new List<Entry>();
    public int Total {get{return records.Count;}}
    public int ExcludedCount {get{return ids.Count;}}
    public void ExportCsv(string path){
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var writer=new StreamWriter(stream,Encoding.UTF8)){
            writer.WriteLine("Place ID,Server ID,UTC,Status");
            foreach(var r in records){
                var stamp=r.When>0&&r.When<=DateTime.MaxValue.Ticks?new DateTime(r.When,DateTimeKind.Utc).ToString("o"):"";
                writer.WriteLine(r.Place+","+r.Id.ToString("D")+","+stamp+","+states[r.Status]);
            }
        }
    }
    public IEnumerable<string[]> Slice(string filter,int skip,int take){
        long placeFilter=filter==null?0:Int64.Parse(filter);
        for(int i=records.Count-1;i>=0 && take>0;i--){
            var item=records[i];
            if(placeFilter!=0&&item.Place!=placeFilter)continue;
            if(skip-->0)continue;
            yield return new[]{item.Place.ToString(),item.Id.ToString("D"),item.When.ToString()};
            take--;
        }
    }
    readonly string hidden;
    Entry[] undo;
    DateTime deadline;
    public void Expire(){if(DateTime.UtcNow>=deadline)undo=null;}
    public bool CanUndo{get{Expire();return undo!=null;}}
    public bool Undo(){
        if(!CanUndo)return false;
        var all=undo.Concat(records).ToArray();
        string tmp=file+".restore",outcomes=stateFile+".restore";
        File.WriteAllLines(tmp,all.Select(r=>r.Place+"\t"+r.Id.ToString("D")+"\t"+r.When),Encoding.ASCII);
        File.WriteAllLines(outcomes,all.Where(r=>r.Status>0).Select(r=>r.Id.ToString("N")+" "+r.Status),Encoding.ASCII);
        File.Replace(outcomes,stateFile,null);File.Replace(tmp,file,null);
        records.Clear();counts.Clear();
        foreach(var r in all){ids[r.Id]=records.Count;records.Add(r);string key=r.Place.ToString();counts[key]=Count(key)+1;}
        undo=null;return true;
    }
    public void ClearVisible(){
        if(records.Count==0)return;
        // Append only newly cleared IDs. The source log remains durable until the append is flushed.
        using(var stream=new FileStream(hidden,FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
            long start=stream.Length;
            if(start%16!=0)throw new IOException("Incomplete exclusion registry.");
            stream.Position=start;
            try{
                foreach(var entry in records){
                    var data=entry.Id.ToByteArray();stream.Write(data,0,16);
                }
                stream.Flush(true);
            }catch{stream.SetLength(start);throw;}
        }
        File.WriteAllText(file,"");File.WriteAllText(stateFile,"");
        foreach(var item in records)ids[item.Id]=-1;
        undo=records.ToArray();deadline=DateTime.UtcNow.AddMinutes(5);counts.Clear();records.Clear();
    }
    public History(string dir){
        folder=dir;Directory.CreateDirectory(dir);file=Path.Combine(dir,"excluded.tsv");
        hidden=Path.Combine(dir,"blocked.bin");
        if(File.Exists(hidden)){
            using(var rd=new BinaryReader(File.OpenRead(hidden))){
                if(rd.BaseStream.Length%16!=0)throw new IOException("Incomplete exclusion registry.");
                while(rd.BaseStream.Position<rd.BaseStream.Length)ids[new Guid(rd.ReadBytes(16))]=-1;
            }
        }
        if(File.Exists(file))foreach(string line in File.ReadLines(file)){
            string[] row=line.Split('\t');
            if(row.Length<2||!ValidJob(row[1])||Place(row[0])!=row[0]) throw new IOException("History is incomplete.");
            Remember(row);
        }
        stateFile=Path.Combine(dir,"outcomes.txt");
        if(File.Exists(stateFile))foreach(var line in File.ReadLines(stateFile)){
            int pos;Guid id;
            if(line.Length!=34||!Guid.TryParseExact(line.Substring(0,32),"N",out id)||!ids.TryGetValue(id,out pos)||pos<0)continue;
            int code=line[33]-'0';
            if(code<=0||code>=states.Length)continue;
            Entry row=records[pos];row.Status=(byte)code;records[pos]=row;
        }
    }
    void Remember(string[] row){
        var id=Guid.Parse(row[1]);long ticks=0;
        int existing;if(ids.TryGetValue(id,out existing)&&existing>=0)return;ids[id]=records.Count;
        if(row.Length>=3)Int64.TryParse(row[2],out ticks);
        counts[row[0]]=Count(row[0])+1;
        records.Add(new Entry{Place=Int64.Parse(row[0]),Id=id,When=ticks});
    }
    public int Count(string place){int n;return place!=null&&counts.TryGetValue(place,out n)?n:0;}
    internal bool Seen(Guid id){return ids.ContainsKey(id);}
    public bool Seen(string job){Guid g;return Guid.TryParseExact(job,"D",out g)&&ids.ContainsKey(g);}
    public void SeedDates(Dictionary<string,long> seen){
        foreach(var item in records){
            if(item.Status!=2||item.When<=0||item.When>DateTime.UtcNow.Ticks)continue;
            string key=item.Place.ToString();long old;if(!seen.TryGetValue(key,out old)||old<item.When)seen[key]=item.When;
        }
    }
    public string[] AllIds(){return ids.Keys.Select(g=>g.ToString("D")).ToArray();}
    public void MergeIds(IEnumerable<string> incoming){
        var add=incoming.Select(Guid.Parse).Distinct().Where(id=>id!=Guid.Empty&&!ids.ContainsKey(id)).ToList();
        if(add.Count==0)return;
        using(var stream=new FileStream(hidden,FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
            long start=stream.Length;if(start%16!=0)throw new IOException();stream.Position=start;
            try{foreach(var id in add){var data=id.ToByteArray();stream.Write(data,0,16);}stream.Flush(true);}
            catch{stream.SetLength(start);throw;}
        }
        foreach(var id in add)ids[id]=-1;
    }
    public bool Reserve(string place,string job){
        if(Seen(job))return false;
        if(!ValidJob(job)||String.IsNullOrEmpty(place)||Place(place)!=place)throw new ArgumentException();
        string[] row={place,job.ToLowerInvariant(),DateTime.UtcNow.Ticks.ToString()};
        byte[] record=Encoding.ASCII.GetBytes(String.Join("\t",row)+"\r\n");
        using(var s=new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.Read,4096,FileOptions.WriteThrough)){
            s.Write(record,0,record.Length);s.Flush(true);
        }
        Remember(row);return true;
    }
    public static bool ValidJob(string id){Guid g;return id!=null&&id.Length==36&&Guid.TryParseExact(id,"D",out g)&&g!=Guid.Empty;}
    public static string Place(string raw){
        string s=(raw??"").Trim();
        var m=Regex.Match(s,@"^(?:https?://)?(?:(?:www|web|m)\.)?roblox\.com/(?:[a-z]{2}(?:-[a-z]{2})?/)?games/(\d{1,19})(?:[/?#]|$)",RegexOptions.IgnoreCase);
        if(m.Success)s=m.Groups[1].Value;
        long id;
        return s.Length<=19&&long.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out id)&&id>0?id.ToString():null;
    }
}
public class PlayerLog {
    static readonly Regex unknownJoin=new Regex(@"\[(?:D?FLog)::(?:NetworkClient|Network|GameJoin|GameJoinUtil|UgcExperienceController)\]\s*(?:(?:join|game)[^\r\n]{0,80})?unknown status\b",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    static readonly Regex failure=new Regex(@"\b(?:failed to join (?:the )?game|gamejoinfailed|joingamefailed|join game failed|game join failed|failed to start game|join failed|server is full|game is full|failed to connect to (?:the )?(?:game )?server)\b",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    static readonly Regex join=new Regex(@"Joining game '([a-f0-9-]{36})' place (\d{1,19})\b",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    readonly Dictionary<string,long> positions=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
    readonly History history;
    readonly string directory;
    string newest;
    bool imported;
    DateTime activeStart=DateTime.MaxValue;
    // Keep an incomplete record for the next poll. Never read past the snapshot.
    readonly byte[] chunk=new byte[32768];
    IEnumerable<string> Lines(Stream input,long end){
        var line=new StringBuilder();
        while(input.Position<end){
            int n=input.Read(chunk,0,(int)Math.Min(end-input.Position,chunk.Length));
            if(n<=0)yield break;
            int first=0;
            for(int i=0;i<n;i++){
                if(chunk[i]!=10)continue;
                line.Append(Encoding.UTF8.GetString(chunk,first,i-first));
                yield return line.ToString();
                line.Clear();first=i+1;
            }
            if(first<n)line.Append(Encoding.UTF8.GetString(chunk,first,n-first));
        }
    }
    public string recentPlace;
    public readonly Session session=new Session();
    public PlayerLog(History h,string dir){history=h;directory=dir;}
    public void ReadFile(FileInfo file,bool live) {
        long offset;
        positions.TryGetValue(file.FullName,out offset);
        // Directory enumeration can keep returning an old length as long as
        // Roblox holds its writer open. Use the handle length even on an unchanged listing.
        long end;
        using(var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            end=stream.Length;
            if(end==offset)return;
            if(end<offset){
                offset=0;
                if(live&&newest==file.FullName){session.job=session.place=null;session.accepted=false;}
            }
            while(end>offset){
                stream.Position=end-1;
                if(stream.ReadByte()==10)break;
                end--;
            }
            stream.Position=offset;
            {
                foreach(string line in Lines(stream,end)){
                    if(line.IndexOf("HttpTrace",StringComparison.OrdinalIgnoreCase)>=0)continue;
                    if(line.IndexOf("Joining game '",StringComparison.OrdinalIgnoreCase)>=0){
                        var m=join.Match(line);
                        if(m.Success && History.ValidJob(m.Groups[1].Value)){
                            string id=m.Groups[1].Value.ToLowerInvariant(),p=History.Place(m.Groups[2].Value);
                            if(p==null)continue;
                            history.Reserve(p,id);recentPlace=p;
                            if(live){newest=file.FullName;session.job=id;session.place=p;session.accepted=false;session.serial++;}
                        }
                    }else if(live && newest==file.FullName && session.job!=null && line.IndexOf("Connection accepted",StringComparison.OrdinalIgnoreCase)>=0)
                        session.accepted=true;
                    else if(live && (newest==null||newest==file.FullName) &&
                        line.IndexOf("unknown status",StringComparison.OrdinalIgnoreCase)>=0 && unknownJoin.IsMatch(line)){
                        session.failures++;
                    }
                    else if(live && newest==file.FullName &&
                        (line.IndexOf("fail",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("full",StringComparison.OrdinalIgnoreCase)>=0) && failure.IsMatch(line)){
                        session.failures++;
                    }else if(live && newest==file.FullName && (line.IndexOf("Disconnect reason received",StringComparison.OrdinalIgnoreCase)>=0 ||
                                    line.IndexOf("(stage:Native)",StringComparison.OrdinalIgnoreCase)>=0 ||
                                    line.IndexOf("(stage:None)",StringComparison.OrdinalIgnoreCase)>=0))
                    {
                        if(!session.accepted&&session.job!=null)session.failures++;
                        session.accepted=false;
                    }
                }
            }
        }
        positions[file.FullName]=end;
    }
    public void Scan(){
        session.active=false;
        DateTime started=DateTime.MaxValue;
        foreach(var proc in Process.GetProcessesByName("RobloxPlayerBeta")){
            using(proc){
                try{if(proc.MainWindowHandle==IntPtr.Zero)continue;DateTime t=proc.StartTime.ToUniversalTime();session.active=true;if(t<started)started=t;}catch{}
            }
        }
        ScanFiles(started);
    }
    internal void ScanFiles(DateTime started){
        session.active=started!=DateTime.MaxValue;
        if(activeStart!=started||!Directory.Exists(directory)){
            session.place=session.job=null;session.accepted=false;newest=null;
            activeStart=started;positions.Clear();imported=false;
        }
        if(!Directory.Exists(directory))return;
        DateTime since=session.active?started.AddSeconds(-15):DateTime.MaxValue;
        var files=new DirectoryInfo(directory).GetFiles("*_Player_*.log")
            .Where(x=>x.Name.IndexOf("CrashHandler",StringComparison.OrdinalIgnoreCase)<0)
            .Where(x=>!imported||x.CreationTimeUtc>=since)
            .OrderBy(x=>x.CreationTimeUtc).ToArray();
        // Deep links spawn short-lived starters. Only a join event can take ownership
        // of a session. Keep following the older Player even after many launchers.
        foreach(var file in files){
            bool current=session.active&&file.CreationTimeUtc>=since;
            try{ReadFile(file,current);}catch(FileNotFoundException){continue;}
            if(!current)positions.Remove(file.FullName);
        }
        imported=true;
        if(positions.Count>files.Length+8){
            var keep=new HashSet<string>(files.Select(x=>x.FullName),StringComparer.OrdinalIgnoreCase);
            foreach(var k in positions.Keys.Where(k=>!keep.Contains(k)).ToArray())positions.Remove(k);
        }
    }
}
public static class Browser {
  public static bool FitsLobby(int players,int minimum,int maximum){
   return (minimum==0||players>=minimum)&&(maximum==0||players<=maximum);
  }

    static readonly HttpClient http=new HttpClient(new HttpClientHandler{UseCookies=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(9),MaxResponseContentBufferSize=3000000};
    static readonly Random rng=new Random();
    static DateTime backoff;
    public static int Wait {get{return Math.Max(0,(int)Math.Ceiling((backoff-DateTime.UtcNow).TotalSeconds));}}
    static async Task<T> Get<T>(string url,CancellationToken token,bool uncached=false){
        using(var request=new HttpRequestMessage(HttpMethod.Get,url)){
            if(uncached){request.Headers.CacheControl=new System.Net.Http.Headers.CacheControlHeaderValue{NoCache=true,NoStore=true};}
        using(var response=await http.SendAsync(request,token).ConfigureAwait(false)){
            if((int)response.StatusCode==429){
                backoff=DateTime.UtcNow.AddSeconds(response.Headers.RetryAfter!=null&&response.Headers.RetryAfter.Delta.HasValue?Math.Max(5,response.Headers.RetryAfter.Delta.Value.TotalSeconds):30);
                throw new InvalidOperationException("Roblox rate limit. Retry in "+Wait+" seconds.");
            }
            if(!response.IsSuccessStatusCode)throw new InvalidOperationException("Roblox returned "+(int)response.StatusCode+". Check the place ID and try again.");
            var text=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return new JavaScriptSerializer{MaxJsonLength=3000000}.Deserialize<T>(text);
        }}
    }
    public static async Task<string> Title(string p,CancellationToken token){
        var u=await Get<Universe>("https://apis.roblox.com/universes/v1/places/"+p+"/universe",token).ConfigureAwait(false);
        var g=await Get<Games>("https://games.roblox.com/v1/games?universeIds="+u.universeId,token).ConfigureAwait(false);
        return g.data.First().name;
    }
    static readonly Dictionary<string,Tuple<DateTime,Task<Page>>> pages=new Dictionary<string,Tuple<DateTime,Task<Page>>>();
    static string ServerUrl(string p,int strategy,string cursor){
        if(p==null||History.Place(p)!=p)throw new ArgumentException("Invalid place ID.");
        string url="https://games.roblox.com/v1/games/"+p+"/servers/Public?sortOrder="+(strategy==2?"Desc":"Asc")+"&excludeFullGames=true&limit=100";
        if(!String.IsNullOrEmpty(cursor))url+="&cursor="+Uri.EscapeDataString(cursor);
        return url;
    }
    static void Stamp(Page result,int direction,string cursor,DateTime started){
        if(result==null||result.data==null)return;
        foreach(Room r in result.data)if(r!=null){r.ObservedUtc=started;r.ListingCursor=cursor;r.ListingDirection=direction==2?2:0;}
    }
    static async Task<Page> GetPage(string url,int strategy,string cursor,CancellationToken token,bool fresh){
        var started=DateTime.UtcNow;
        var result=await Get<Page>(url,token,fresh).ConfigureAwait(false);
        Stamp(result,strategy,cursor,started);
        return result;
    }
    public static async Task<Page> Load(string p,int strategy,string cursor,CancellationToken token){
        if(Wait>0)throw new InvalidOperationException("Roblox rate limit. Retry in "+Wait+" seconds.");
        string url=ServerUrl(p,strategy,cursor);
        token.ThrowIfCancellationRequested();
        Tuple<DateTime,Task<Page>> item;
        lock(pages){
            if(!pages.TryGetValue(url,out item)||item.Item1<DateTime.UtcNow||item.Item2.IsFaulted||item.Item2.IsCanceled){
                if(pages.Count>=12)pages.Remove(pages.Keys.First());
                pages[url]=item=Tuple.Create(DateTime.UtcNow.AddSeconds(3),GetPage(url,strategy,cursor,CancellationToken.None,false));
            }
        }
        var result=await item.Item2.ConfigureAwait(false);token.ThrowIfCancellationRequested();return result;
    }
    public static Task<Page> LoadFresh(string p,int strategy,string cursor,CancellationToken token){
        if(Wait>0)throw new InvalidOperationException("Roblox rate limit. Retry in "+Wait+" seconds.");
        token.ThrowIfCancellationRequested();
        return GetPage(ServerUrl(p,strategy,cursor),strategy,cursor,token,true);
    }
    public const int FreshPageLimit=3;
    public const int FreshLimitSeconds=5;
    public const int FreshBudgetSeconds=8;
    public static bool Fresh(Room r,DateTime now){
        if(r==null||r.ObservedUtc==DateTime.MinValue)return false;
        var age=now-r.ObservedUtc;
        return age>=TimeSpan.Zero&&age<=TimeSpan.FromSeconds(FreshLimitSeconds);
    }
    public static bool HasCapacity(Room r,int seats,int travellers,bool cushion){
        if(r==null||!r.CapacityKnown||seats<1||travellers<1)return false;
        int need=Math.Max(seats,travellers);
        // Keep one spare seat for ordinary hops when the server can fit it.
        // Never relax the user's configured minimum or squad size.
        if(cushion&&r.maxPlayers>travellers)need=Math.Max(need,travellers+1);
        return r.Space>=need;
    }
    public static List<Room> DistinctListings(IEnumerable<Room> rows){
        var unique=new Dictionary<Guid,Room>();
        if(rows==null)return new List<Room>();
        foreach(var row in rows){
            Guid id;if(row==null||row.id==null||row.id.Length!=36||!Guid.TryParseExact(row.id,"D",out id)||id==Guid.Empty)continue;
            Room old;
            // Do not let a conflicting duplicate with more optimistic capacity hide
            // a full or malformed row. Prefer newer observations when known.
            if(!unique.TryGetValue(id,out old)||row.ObservedUtc>old.ObservedUtc||
               row.ObservedUtc==old.ObservedUtc&&(!row.CapacityKnown&&old.CapacityKnown||row.CapacityKnown==old.CapacityKnown&&row.Space<old.Space))
                unique[id]=row;
        }
        return unique.Values.ToList();
    }
    public sealed class FreshSelection {
        public Room Pick;
        public List<Room> Rows=new List<Room>();
        public string NextCursor;
        public DateTime ObservedUtc;
        public int Pages;
        public bool ExactRejected;
    }
    // Starts at the known candidate's listing page, then only walks a bounded
    // fresh public listing if needed. No one can atomically reserve a Roblox seat.
    public static async Task<FreshSelection> VerifyFresh(string game,int strategy,Room target,bool exact,int seats,int travellers,
       Func<IEnumerable<Room>,List<Room>> rank,Func<Room,bool> allowed,
       Func<string,int,string,CancellationToken,Task<Page>> load,CancellationToken token,
       Func<DateTime> utcNow=null,Func<int,CancellationToken,Task> wait=null){
        if(load==null||rank==null||allowed==null)throw new ArgumentNullException();
        utcNow=utcNow??(()=>DateTime.UtcNow);
        wait=wait??((ms,ct)=>Task.Delay(ms,ct));
        using(var budget=CancellationTokenSource.CreateLinkedTokenSource(token)){
        budget.CancelAfter(TimeSpan.FromSeconds(FreshBudgetSeconds));token=budget.Token;
        var result=new FreshSelection();
        if(exact&&(target==null||!History.ValidJob(target.id)))return result;
        string cursor=target!=null&&target.ListingDirection==(strategy==2?2:0)?target.ListingCursor:null;
        var visited=new HashSet<string>(StringComparer.Ordinal);
        for(int attempt=0;attempt<FreshPageLimit;attempt++){
            string key=cursor??"";
            if(!visited.Add(key))break;
            if(attempt>0)await wait(650,token);
            token.ThrowIfCancellationRequested();
            DateTime started=utcNow();
            Page page;
            try{page=await load(game,strategy,cursor,token);}
            catch(InvalidOperationException e){
                // Pagination cursors can expire; a fresh first page is the only
                // fallback. Do not retry rate-limited or unavailable requests.
                if(!String.IsNullOrEmpty(cursor)&&!visited.Contains("")&&e.Message.StartsWith("Roblox returned 400",StringComparison.Ordinal)){cursor=null;continue;}
                throw;
            }
            token.ThrowIfCancellationRequested();
            if(page==null||page.data==null)throw new InvalidOperationException("Roblox returned an unreadable server list.");
            result.Pages++;
            Stamp(page,strategy,cursor,started);
            var rows=DistinctListings(page.data);
            result.Rows=rows;result.NextCursor=page.nextPageCursor;result.ObservedUtc=started;
            // A slow/expired listing is not improved by relabelling it local-fresh.
            if(utcNow()-started>TimeSpan.FromSeconds(FreshLimitSeconds)||utcNow()<started)return result;
            if(exact){
                var match=rows.FirstOrDefault(x=>String.Equals(x.id,target.id,StringComparison.OrdinalIgnoreCase));
                if(match!=null){
                    result.ExactRejected=true;
                    if(Fresh(match,utcNow())&&HasCapacity(match,seats,travellers,false)&&allowed(match)&&rank(new[]{match}).Any(x=>String.Equals(x.id,match.id,StringComparison.OrdinalIgnoreCase))){
                        result.Pick=match;result.ExactRejected=false;
                    }
                    return result; // never silently send a different selected ID
                }
            }else{
                var usable=rows.Where(r=>Fresh(r,utcNow())&&HasCapacity(r,seats,travellers,true)&&allowed(r));
                result.Pick=rank(usable).FirstOrDefault();
                if(result.Pick!=null)return result;
            }
            if(!visited.Contains(""))cursor=null;
            else if(String.IsNullOrEmpty(page.nextPageCursor)||visited.Contains(page.nextPageCursor))break;
            else cursor=page.nextPageCursor;
        }
        return result;
        }
    }
    // Trade up to 60 ms of reported latency for a quieter lobby.
    static long BalancedCost(Room r){
        int ping=r.ping.GetValueOrDefault();
        return (ping>0?(long)ping:3000000000L)+Math.Min(60L,3L*r.playing);
    }
    static int CompareBalanced(Room a,Room b){
        int p=a.ping.GetValueOrDefault(),q=b.ping.GetValueOrDefault();
        int c=BalancedCost(a).CompareTo(BalancedCost(b));
        if(c==0)c=a.playing.CompareTo(b.playing);
        if(c==0)c=(p>0?p:Int32.MaxValue).CompareTo(q>0?q:Int32.MaxValue);
        if(c==0)c=(b.fps??0).CompareTo(a.fps??0);
        if(c==0)c=b.Space.CompareTo(a.Space);
        return c!=0?c:StringComparer.OrdinalIgnoreCase.Compare(a.id,b.id);
    }
    public static List<Room> Choose(IEnumerable<Room> rooms,History h,string current,int slots,int strategy){
        var source=DistinctListings(rooms);
        var candidates=new List<Room>(Math.Min(512,source.Count));
        foreach(var room in source){
            Guid id;
            if(!HasCapacity(room,slots,1,false)||!Guid.TryParseExact(room.id,"D",out id)||h.Seen(id)||
               String.Equals(room.id,current,StringComparison.OrdinalIgnoreCase))continue;
            candidates.Add(room);
        }
        if(strategy==0){candidates.Sort(CompareBalanced);return candidates;}
        Func<Room,int> ping=r=>r.ping.GetValueOrDefault()>0?r.ping.Value:int.MaxValue;
        if(strategy==1)return candidates.OrderBy(r=>r.playing).ThenBy(ping).ToList();
        if(strategy==2)return candidates.OrderByDescending(r=>r.playing).ThenBy(ping).ToList();
        return candidates.OrderBy(r=>rng.Next()).ToList();
    }
    public static string Link(string p,string job,bool web){
        if(String.IsNullOrEmpty(p)||History.Place(p)!=p||!History.ValidJob(job))throw new ArgumentException();
        return (web?"https://www.roblox.com/games/start?":"roblox://")+"placeId="+p+"&gameInstanceId="+job;
    }
}
}


