"""BestClient private Spaces gateway. Bind only to loopback behind HTTPS."""
import argparse, hashlib, json, os, re, secrets, sqlite3, threading, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

DB = os.environ.get("BESTCLIENT_DB", "spaces.sqlite3")
KINDS = {"game","review","event","activity","challenge","guide","panel","theme",
         "party","bracket","result","goal","progress","rating","attendance","record","outfit","map","profile","release","report","benchmark","collection","availability","room","presence","night"}
EXT=set("message invite status match library badges guild application rank assignment attendance11 broadcast playtest entry commend reviewguide verified trade stat tv".split())
KINDS.update(EXT)
def db():
    conn = sqlite3.connect(DB, timeout=4)
    conn.row_factory = sqlite3.Row
    return conn

def setup():
    with db() as c:
        c.executescript("""
        CREATE TABLE IF NOT EXISTS member(hash TEXT PRIMARY KEY, room TEXT, name TEXT, role TEXT, UNIQUE(room,name));
        CREATE TABLE IF NOT EXISTS post(id INTEGER PRIMARY KEY, room TEXT, author TEXT, kind TEXT, title TEXT, body TEXT, parent INTEGER, state TEXT, stamp INTEGER);
        CREATE TABLE IF NOT EXISTS vault(owner TEXT PRIMARY KEY, payload TEXT);
        CREATE TABLE IF NOT EXISTS privacy(owner TEXT PRIMARY KEY, flags TEXT);
        CREATE INDEX IF NOT EXISTS timeline ON post(room,id);
        """)

def digest(s):
    return hashlib.sha256(s.encode()).hexdigest()

def issue(room, name, role):
    if not all(re.fullmatch(r"[a-zA-Z0-9 _-]{1,32}", s) for s in (room,name)):
        raise ValueError("Room and member names must be 1–32 plain characters")
    code = secrets.token_urlsafe(32)
    with db() as c:
        c.execute("DELETE FROM vault WHERE owner IN (SELECT hash FROM member WHERE room=? AND name=?)",(room,name))
        c.execute("UPDATE post SET state='removed' WHERE room=? AND kind IN ('message','invite') AND (author=? OR title=?)",(room,name,name))
        c.execute("INSERT OR REPLACE INTO member VALUES (?,?,?,?)",(digest(code),room,name,role))
    return code

