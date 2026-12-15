import assert from 'node:assert/strict'
import { chromium } from 'playwright-core'
import { existsSync } from 'node:fs'

const localBrowserLibs = '/tmp/examsphere-e2e-libs/root/usr/lib/x86_64-linux-gnu'
if (existsSync(localBrowserLibs)) process.env.LD_LIBRARY_PATH = [localBrowserLibs, process.env.LD_LIBRARY_PATH].filter(Boolean).join(':')

const base = process.env.E2E_BASE_URL || 'http://localhost:5173'
const api = process.env.E2E_API_URL || 'http://localhost:5080/api'
const password = process.env.E2E_PASSWORD || 'ExamSphere123!'
const login = await fetch(`${api}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email: 'student@examsphere.local', password }) }).then(r => r.json())
assert.ok(login.token, 'student demo account signs in')
const headers = { Authorization: `Bearer ${login.token}`, 'Content-Type': 'application/json' }
let assigned = await fetch(`${api}/student/exams`, { headers }).then(r => r.json())
let attempt = assigned.find(x => x.attempt && !x.attempt.submittedUtc)?.attempt
const browser = await chromium.launch({ headless: true })
try {
  const page = await browser.newPage()
  let interrupted = false
  await page.route('**/api/attempts/*/answers/*', route => {
    if (!interrupted) { interrupted = true; return route.fulfill({ status: 503, contentType: 'application/json', body: '{"error":"temporary interruption"}' }) }
    return route.continue()
  })
  await page.goto(base)
  await page.getByLabel('Email address').fill('student@examsphere.local')
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('button', { name: 'My exams' }).click()
  if (!attempt) {
    const exam = assigned.find(x => !x.attempt?.submittedUtc && Date.parse(x.startsUtc) <= Date.now() && Date.parse(x.endsUtc) > Date.now())
    assert.ok(exam, 'a currently scheduled assigned exam exists')
    const started = page.waitForResponse(r => r.url().includes(`/exams/${exam.id}/start`) && r.request().method() === 'POST')
    await page.locator('.exam-row').filter({ hasText: exam.title }).getByRole('button', { name: 'Start exam' }).click()
    const response = await started
    assert.equal(response.status(), 200)
    attempt = await response.json()
  }
  await page.getByText('LIVE ATTEMPT').waitFor()
  await page.locator('.option').first().click()
  await page.locator('.notice.warning').filter({ hasText: 'Connection issue' }).waitFor()
  const queued = await page.evaluate(id => JSON.parse(localStorage.getItem(`examsphere:pending-answers:${id}`) || '{}'), attempt.id)
  assert.equal(Object.keys(queued).length, 1, 'failed answer is stored under the attempt id')
  await page.unroute('**/api/attempts/*/answers/*')
  await page.waitForFunction(id => localStorage.getItem(`examsphere:pending-answers:${id}`) === null, attempt.id, { timeout: 20_000 })
  const saved = await fetch(`${api}/attempts/${attempt.id}`, { headers }).then(r => r.json())
  assert.ok(saved.answers.length > 0, 'automatic retry persisted the answer to PostgreSQL')
  const submitted = await fetch(`${api}/attempts/${attempt.id}/submit`, { method: 'POST', headers })
  assert.equal(submitted.status, 200, 'the verification attempt is finalized after the recovery check')
  console.log('PASS: interrupted answer was queued locally, retried automatically, and confirmed by the API')
} finally {
  await browser.close()
}
