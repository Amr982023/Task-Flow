# Demo accounts

Live app: **https://taskflow-98.vercel.app**

The database is seeded so the board, the project overview and the review flow have real data in every state. Sign in with any account below and click around.

## Admin

| Email | Password | What it can do |
| --- | --- | --- |
| admin@taskflow.local | Admin@12345 | Everything except approving a task: users, projects, members, reports, activity |

## Users

All of these use the password **Seed@12345**.

| Name | Email | Project | Role in project |
| --- | --- | --- | --- |
| Omar Hassan | omar.hassan@taskflow.local | Website Redesign | Project Manager |
| Nour Adel | nour.adel@taskflow.local | Website Redesign | Team Leader |
| Youssef Kamal | youssef.kamal@taskflow.local | Website Redesign | Employee |
| Salma Fathy | salma.fathy@taskflow.local | Website Redesign | Employee |
| Karim Mostafa | karim.mostafa@taskflow.local | Mobile App v2 Launch | Project Manager |
| Hana Samir | hana.samir@taskflow.local | Mobile App v2 Launch | Team Leader |
| Ahmed Zaki | ahmed.zaki@taskflow.local | Mobile App v2 Launch | Employee |
| Mona Ibrahim | mona.ibrahim@taskflow.local | Mobile App v2 Launch | Employee |

## What to look at

- **The board** — two active projects, 16 tasks spread across Created, Assigned, In progress, Under review and Completed, with priorities, due dates, assignees, dependencies and discussion.
- **The review gate** — sign in as `nour.adel@taskflow.local` (Team Leader) and open the Under review column. Only a Team Leader can approve, and approving completes the task in the same step. The admin cannot approve.
- **The employee flow** — sign in as `youssef.kamal@taskflow.local` and start or submit one of their tasks, then approve it as Nour.
- **The project overview** — KPI tiles, the lifecycle strip, needs-a-decision, per-person load and the priority breakdown.

## Notes

- Phone numbers are placeholders (`0000000000x`), not real numbers.
- This is seeded demo data. Deactivate the accounts from the Users page before putting real users in.
