"""Exercise the actual gateway over loopback on a disposable runner."""
import gc
import json
import os
import tempfile
import threading
import unittest
from http.client import HTTPConnection
from pathlib import Path
import server


class HTTPTests(unittest.TestCase):
    def setUp(self):
        base = tempfile.TemporaryDirectory()
        self.addCleanup(base.cleanup)
        self.addCleanup(gc.collect)
        server.DB = os.path.join(base.name, "test.sqlite3")
        server.setup()
        self.http = server.ThreadingHTTPServer(("127.0.0.1", 0), server.Gateway)
        self.thread = threading.Thread(target=self.http.serve_forever)
        self.thread.start()
        self.addCleanup(self.http.server_close)
        self.addCleanup(self.http.shutdown)
        self.owner = server.issue("a", "pilot", "member")
        self.mod = server.issue("a", "admin", "admin")
        self.guest = server.issue("a", "visitor", "reader")

    def send(self, key, op, expected=200, **kw):
        conn = HTTPConnection("127.0.0.1", self.http.server_port, timeout=5)
        try:
            raw = json.dumps(dict(op=op, **kw), ensure_ascii=False).encode()
            conn.request("POST", "/v1/space", raw, {"Authorization":"Bearer " + key, "Content-Type":"application/json"})
            response = conn.getresponse()
            self.assertEqual(response.status, expected)
            self.assertEqual(response.getheader("Cache-Control"), "no-store")
            return json.loads(response.read())
        finally:
            conn.close()

    def test_snapshot(self):
        self.send("", "list", 403)
        snapshot = json.dumps({"version":1,"game":"123","objective":"étoile","frame":"0"*365000})
        self.send(self.owner, "push", payload=snapshot)
        self.assertEqual(self.send(self.owner, "pull")["payload"], snapshot)
        self.assertEqual(self.send(self.mod, "pull")["payload"], "")
        self.send(self.guest, "erase")
        self.assertEqual(self.send(self.owner, "pull")["payload"], snapshot)
        self.send(self.owner, "push", 400, payload="a"*481000)
        self.send(self.owner, "push", 400, payload="a"*601000)
        self.assertEqual(self.send(self.owner, "pull")["payload"], snapshot)
        new_key = server.issue("a", "pilot", "member")
        self.send(self.owner, "pull", 403)
        self.assertEqual(self.send(new_key, "pull")["payload"], "")
        with server.db() as c:
            self.assertEqual(c.execute("select count(*) from vault").fetchone()[0],0)
        c.close()

    def test_moderation(self):
        for kind in ("collection","benchmark","night","room","availability","presence"):
            row = self.send(self.owner,"post",kind=kind,title="123",body="Défi")[ "posts" ][0]
            self.assertEqual(row["state"],"pending")
            prior = self.send(self.guest,"list")["posts"]
            self.assertFalse(any(x["id"]==row["id"] for x in prior))
            self.send(self.mod,"approve",id=row["id"])
            self.assertEqual(self.send(self.guest,"list")["posts"][0]["body"],"Défi")

    def test_consent(self):
        a,b,d=[server.issue("a",x,"adult") for x in ("A","B","D")]
        def publish(expected):
            return self.send(a,"post",expected,kind="message",title="B",body="hello")
        publish(403)
        self.send(a,"privacy",flags=["messages"])
        publish(403)
        self.send(b,"privacy",flags=["messages"])
        row=publish(200)["posts"][0]
        self.assertFalse(self.send(b,"list")["posts"])
        self.send(self.mod,"approve",id=row["id"])
        self.assertEqual(self.send(b,"list")["posts"][0]["body"],"hello")
        self.assertFalse(self.send(d,"list")["posts"])
        self.send(b,"privacy",flags=[])
        self.assertFalse(self.send(b,"list")["posts"])
        publish(403)
        self.send(self.owner,"post",403,kind="rank",title="A",body="Admin")
        self.send(a,"privacy",flags=["content"])
        self.send(a,"post",kind="commend",title="B",body="Helpful")
        self.send(a,"post",400,kind="commend",title="B",body="Reliable")
        self.send(a,"post",400,kind="commend",title="A",body="Reliable")
        self.send(a,"aggregate",403)
        self.assertFalse(self.send(self.mod,"aggregate")["counts"])
    def test_counts_require_distinct_members(self):
        members=[server.issue("a","Player"+str(i),"member") for i in range(5)]
        for idx,key in enumerate(members):
            self.send(key,"privacy",flags=["content"])
            row=self.send(key,"post",kind="stat",title="1234",body="search")["posts"][0]
            self.send(self.mod,"approve",id=row["id"])
            if idx<4:
                self.assertEqual(self.send(self.mod,"aggregate")["counts"],[])
        self.assertEqual(self.send(self.mod,"aggregate")["counts"],[dict(title="1234",body="search",players=5)])
        self.send(members[-1],"privacy",flags=[])
        self.assertEqual(self.send(self.mod,"aggregate")["counts"],[])

    def test_examples(self):
        root=Path(__file__).resolve().parents[1] / "sdk"
        for name in ("123.json","expedition.json"):
            data=json.loads((root/name).read_text(encoding="utf-8"))
            self.assertEqual(data["version"],1)
            if name=="123.json":
                self.assertEqual(data["place"],"123")
                self.assertNotIn("tools",data)


if __name__=="__main__":
    unittest.main(verbosity=2)