def action(token, data):
    with db() as c:
        c.execute("BEGIN IMMEDIATE")
        user=c.execute("SELECT * FROM member WHERE hash=?",(digest(token),)).fetchone()
        if not user: raise PermissionError()
        room, name, role = user["room"],user["name"],user["role"]
        mod = role == "admin"
        op = data.get("op")
        flags=("messages","invites","presence","content")
        def prefs(who):
            row=c.execute("SELECT flags FROM privacy WHERE owner=?",(who,)).fetchone()
            return json.loads(row[0]) if row else []
        if op=="privacy":
            values=data.get("flags")
            if not isinstance(values,list) or len(values)>4 or any(v not in flags for v in values): raise ValueError()
            c.execute("INSERT OR REPLACE INTO privacy VALUES (?,?)",(user["hash"],json.dumps(values)))
            if "presence" not in values:
                c.execute("UPDATE post SET state='removed' WHERE room=? AND author=? AND kind in ('status','match','broadcast')",(room,name))
            if "content" not in values:
                c.execute("UPDATE post SET state='removed' WHERE room=? AND author=? AND kind in ('library','badges','commend','reviewguide','trade','guild','application','playtest','tv','entry','stat','rank','attendance11','assignment','verified')",(room,name))
            op="list"
        if op=="aggregate":
            if not mod: raise PermissionError()
            return {"counts":[dict(row) for row in c.execute("""SELECT title,body,count(distinct author) AS players FROM post
             WHERE room=? AND kind='stat' AND state='live' GROUP BY title,body HAVING count(distinct author)>=5""",(room,))]}
        def permit(kind,to):
            field="invites" if kind=="invite" else "messages"
            if role not in ("adult","admin") or field not in prefs(user["hash"]) or name==to: raise PermissionError()
            target=c.execute("SELECT * FROM member WHERE room=? AND name=?",(room,to)).fetchone()
            if not target or target["role"] not in ("adult","admin") or field not in prefs(target["hash"]): raise PermissionError()
        if op=="post":
            kind=data.get("kind")
            dest=data.get("title","")
            note=data.get("body","")
            if kind in ("message","invite"):
                permit(kind,dest)
                if not isinstance(note,str) or not 1<=len(note.strip())<=500: raise ValueError()
                if kind=="invite" and not re.fullmatch("[1-9][0-9]{0,17}",note): raise ValueError()
            if kind in ("status","match","broadcast") and "presence" not in prefs(user["hash"]): raise PermissionError()
            if kind in EXT and kind not in ("message","invite","status","match","broadcast") and "content" not in prefs(user["hash"]): raise PermissionError()
            if kind in ("assignment","rank","verified") and not mod: raise PermissionError()
            if kind=="stat" and (not re.fullmatch("[1-9][0-9]{0,17}",dest) or note not in ("search","friend","channel","event","early exit","completed","return")): raise ValueError()
            if kind=="commend":
                if name==dest or note not in ("Teamwork","Helpful","Reliable") or not c.execute("SELECT 1 FROM member WHERE name=? AND room=?",(dest,room)).fetchone(): raise ValueError()
                if c.execute("SELECT 1 FROM post WHERE room=? AND author=? AND title=? AND kind='commend' AND state!='removed'",(room,name,dest)).fetchone():raise ValueError()
            if kind in ("status","match","broadcast"):
                c.execute("UPDATE post SET state='removed' WHERE room=? AND author=? AND kind=?",(room,name,kind))
        if op in ("pull","push","erase"):
            owner=user["hash"]
            if op=="erase":
                c.execute("DELETE FROM vault WHERE owner=?",(owner,))
                return {}
            if op=="push":
                payload=data["payload"]
                if not isinstance(payload,str) or len(payload.encode())>480000: raise ValueError()
                c.execute("INSERT OR REPLACE INTO vault VALUES(?,?)",(owner,payload))
                return {}
            record=c.execute("SELECT payload FROM vault WHERE owner=?",(owner,)).fetchone()
            return {"payload":record[0] if record else ""}
        if op == "post":
            if role == "reader": raise PermissionError()
            kind, title, body = (data.get(k,"") for k in ("kind","title","body"))
            if not all(isinstance(s,str) for s in (kind,title,body)) or kind not in KINDS or not 1<=len(title.strip())<=90 or len(body)>6000:
                raise ValueError()
            now=int(time.time())
            if c.execute("SELECT count(*) FROM post WHERE room=? AND author=? AND stamp>?",(room,name,now-60)).fetchone()[0]>=20:
                raise ValueError()
            parent=int(data.get("parent",0))
            if parent and not c.execute("SELECT 1 FROM post WHERE room=? AND id=? AND state='live'",(room,parent)).fetchone():
                raise ValueError()
            if kind in ("rating","attendance"):
                if not parent or (kind=="rating" and body not in ("1","2","3","4","5")): raise ValueError()
                c.execute("UPDATE post SET state='removed' WHERE room=? AND author=? AND kind=? AND parent=?",(room,name,kind,parent))
            state="pending" if kind in ("report","message","invite") or not mod else "live"
            c.execute("INSERT INTO post(room,author,kind,title,body,parent,state,stamp) VALUES(?,?,?,?,?,?,?,?)",
                      (room,name,kind,title,body,parent,state,now))
        elif op in ("approve","remove"):
            post=c.execute("SELECT * FROM post WHERE id=? AND room=?",(int(data["id"]),room)).fetchone()
            if not post or not (mod or op=="remove" and post["author"]==name): raise PermissionError()
            if op=="approve" and (post["kind"]=="report" or post["state"]!="pending"): raise ValueError()
            c.execute("UPDATE post SET state=? WHERE id=?",("live" if op=="approve" else "removed",post["id"]))
        elif op != "list": raise ValueError()
        rows=c.execute("""SELECT id,author,kind,title,body,parent,state,stamp FROM post WHERE room=? AND
           (state='live' OR (state='pending' AND (author=? OR ?))) ORDER BY id DESC LIMIT 200""",(room,name,mod))
        visible=[]
        mine=prefs(user["hash"])
        for p in rows:
            if p["kind"] in ("message","invite") and not mod and p["author"]!=name:
                if p["title"]!=name or role!="adult" or ("messages" if p["kind"]=="message" else "invites") not in mine: continue
            if p["kind"]=="stat" and p["author"]!=name and not (mod and p["state"]=="pending"):continue
            visible.append(dict(p))
        return {"room":room,"user":name,"role":role,"flags":mine,"posts":visible,
                "members":[dict(m) for m in c.execute("SELECT name,role FROM member WHERE room=? LIMIT 100",(room,))]}

class Gateway(BaseHTTPRequestHandler):
    def log_message(self,*args): pass
    def do_GET(self):
        if self.path!="/mobile":
            self.send_error(404)
            return
        with open(os.path.join(os.path.dirname(__file__),"mobile.html"),"rb") as f:raw=f.read()
        self.send_response(200)
        self.send_header("Content-Type","text/html; charset=utf-8")
        self.send_header("Cache-Control","no-store")
        self.send_header("Content-Security-Policy","default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; media-src blob:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'")
        self.send_header("Content-Length",str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)
    def do_POST(self):
        try:
            self.connection.settimeout(8)
            n=int(self.headers.get("Content-Length",0))
            if not 0<n<=600000 or self.path!="/v1/space": raise ValueError()
            auth=self.headers.get("Authorization","")
            if not auth.startswith("Bearer "): raise PermissionError()
            payload=action(auth[7:],json.loads(self.rfile.read(n)))
            code=200
        except PermissionError: code,payload=403,{}
        except Exception: code,payload=400,{}
        raw=json.dumps(payload,ensure_ascii=False).encode()
        self.send_response(code)
        self.send_header("Content-Type","application/json")
        self.send_header("Cache-Control","no-store")
        self.send_header("Content-Length",str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("command",choices=["serve","issue","revoke"])
    parser.add_argument("--room",default="friends")
    parser.add_argument("--member")
    parser.add_argument("--role",choices=["admin","adult","member","reader"],default="member")
    parser.add_argument("--port",type=int,default=8790)
    args=parser.parse_args()
    setup()
    if args.command=="issue":
        if not args.member: parser.error("Provide --member")
        print(issue(args.room,args.member,args.role))
    elif args.command=="revoke":
        with db() as c:
            c.execute("DELETE FROM vault WHERE owner IN (SELECT hash FROM member WHERE room=? AND name=?)",(args.room,args.member))
            c.execute("DELETE FROM member WHERE room=? AND name=?",(args.room,args.member))
    else:
        ThreadingHTTPServer(("127.0.0.1",args.port),Gateway).serve_forever()
