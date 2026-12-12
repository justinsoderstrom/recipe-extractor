// Typed client for the Ingestion module's /api/jobs endpoints.
// These types mirror JobResponse in src/modules/Ingestion/Endpoints/JobEndpoints.cs.

export type JobStatus =
  'Queued' | 'Running' | 'Completed' | 'NoRecipeFound' | 'Failed';

export interface Job {
  id: string;
  sourceUrl: string;
  platform: string;
  status: JobStatus;
  message: string | null;
  documentPath: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Thrown for a 400 response so the form can show the server's message. */
export class ValidationError extends Error {}

interface ValidationProblem {
  errors?: Record<string, string[]>;
}

export const isActive = (job: Job) =>
  job.status === 'Queued' || job.status === 'Running';

export async function listJobs(): Promise<Job[]> {
  const response = await fetch('/api/jobs');
  if (!response.ok) {
    throw new Error(`Could not load jobs (HTTP ${response.status}).`);
  }
  return (await response.json()) as Job[];
}

export async function submitJob(url: string): Promise<Job> {
  const response = await fetch('/api/jobs', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ url }),
  });

  if (response.status === 400) {
    const problem = (await response.json()) as ValidationProblem;
    throw new ValidationError(
      problem.errors?.url?.[0] ?? 'That link could not be used.',
    );
  }
  if (!response.ok) {
    throw new Error(`Could not submit the link (HTTP ${response.status}).`);
  }
  return (await response.json()) as Job;
}
