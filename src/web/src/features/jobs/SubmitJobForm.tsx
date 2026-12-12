import { useState, type FormEvent } from 'react';
import { useSubmitJob } from './useJobs';

// Reading the clipboard needs a secure context (HTTPS or localhost). Over plain
// http://nas:8080 on the LAN the Paste button is hidden and long-press paste still works.
const canReadClipboard = () =>
  window.isSecureContext && typeof navigator.clipboard?.readText === 'function';

/** Lets a phone share sheet or shortcut open the app as /?url=<link>. */
const initialUrl = () =>
  new URLSearchParams(window.location.search).get('url') ?? '';

export function SubmitJobForm() {
  const [url, setUrl] = useState(initialUrl);
  const submit = useSubmitJob();

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    submit.mutate(url.trim(), { onSuccess: () => setUrl('') });
  };

  const paste = async () => {
    setUrl(await navigator.clipboard.readText());
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-3" noValidate>
      <label htmlFor="video-url" className="block font-medium text-stone-900">
        Video link
      </label>
      <div className="flex gap-2">
        <input
          id="video-url"
          type="url"
          inputMode="url"
          autoComplete="off"
          placeholder="https://youtube.com/shorts/…"
          value={url}
          onChange={(event) => setUrl(event.target.value)}
          aria-invalid={submit.isError}
          aria-describedby={submit.isError ? 'video-url-error' : undefined}
          className="min-w-0 flex-1 rounded-xl border border-stone-300 bg-white px-4 py-3 text-base shadow-sm focus:border-emerald-600 focus:ring-2 focus:ring-emerald-600/30 focus:outline-none"
        />
        {canReadClipboard() && (
          <button
            type="button"
            onClick={() => void paste()}
            className="rounded-xl border border-stone-300 bg-white px-4 py-3 font-medium text-stone-700 active:bg-stone-100"
          >
            Paste
          </button>
        )}
      </div>
      {submit.isError && (
        <p id="video-url-error" role="alert" className="text-sm text-red-700">
          {submit.error.message}
        </p>
      )}
      <button
        type="submit"
        disabled={submit.isPending || url.trim() === ''}
        className="w-full rounded-xl bg-emerald-700 px-4 py-3 text-base font-semibold text-white shadow-sm active:bg-emerald-800 disabled:opacity-50"
      >
        {submit.isPending ? 'Sending…' : 'Get recipe'}
      </button>
    </form>
  );
}
