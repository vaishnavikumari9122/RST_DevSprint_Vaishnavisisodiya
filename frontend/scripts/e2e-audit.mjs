import assert from 'node:assert/strict'
import { existsSync } from 'node:fs'
import { chromium } from 'playwright-core'

const baseUrl = process.env.E2E_BASE_URL || 'http://localhost:5173'
const apiUrl = process.env.E2E_API_URL || 'http://localhost:5080/api'
const password = process.env.E2E_PASSWORD || 'ExamSphere123!'
const suffix = Date.now().toString(36)
const studentEmail = 'student@examsphere.local'
const examinerEmail = 'examiner@examsphere.local'
const failures = []
const pendingRequests = new Set()
const expectedNavigationAborts = new WeakSet()
let expected503ConsoleErrors = 0
let holdNextDialog = false

// The project workspace uses locally extracted browser libraries when the Linux account has no sudo access.
const localBrowserLibs = '/tmp/examsphere-e2e-libs/root/usr/lib/x86_64-linux-gnu'
if (existsSync(localBrowserLibs)) process.env.LD_LIBRARY_PATH = [localBrowserLibs, process.env.LD_LIBRARY_PATH].filter(Boolean).join(':')

const browser = await chromium.launch({ headless: true })
const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, timezoneId: 'Asia/Kolkata' })
const page = await context.newPage()
page.on('console', message => {
  if (message.type() !== 'error') return
  if (expected503ConsoleErrors > 0 && /503 \(Service Unavailable\)/.test(message.text())) expected503ConsoleErrors--
  else failures.push(`console: ${message.text()}`)
})
page.on('request', request => pendingRequests.add(request))
page.on('requestfinished', request => pendingRequests.delete(request))
page.on('requestfailed', request => {
  const expectedPageNavigation = request.failure()?.errorText === 'net::ERR_ABORTED' && expectedNavigationAborts.has(request)
  pendingRequests.delete(request)
  if (!expectedPageNavigation) failures.push(`request failed: ${request.method()} ${request.url()} ${request.failure()?.errorText}`)
})
page.on('dialog', dialog => { if (!holdNextDialog) void dialog.accept() })

async function login(email, secret) {
  // A full-page login navigation can cancel an outstanding API request from the previous role page.
  for (const request of pendingRequests) expectedNavigationAborts.add(request)
  await page.goto(baseUrl)
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('Password').fill(secret)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.locator('.side-email small').waitFor()
}

