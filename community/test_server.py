import tempfile, os, server
from unittest import TestCase
check=TestCase()
with tempfile.TemporaryDirectory() as root:
    server.DB=os.path.join(root,"test.sqlite3")
    server.setup()
    admin=server.issue("a","host","admin")
    author=server.issue("a","player","member")
    guest=server.issue("a","guest","reader")
    outsider=server.issue("b","host","admin")
    def run(token,op="list",**kw):
        return server.action(token,dict(op=op,**kw))["posts"]
    row=run(author,"post",kind="theme",title="demo",body="test")[0]
    check.assertEqual(row["state"],"pending")
    check.assertFalse(run(guest))
    for key in [author,guest,outsider,""]:
        check.assertRaises(PermissionError,run,key,"approve",id=row["id"])
    run(admin,"approve",id=row["id"])
    check.assertEqual(len(run(guest)),1)
    check.assertFalse(run(outsider))
    check.assertRaises(PermissionError,run,guest,"post",kind="game",title="hi")
    check.assertRaises(ValueError,run,author,"post",kind="rating",title="hi",parent=row["id"],body="9")
    check.assertRaises(ValueError,run,outsider,"post",kind="rating",title="hi",parent=row["id"],body="4")
    run(author,"post",kind="report",title="hi",parent=row["id"],body="reason")
    check.assertEqual(len(run(guest)),1)
    server.action(author,dict(op="push",payload="test"))
    check.assertEqual(server.action(author,dict(op="pull"))["payload"],"test")
    for key in [guest,admin,outsider]:
        check.assertEqual(server.action(key,dict(op="pull"))["payload"],"")
    check.assertRaises(ValueError,server.action,author,dict(op="push",payload="a"*480001))
    server.action(author,dict(op="erase"))
    check.assertFalse(server.action(author,dict(op="pull"))["payload"])
    server.issue("a","player","member")
    check.assertRaises(PermissionError,run,author)
    run(admin,"remove",id=row["id"])
    check.assertFalse(run(guest))
    import gc
    gc.collect()
print("PASS Spaces room separation, moderation, revocation, reports and ratings")
