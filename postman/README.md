# TaskFlow - Postman collection

This folder is **outside the solution on purpose**: it holds the API experiments, not code that ships.

## Files

| File | What it is |
|---|---|
| `TaskFlow.postman_collection.json` | Every endpoint, grouped by feature, with example bodies |
| `TaskFlow.local.postman_environment.json` | `baseUrl` + the seeded admin login for the Docker setup |

## How to use it

1. Start the system: `docker compose up --build` (API on `http://localhost:8080`).
2. In Postman: **Import** both files, select the environment *TaskFlow - local Docker*.
3. Run **Auth > Login (admin)**. Its test script stores the JWT in `{{token}}`; every other request sends it automatically.
4. Follow the natural flow: create a user -> create a project (with that user as Project Manager) -> add members -> create tasks -> run the workflow requests.

Scripts keep `{{userId}}`, `{{projectId}}`, `{{taskId}}` and `{{rowVersion}}` up to date after the create/get requests.
To act as another role (Team Leader, Employee), log in as that user: the token variable is replaced.

## Things worth trying

- **Idempotency** - *Tasks > Create task* sends an `Idempotency-Key: {{$guid}}`. Disable the dynamic GUID, paste a fixed value and send the request twice:
  the second answer is the stored one and carries `Idempotency-Replayed: true`; only one task exists.
  Change the body and reuse the key to get `422`.
- **Optimistic concurrency** - read a task (*Get task*, it stores `{{rowVersion}}`), change it from another session, then send *Update task* with the old `rowVersion`: you get `409` instead of overwriting.
- **Two reviewers at once** - open two Team Leader sessions and approve the same submitted task: one wins (`200`), the other gets `409`.
- **Finish-to-start** - add a dependency, then try *Start* on the dependent task before the predecessor is completed (`409`).

## Error format

Every error is an RFC 7807 problem document with a stable `code` you can switch on:

```json
{ "status": 409, "title": "Task.DependenciesNotFinished", "detail": "...", "code": "Task.DependenciesNotFinished", "traceId": "..." }
```
