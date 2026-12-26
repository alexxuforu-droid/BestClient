const path = require("node:path")
const { pathToFileURL } = require("node:url")
const assert = require("node:assert/strict")
if (process.env.RUNNER_ENVIRONMENT !== "github-hosted") throw Error("VM only")
const tmp = process.env.RUNNER_TEMP
const { chromium } = require(path.join(tmp,"node_modules/playwright-core"))
async function verify() {
  const browser = await chromium.launch({ channel: 'msedge', headless: true,
    args: ['--use-fake-device-for-media-stream','--use-fake-ui-for-media-stream','--autoplay-policy=no-user-gesture-required'] })
  try {
    const pages = await Promise.all([browser.newPage(),browser.newPage()])
    const [a,b] = pages
    for (const page of pages) {
      page.setDefaultTimeout(16000)
      page.on("pageerror", e=>console.error(e.message))
      await page.goto(pathToFileURL(path.join(tmp,'Voice95.html')).href)
      await page.click('#start')
      await page.waitForFunction(()=>document.querySelector('#statusline').textContent.includes('Ready'))
      assert.equal(await page.evaluate(()=>mic.getAudioTracks()[0].enabled),false)
    }
    await a.click('#offer')
    for (const [from,to,action] of [[a,b,'answer'],[b,a,'apply']]) {
      await from.waitForFunction(()=>document.querySelector('#localtext').value.length>0)
      await to.fill('#remote', await from.inputValue('#localtext'))
      await to.click('#'+action)
    }
    await a.waitForFunction(()=>document.querySelector('#peers span').textContent==='connected')
    await a.locator('#talk').hover()
    await a.mouse.down()
    assert.equal(await a.evaluate(()=>mic.getAudioTracks()[0].enabled),true)
    await b.waitForFunction(()=>document.querySelector('audio').currentTime>0.1)
    await a.mouse.up()
    assert.equal(await a.evaluate(()=>mic.getAudioTracks()[0].enabled),false)
    console.log("PASS direct peer audio, initially muted, push-to-talk and release")
  } finally { await browser.close() }
}
verify().catch(e=>{console.error(e.message);process.exitCode=1})
