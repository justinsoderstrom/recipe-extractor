import { JobList } from './features/jobs/JobList';
import { SubmitJobForm } from './features/jobs/SubmitJobForm';

export default function App() {
  return (
    <main className="mx-auto min-h-svh w-full max-w-xl px-4 pt-10 pb-16">
      <h1 className="text-3xl font-semibold tracking-tight text-stone-950">
        Recipe Extractor
      </h1>
      <p className="mt-2 text-stone-600">
        Paste a cooking video link. You&apos;ll get a notification when the
        recipe PDF is ready.
      </p>

      <section aria-label="Submit a video" className="mt-8">
        <SubmitJobForm />
      </section>

      <section aria-labelledby="recent-title" className="mt-10">
        <h2 id="recent-title" className="mb-3 font-semibold text-stone-900">
          Recent
        </h2>
        <JobList />
      </section>
    </main>
  );
}
