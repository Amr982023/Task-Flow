# TaskFlow frontend

React 19 + TypeScript + Vite, Tailwind CSS 4, axios, TanStack Query, React Hook Form, Zustand, React Router.

```bash
cp .env.example .env     # VITE_API_URL=http://localhost:8080
npm install
npm run dev              # http://localhost:5173
npm run build            # type-check + production build into dist/
```

## Structure

```
src/
  api/          axios client (JWT header, 401 handling, Idempotency-Key helper) and one module per resource
  types/        one file per interface / enum, grouped by area (tasks/, projects/, users/, enums/ ...)
  stores/       Zustand: auth session (persisted), toasts
  hooks/        useAction (mutation + toast + cache refresh), useIdempotencyKey, useDebouncedValue
  lib/          labels, formatting, query keys, error helpers, project permissions
  components/   ui/ primitives, layout/ shell, tasks/ and projects/ domain components
  pages/        one file per screen
```

## Ideas worth knowing

- **Concurrency**: every edit sends the `rowVersion` it loaded. A stale one gets `409`, a toast, and the screen reloads.
- **Idempotency**: forms that create things keep one `Idempotency-Key` per attempt (`useIdempotencyKey`), so a double click or a retry creates the record once.
- **Permissions**: `lib/permissions.ts` only hides buttons that would fail; the API enforces every rule.
- **Status colours** carry one meaning: the state of the work. The stacked status bar and the lifecycle strip are the two signature components.
