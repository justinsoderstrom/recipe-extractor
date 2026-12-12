import type { Job, JobStatus } from './api';
import { useJobs } from './useJobs';

const statusStyles: Record<JobStatus, { label: string; className: string }> = {
  Queued: { label: 'Queued', className: 'bg-stone-100 text-stone-700' },
  Running: { label: 'Working…', className: 'bg-amber-100 text-amber-800' },
  Completed: { label: 'Ready', className: 'bg-emerald-100 text-emerald-800' },
  NoRecipeFound: { label: 'No recipe', className: 'bg-sky-100 text-sky-800' },
  Failed: { label: 'Failed', className: 'bg-red-100 text-red-800' },
};

function JobItem({ job }: { job: Job }) {
  const status = statusStyles[job.status];
  return (
    <li className="rounded-2xl border border-stone-200 bg-white p-4">
      <div className="flex items-start justify-between gap-3">
        <a
          href={job.sourceUrl}
          target="_blank"
          rel="noreferrer"
          className="min-w-0 truncate text-sm text-stone-700 underline-offset-2 hover:underline"
        >
          {job.sourceUrl.replace(/^https:\/\/(www\.)?/, '')}
        </a>
        <span
          className={`shrink-0 rounded-full px-2.5 py-0.5 text-xs font-semibold ${status.className}`}
        >
          {status.label}
        </span>
      </div>
      {job.message && (
        <p className="mt-2 text-sm text-stone-600">{job.message}</p>
      )}
      {job.documentPath && (
        <p className="mt-2 text-sm text-stone-600">
          Saved as <span className="font-medium">{job.documentPath}</span>
        </p>
      )}
    </li>
  );
}

export function JobList() {
  const { data: jobs, isPending, isError } = useJobs();

  if (isPending) {
    return <p className="text-stone-500">Loading recent recipes…</p>;
  }
  if (isError) {
    return <p role="alert">Couldn&apos;t load recent recipes.</p>;
  }
  if (jobs.length === 0) {
    return <p className="text-stone-500">Nothing yet. Paste a link above.</p>;
  }
  return (
    <ul className="space-y-3">
      {jobs.map((job) => (
        <JobItem key={job.id} job={job} />
      ))}
    </ul>
  );
}
