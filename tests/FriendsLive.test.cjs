// Exercise the actual WebView script with synthetic responses and no network.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(require('node:path').join(__dirname, '../src/FriendsLive.cs'),'utf8');
const expr = source.match(/const string ReadFriendsScript=@"([\s\S]*?)";/)[1];
async function run(origin, contacts, fail) {
  const calls = [], window = {};
  async function fetch(url, opts) {
    const host = new URL(url).hostname;
    calls.push(host);
    if (host === fail) return {ok:false};
    let json;
    if (url.endsWith('authenticated')) json = {id:123};
    else if (url.endsWith('friends')) json = {data:contacts};
    else {
      const ids = JSON.parse(opts.body).userIds;
      assert(ids.length <= 50);
      if (host === 'presence.roblox.com') json = {userPresences:ids.map(userId=>({userId,userPresenceType:2,placeId:333,lastLocation:'Game',isPrivateServer:userId===1}))};
      else json = {data:ids.map(id=>({id,displayName:'Person '+id}))};
    }
    return {ok:true, json:async()=>json};
  }
  const ok = vm.runInNewContext(expr,{window, location:{origin},fetch,AbortController,setTimeout:()=>0,clearTimeout(){}});
  await new Promise(resolve=>setImmediate(resolve));
  return {ok,calls,data:window.__KEY__};
}
(async()=>{
  const domain='https://www.roblox.com', contacts=Array.from({length:51},(_,i)=>({id:i+1}));
  const external=await run('https://example.org',contacts);
  assert(!external.ok && !external.calls.length);
  assert.equal((await run(domain,contacts,'users.roblox.com')).data,false);
  assert.equal((await run(domain,[])).data.length,0);
  const loaded=await run(domain,contacts);
  assert.equal(loaded.data.length,51);
  assert.equal(loaded.calls.filter(h=>h==='presence.roblox.com').length,2);
  assert.equal(loaded.data[0].isPrivateServer,true);
  assert.equal(loaded.data[50].name,'Person 51');
  assert.equal(loaded.data[50].gameId,null);
  const unknown=await run(domain,contacts,'presence.roblox.com');
  assert(unknown.data.every(p=>p.userPresenceType===-1));
  console.log('PASS origin restriction, signed out, empty list, pagination, missing job, private flag and missing presence');
})().catch(err=>{console.error(err);process.exitCode=1;});
