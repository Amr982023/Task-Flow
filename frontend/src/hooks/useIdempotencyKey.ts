import { useCallback, useState } from 'react'

/**
 * One Idempotency-Key per "submit attempt". The key stays the same while the user retries the same
 * request (double click, slow network, "try again" after an error), so the server creates it once.
 * Call renew() after a successful save so the next record gets a new key.
 */
export function useIdempotencyKey(): [string, () => void] {
  const [key, setKey] = useState(() => crypto.randomUUID())
  const renew = useCallback(() => setKey(crypto.randomUUID()), [])
  return [key, renew]
}
