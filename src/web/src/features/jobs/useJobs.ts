import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { isActive, listJobs, submitJob } from './api';

const jobsKey = ['jobs'] as const;
const activePollMs = 3000;

/**
 * Recent jobs, polled every few seconds while any job is still in progress.
 * TanStack Query owns the server state (caching, refetching, loading/error flags),
 * so components never juggle fetch calls and useEffect by hand.
 */
export function useJobs() {
  return useQuery({
    queryKey: jobsKey,
    queryFn: listJobs,
    refetchInterval: (query) =>
      query.state.data?.some(isActive) ? activePollMs : false,
  });
}

export function useSubmitJob() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: submitJob,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: jobsKey }),
  });
}