async function apiAs(token, path, method = 'GET', body) {
  const response = await fetch(`${apiUrl}${path}`, {
      method,
      headers: { Authorization: `Bearer ${token}`, ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  return { status: response.status, text: await response.text() }
}

async function localInput(minutesFromNow) {
  return page.evaluate(minutes => {
    const time = new Date(Date.now() + minutes * 60_000)
    const parts = new Intl.DateTimeFormat('en-CA', {
      timeZone: 'Asia/Kolkata', year: 'numeric', month: '2-digit', day: '2-digit',
      hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).formatToParts(time).reduce((out, part) => (out[part.type] = part.value, out), {})
    return `${parts.year}-${parts.month}-${parts.day}T${parts.hour}:${parts.minute}`
  }, minutesFromNow)
}

async function createExam(title, durationMinutes, studentId, examinerToken, examWindowMinutes = 30) {
  const [subjects, questions] = await Promise.all([
    apiAs(examinerToken, '/subjects'), apiAs(examinerToken, '/questions'),
  ])
  assert.equal(subjects.status, 200)
  assert.equal(questions.status, 200)
  const subject = JSON.parse(subjects.text)[0]
  const question = JSON.parse(questions.text).find(q => q.subjectId === subject.id)
  assert.ok(question, 'seeded subject has a question')
  await page.getByRole('button', { name: 'Exams' }).click()
  await page.getByText('Start (local)', { exact: true }).waitFor()
  await page.getByText('Fixed submission time (local)', { exact: true }).waitFor()
  await page.getByPlaceholder('Exam title').fill(title)
  await page.getByPlaceholder('Description').fill('Browser workflow verification')
  await page.locator('input[type="datetime-local"]').nth(0).fill(await localInput(-2))
  await page.locator('input[type="datetime-local"]').nth(1).fill(await localInput(examWindowMinutes))
  if (durationMinutes === null) await page.locator('input[type="number"]').nth(0).fill('')
  else await page.locator('input[type="number"]').nth(0).fill(String(durationMinutes))
  await page.locator('input[type="number"]').nth(1).fill('0')
  await page.locator('select[multiple]').nth(0).selectOption(String(question.id))
  await page.locator('select[multiple]').nth(1).selectOption(studentId)
  const createResponsePromise = page.waitForResponse(response => response.url().endsWith('/exams') && response.request().method() === 'POST')
  await page.getByRole('button', { name: 'Create examination' }).click()
  const createResponse = await createResponsePromise
  assert.equal(createResponse.status(), 200, 'exam form accepts valid configuration')
  if (durationMinutes === null) assert.equal(createResponse.request().postDataJSON().durationMinutes, null, 'blank duration is sent as null')
  await page.getByText('Examination created as a draft.').waitFor()
  const row = page.locator('.exam-row').filter({ hasText: title })
  await row.getByRole('button', { name: 'Publish', exact: true }).click()
  await row.getByText(/Published/).waitFor()
  return { question }
}

try {
  await login('admin@examsphere.local', password)
  await page.screenshot({ path: '../docs/screenshots/dashboard-admin.png', fullPage: true })

  await page.getByRole('button', { name: 'Users' }).click()
  const adminToken = await page.evaluate(() => localStorage.getItem('token'))
  const users = JSON.parse((await apiAs(adminToken, '/users')).text)
  const student = users.find(user => user.email === studentEmail)
  assert.ok(student, 'seeded student appears in administrator user list')
  const studentRow = page.locator('.tr').filter({ hasText: studentEmail })
  await studentRow.getByRole('button', { name: 'Edit' }).click()
  await page.getByRole('button', { name: 'Save changes' }).click()
  await page.getByText('User updated successfully.').waitFor()

  await page.getByRole('button', { name: 'Question bank' }).click()
  await page.getByRole('button', { name: 'Edit', exact: true }).first().click()
  await page.getByRole('button', { name: 'Save changes' }).click()
  await page.getByText('Question updated successfully.').waitFor()

  await page.getByRole('button', { name: 'Subjects' }).click()
  await page.getByRole('button', { name: 'Edit', exact: true }).first().click()
  await page.getByRole('button', { name: 'Save subject' }).click()
  await page.getByText('Subject updated.').waitFor()
  const adminOwnedTitle = `Admin Owned Exam ${suffix}`
  await createExam(adminOwnedTitle, 10, student.id, adminToken)
  const adminOwnedExam = JSON.parse((await apiAs(adminToken, '/exams')).text).find(exam => exam.title === adminOwnedTitle)
  assert.ok(adminOwnedExam, 'administrator-created examination exists')
  console.log('PASS: administrator login, account edit, and subject/question edit controls')

  const examinerResponse = await fetch(`${apiUrl}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email: examinerEmail, password }) })
  const examinerLogin = await examinerResponse.json()
  const examinerToken = examinerLogin.token
  assert.ok(examinerToken, 'examiner login succeeded')
  assert.deepEqual(examinerLogin.user.roles, ['Examiner'], 'demo account has the examiner role')
  await page.locator('.icon-btn').click()
  await login(examinerEmail, password)
  assert.equal(await page.locator('.side-email small').innerText(), 'Examiner', 'examiner identity is displayed in the app')
  const examinerNav = await page.locator('.nav-item').allTextContents()
  assert.equal(examinerNav.some(label => label.trim() === 'Users'), false, `examiner does not see administrator user controls (navigation: ${examinerNav.join(', ')})`)
  assert.equal((await apiAs(examinerToken, '/users')).status, 200, 'examiner may read student accounts only')
  assert.equal(JSON.parse((await apiAs(examinerToken, '/exams')).text).some(item => item.id === adminOwnedExam.id), false, 'examiner list is limited to exams they own')
  assert.equal((await apiAs(examinerToken, `/exams/${adminOwnedExam.id}/publish`, 'PUT', false)).status, 403, 'examiner cannot publish an administrator-owned exam')

  const normalTitle = `Browser Exam ${suffix}`
  const { question } = await createExam(normalTitle, 15, student.id, examinerToken)
  const noDurationTitle = `Browser Exam No Duration ${suffix}`
  await createExam(noDurationTitle, null, student.id, examinerToken)
  const exams = JSON.parse((await apiAs(examinerToken, '/exams')).text)
  const exam = exams.find(item => item.title === normalTitle)
  const noDurationExam = exams.find(item => item.title === noDurationTitle)
  assert.ok(exam?.isPublished, 'exam published by examiner')
  assert.ok(noDurationExam?.isPublished, 'exam with no per-attempt duration is published')
  const linkedQuestionEdit = await apiAs(examinerToken, `/questions/${question.id}`, 'PUT', {
    subjectId: question.subjectId, text: `${question.text} changed`, a: question.a, b: question.b,
    c: question.c, d: question.d, correct: question.correct, marks: question.marks, difficulty: question.difficulty,
  })
  assert.equal(linkedQuestionEdit.status, 409, 'editing a question already used by an exam cannot change its grading history')
  assert.equal((await apiAs(examinerToken, `/questions/${question.id}`, 'DELETE')).status, 409, 'deleting a question already used by an exam cannot cascade away exam content')
  const allUsers = await apiAs(examinerToken, '/users')
  assert.equal(JSON.parse(allUsers.text).some(user => user.email === 'admin@examsphere.local'), false, 'examiner user list is limited to students')
  await page.screenshot({ path: '../docs/screenshots/examiner-exams.png', fullPage: true })
  console.log('PASS: examiner role isolation and exam creation/assignment/publication')

  await page.evaluate(() => document.querySelector('.icon-btn')?.click())
  await login(studentEmail, password)
  assert.equal(await page.getByRole('button', { name: 'Users' }).count(), 0, 'student does not see management navigation')
  const studentToken = await page.evaluate(() => localStorage.getItem('token'))
  assert.equal((await apiAs(studentToken, '/users')).status, 403, 'student API access to management endpoints is denied')
  await page.getByRole('button', { name: 'My exams' }).click()
  const startResponsePromise = page.waitForResponse(response => response.url().includes(`/exams/${exam.id}/start`) && response.request().method() === 'POST')
  await page.locator('.exam-row').filter({ hasText: normalTitle }).getByRole('button', { name: 'Start exam' }).click()
  const startResponse = await startResponsePromise
  assert.equal(startResponse.status(), 200, 'assigned student can start published exam')
  const attempt = await startResponse.json()
  assert.ok(attempt.serverUtc, 'attempt start includes an authoritative server-time anchor')
  const expectedDeadline = Math.min(Date.parse(exam.endsUtc), Date.parse(attempt.serverUtc) + 15 * 60_000)
  assert.ok(Math.abs(Date.parse(attempt.deadlineUtc) - expectedDeadline) < 2000, 'late entry receives only the time remaining, capped by its individual duration')
  assert.equal(JSON.stringify(attempt).toLowerCase().includes('"correct"'), false, 'attempt payload does not expose correct-answer field')
  assert.equal((await apiAs(studentToken, `/attempts/${attempt.id}/activity`, 'POST', 'MadeUpEvent')).status, 400, 'the activity API accepts only the six supported monitoring event types')
  await page.getByText('LIVE ATTEMPT').waitFor()
  await page.getByText(/Fixed submission time \(your local time\):/).waitFor()
  await page.locator('.option').first().click()
  const activityResponsePromise = page.waitForResponse(response => response.url().includes(`/attempts/${attempt.id}/activity`) && response.request().method() === 'POST')
  await page.evaluate(() => document.dispatchEvent(new Event('copy', { bubbles: true })))
  assert.equal((await activityResponsePromise).status(), 200, 'browser event is recorded by the API')
  await page.getByText(/Copy event recorded for review/).waitFor()
  for (let i = 0; i < 2; i++) assert.equal((await apiAs(studentToken, `/attempts/${attempt.id}/activity`, 'POST', 'Copy')).status, 200)
  for (let i = 0; i < 2; i++) assert.equal((await apiAs(studentToken, `/attempts/${attempt.id}/activity`, 'POST', 'Paste')).status, 200)
  await page.reload()
  await page.getByText('LIVE ATTEMPT').waitFor()
  await page.locator('.option.chosen').waitFor()
  assert.equal(await page.locator('.option.chosen').innerText(), await page.locator('.option').first().innerText(), 'saved answer is restored after refresh')
  await page.addInitScript(() => {
    const realNow = Date.now.bind(Date)
    window.__examRealNow = realNow
    Date.now = () => realNow() + 60 * 60 * 1000
  })
  await page.reload()
  await page.getByText('LIVE ATTEMPT').waitFor()
  assert.match(await page.locator('.timer').innerText(), /14:\d\d|15:00/, 'refresh recovers the server deadline despite a device clock one hour ahead')
  await page.addInitScript(() => { if (window.__examRealNow) Date.now = window.__examRealNow })
  await page.evaluate(() => { if (window.__examRealNow) Date.now = window.__examRealNow })
  await page.evaluate(() => {
    const realPerformanceNow = performance.now.bind(performance)
    let monotonicNow = realPerformanceNow()
    Object.defineProperty(performance, 'now', { configurable: true, value: () => monotonicNow })
    window.__advanceExamTimer = (milliseconds) => { monotonicNow += milliseconds }
    window.__restoreExamPerformance = () => { Object.defineProperty(performance, 'now', { configurable: true, value: realPerformanceNow }) }
  })
  for (const [minutes, warning] of [[5, /10 minutes remaining/], [5, /5 minutes remaining/], [4, /1 minute remaining/]]) {
    await page.evaluate(ms => window.__advanceExamTimer(ms * 60_000), minutes)
    await page.getByRole('status').filter({ hasText: warning }).waitFor()
  }
  await page.evaluate(() => window.__restoreExamPerformance())
  await page.screenshot({ path: '../docs/screenshots/student-attempt.png', fullPage: true })
  await page.setViewportSize({ width: 390, height: 844 })
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), true, 'student attempt fits a mobile viewport without horizontal overflow')
  await page.setViewportSize({ width: 1440, height: 1000 })
  console.log('PASS: student exam, safe question payload and saved answer restored after browser refresh')
  const submitResponsePromise = page.waitForResponse(response => response.url().endsWith(`/attempts/${attempt.id}/submit`) && response.request().method() === 'POST')
  await page.getByRole('button', { name: 'Submit examination' }).click()
  const submitResponse = await submitResponsePromise
  assert.equal(submitResponse.status(), 200)
  const submission = await submitResponse.json()
  assert.deepEqual(Object.keys(submission).sort(), ['status', 'submitted', 'submittedUtc'], 'student receives confirmation only, without unpublished score or answer data')
  assert.equal(submission.status, 'Submitted')
  assert.equal(submission.submitted, true)
  assert.ok(submission.submittedUtc)
  await page.getByRole('button', { name: 'My results' }).click()
  await page.getByText('No published results available.').waitFor()

  await page.evaluate(() => document.querySelector('.icon-btn')?.click())
  await login(examinerEmail, password)
  const examinerResults = JSON.parse((await apiAs(examinerToken, '/results')).text)
  const evaluatedResult = examinerResults.find(result => result.examId === exam.id && result.studentId === student.id)
  assert.ok(evaluatedResult && 'marks' in evaluatedResult && 'passed' in evaluatedResult, 'evaluation remains stored and available to the owning examiner before student publication')
  const activityLogs = JSON.parse((await apiAs(examinerToken, '/activity')).text)
  assert.ok(activityLogs.some(item => item.examId === exam.id && item.eventType === 'Copy' && item.studentEmail === studentEmail), 'examiner can review recorded student browser activity')
  const activitySummaries = JSON.parse((await apiAs(examinerToken, '/activity/summary')).text)
  const attemptSummary = activitySummaries.find(item => item.examId === exam.id && item.attemptId === attempt.id && item.studentId === student.id)
  assert.ok(attemptSummary, 'examiner summary is grouped by student, exam and attempt')
  assert.deepEqual([attemptSummary.copy, attemptSummary.paste, attemptSummary.totalActivities], [3, 2, 5], 'PostgreSQL summary counts exactly three copies and two pastes')
  assert.deepEqual([attemptSummary.riskScore, attemptSummary.riskCategory, attemptSummary.riskBreakdown.clipboardPoints], [15, 'Low', 15], 'correlated clipboard actions use the documented low-risk score')
  assert.equal((await apiAs(studentToken, '/monitoring/exams')).status, 403, 'students cannot access examiner monitoring APIs')
  assert.equal((await apiAs(examinerToken, `/monitoring/exams/${adminOwnedExam.id}`)).status, 403, 'examiner cannot monitor an administrator-owned examination')
  await page.getByRole('button', { name: 'Activity logs' }).click()
  const activityRow = page.locator('.activity-row').filter({ hasText: normalTitle })
  await activityRow.waitFor()
  assert.deepEqual(await activityRow.locator('b').allTextContents(), ['5', '3', '2', '0', '0', '0', '0'], 'examiner dashboard shows recorded per-attempt event totals')
  assert.match(await activityRow.locator('.risk-badge').innerText(), /15.*Low/)
  const timelineEvents = page.locator('.timeline-event')
  await page.getByText('Student activity timeline').waitFor()
  await page.getByLabel('Student').selectOption({ label: studentEmail })
  await page.getByLabel('Examination').selectOption({ label: normalTitle })
  await page.getByLabel('Attempt').selectOption({ label: attempt.id })
  assert.equal(await timelineEvents.count(), 5, 'student, exam and attempt filters isolate five persisted records')
  await page.getByLabel('Event type').selectOption({ label: 'Copy' })
  assert.equal(await timelineEvents.count(), 3, 'timeline event filter returns three Copy records')
  await page.getByLabel('Event type').selectOption({ label: 'All event types' })
  assert.equal(await timelineEvents.count(), 5)
  await page.setViewportSize({ width: 1800, height: 1000 })
  await page.screenshot({ path: '../docs/screenshots/examiner-activity-counts.png', fullPage: true })
  await page.setViewportSize({ width: 1440, height: 1000 })
  console.log('PASS: PostgreSQL activity summary and examiner dashboard display Copy 3, Paste 2, Total 5 for one attempt')
  await page.getByRole('button', { name: 'Live monitoring' }).click()
  await page.getByText('Live examination monitor').waitFor()
  await page.getByLabel('Examination').selectOption({ label: normalTitle })
  await page.getByText('Connected', { exact: true }).waitFor()
  const liveSnapshot = JSON.parse((await apiAs(examinerToken, `/monitoring/exams/${exam.id}`)).text)
  assert.equal(liveSnapshot.students.find(item => item.studentEmail === studentEmail)?.status, 'Submitted', 'database snapshot reports the completed browser attempt')
  const monitorRow = page.locator('.monitor-row').filter({ hasText: studentEmail })
  await monitorRow.waitFor()
  await page.waitForTimeout(2500)
  await monitorRow.getByText('Submitted', { exact: true }).waitFor()
  await monitorRow.getByText('1/1 · 100%').waitFor()
  await monitorRow.locator('.risk-badge').filter({ hasText: '15' }).waitFor()
  await page.setViewportSize({ width: 1800, height: 1000 })
  await page.screenshot({ path: '../docs/screenshots/examiner-live-monitoring.png', fullPage: true })
  await page.setViewportSize({ width: 1440, height: 1000 })
  console.log('PASS: authorized SignalR examiner monitor displays submitted state, answer progress and server risk score')
  const analyticsExpected = JSON.parse((await apiAs(examinerToken, '/analytics')).text)
  await page.getByRole('button', { name: 'Analytics' }).click()
  await page.getByText('Browser activity distribution').waitFor()
  const activityChart = page.locator('.card').filter({ hasText: 'Browser activity distribution' })
  assert.equal(Number(await activityChart.locator('.metric-bar').filter({ hasText: 'Copy' }).locator('b').innerText()), analyticsExpected.activityDistribution.copy, 'activity chart matches backend Copy count')
  assert.equal(Number(await activityChart.locator('.metric-bar').filter({ hasText: 'Paste' }).locator('b').innerText()), analyticsExpected.activityDistribution.paste, 'activity chart matches backend Paste count')
  await page.getByText(normalTitle).waitFor()
  await page.screenshot({ path: '../docs/screenshots/examiner-analytics.png', fullPage: true })
  console.log('PASS: analytics charts match real role-scoped backend data')
  await page.getByRole('button', { name: 'Exams' }).click()
  const normalRow = page.locator('.exam-row').filter({ hasText: normalTitle })
  await normalRow.getByRole('button', { name: 'Publish results' }).click()
  await normalRow.getByRole('button', { name: 'Hide results' }).waitFor()

  await page.evaluate(() => document.querySelector('.icon-btn')?.click())
  await login(studentEmail, password)
  await page.getByRole('button', { name: 'My results' }).click()
  await page.locator('.tr').filter({ hasText: `Exam #${exam.id}` }).waitFor()
  const visibleStudentResult = JSON.parse((await apiAs(studentToken, '/results')).text).find(result => result.examId === exam.id)
  assert.ok(visibleStudentResult && 'marks' in visibleStudentResult && 'percentage' in visibleStudentResult && 'passed' in visibleStudentResult, 'score details are released only after examiner publication')
  await page.locator('.tr').filter({ hasText: `Exam #${exam.id}` }).getByText(/\d+\/\d+ · \d+\.?\d*%/).waitFor()
  console.log('PASS: manual submission and result hidden until examiner publication')

  const assignedExams = JSON.parse((await apiAs(studentToken, '/student/exams')).text)
  const noDurationAssignment = assignedExams.find(item => item.id === noDurationExam.id)
  assert.ok(noDurationAssignment, 'student is assigned the no-duration exam')
  await page.getByRole('button', { name: 'My exams' }).click()
  const noDurationStartPromise = page.waitForResponse(response => response.url().includes(`/exams/${noDurationExam.id}/start`) && response.request().method() === 'POST')
  await page.locator('.exam-row').filter({ hasText: noDurationTitle }).getByRole('button', { name: 'Start exam' }).click()
  const noDurationStart = await noDurationStartPromise
  assert.equal(noDurationStart.status(), 200, 'student can start exam without individual duration')
  const noDurationAttempt = await noDurationStart.json()
  assert.ok(noDurationAttempt.serverUtc, 'restore/start payload contains a server-time anchor')
  assert.ok(Math.abs(Date.parse(noDurationAttempt.deadlineUtc) - Date.parse(noDurationAssignment.endsUtc)) < 2000, 'late student gets only the remaining fixed exam window when duration is optional')
  await page.getByText('LIVE ATTEMPT').waitFor()
  let interruptOneAnswer = true
  expected503ConsoleErrors = 1
  await page.route('**/api/attempts/*/answers/*', route => interruptOneAnswer
    ? (interruptOneAnswer = false, route.fulfill({ status: 503, contentType: 'application/json', body: '{"error":"temporary connection interruption"}' }))
    : route.continue())
  await page.locator('.option').first().click()
  await page.locator('.notice.warning').filter({ hasText: 'Connection issue' }).waitFor()
  assert.deepEqual(await page.evaluate(id => JSON.parse(localStorage.getItem(`examsphere:pending-answers:${id}`) || '{}'), noDurationAttempt.id), { [String(JSON.parse((await apiAs(studentToken, `/attempts/${noDurationAttempt.id}`)).text).questions[0].id)]: 'A' }, 'failed save is persisted locally until server acknowledges it')
  await page.unroute('**/api/attempts/*/answers/*')
  const retryAnswerPromise = page.waitForResponse(response => response.url().includes(`/attempts/${noDurationAttempt.id}/answers/`) && response.request().method() === 'PUT' && response.status() === 200)
  assert.equal((await retryAnswerPromise).status(), 200, 'queued answer automatically retries after connection returns')
  await page.locator('.notice.warning').filter({ hasText: 'Connection issue' }).waitFor({ state: 'detached' })
  assert.equal(await page.evaluate(id => localStorage.getItem(`examsphere:pending-answers:${id}`), noDurationAttempt.id), null, 'confirmed save clears local pending answer')
  assert.equal(expected503ConsoleErrors, 0, 'the single simulated 503 was observed and handled')
  await page.reload()
  await page.getByText('LIVE ATTEMPT').waitFor()
  assert.equal(await page.locator('.option.chosen').innerText(), await page.locator('.option').first().innerText(), 'automatically recovered answer restores after refresh')
  assert.equal((await apiAs(studentToken, `/attempts/${noDurationAttempt.id}/submit`, 'POST')).status, 200, 'no-duration attempt can be submitted normally')
  await page.evaluate(() => document.querySelector('.icon-btn')?.click())
  await login(examinerEmail, password)

  const shortTitle = `Closing Browser Exam ${suffix}`
  await createExam(shortTitle, null, student.id, examinerToken, 1)
  const shortExam = JSON.parse((await apiAs(examinerToken, '/exams')).text).find(item => item.title === shortTitle)
  await page.evaluate(() => document.querySelector('.icon-btn')?.click())
  await login(studentEmail, password)
  const autoStartPromise = page.waitForResponse(response => response.url().includes(`/exams/${shortExam.id}/start`) && response.request().method() === 'POST')
  await page.locator('.exam-row').filter({ hasText: shortTitle }).getByRole('button', { name: 'Start exam' }).click()
  const autoStarted = await autoStartPromise
  assert.equal(autoStarted.status(), 200, 'student starts one-minute test attempt')
  const scheduledEndAttempt = await autoStarted.json()
  assert.ok(Math.abs(Date.parse(scheduledEndAttempt.deadlineUtc) - Date.parse(shortExam.endsUtc)) < 2000, 'with no individual duration, scheduled end is the attempt deadline')
  const autoAttemptId = scheduledEndAttempt.id
  await page.close()
  await new Promise(resolve => setTimeout(resolve, 70_000))
  const autoResult = await apiAs(examinerToken, '/results')
  assert.equal(autoResult.status, 200)
  assert.ok(JSON.parse(autoResult.text).some(result => result.examId === shortExam.id), 'server finalizes attempt after browser closes')
  const lateAnswer = await apiAs(studentToken, `/attempts/${autoAttemptId}/answers/${question.id}`, 'PUT', { choice: 'A' })
  assert.equal(lateAnswer.status, 409, 'server rejects late answer after automatic finalization')
  const duplicateSubmit = await apiAs(studentToken, `/attempts/${autoAttemptId}/submit`, 'POST')
  assert.equal(duplicateSubmit.status, 409, 'server prevents duplicate submission')

  assert.deepEqual(failures, [], `browser console/network failures: ${failures.join(' | ')}`)
  console.log('PASS: role screens, access controls, MCQ edits, unpublished result privacy, temporary network interruption/automatic retry/refresh recovery, browser-close auto-finalization, late answer and duplicate submit; no browser console or failed-request errors.')
} finally {
  await browser.close().catch(() => {})
}
