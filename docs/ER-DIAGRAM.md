# Database relationships

```mermaid
erDiagram
  AspNetUsers ||--o{ Exams : creates
  AspNetUsers ||--o{ ExamAssignments : receives
  AspNetUsers ||--o{ ExamAttempts : starts
  Subjects ||--o{ Questions : contains
  Subjects ||--o{ Exams : groups
  Exams ||--o{ ExamQuestions : includes
  Questions ||--o{ ExamQuestions : selected
  Exams ||--o{ ExamAssignments : assigns
  Exams ||--o{ ExamAttempts : attempted
  ExamAttempts ||--o{ StudentAnswers : saves
  ExamAttempts ||--o| ExamResults : evaluates
  ExamAttempts ||--o{ ActivityLogs : records
```

| Table | Key fields and constraints |
|---|---|
| AspNetUsers | Identity GUID, email, password hash, active flag, role join tables |
| Subjects | Integer ID, name, description |
| Questions | Subject FK, prompt, four option columns, server-only correct letter, difficulty, marks |
| Exams | Subject FK, UTC window, optional duration, passing marks, publish flags, examiner GUID |
| ExamQuestions | Composite key `(ExamId, QuestionId)` |
| ExamAssignments | Composite key `(ExamId, StudentId)` |
| ExamAttempts | GUID, exam/student FKs, start/deadline/submission UTC timestamps |
| StudentAnswers | Unique `(AttemptId, QuestionId)` index |
| ExamResults | Unique `AttemptId` index, marks, pass flag, publication time |
| ActivityLogs | Exam/student/attempt identifiers, event name, UTC event time |
