import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import App from './App';
import type { Job } from './features/jobs/api';

const job = (overrides: Partial<Job> = {}): Job => ({
  id: '1',
  sourceUrl: 'https://www.youtube.com/shorts/abcDEF12345',
  platform: 'YouTube',
  status: 'Queued',
  message: null,
  documentPath: null,
  createdAt: '2026-12-12T10:00:00Z',
  updatedAt: '2026-12-12T10:00:00Z',
  ...overrides,
});

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });

function renderApp() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  return render(
    <QueryClientProvider client={client}>
      <App />
    </QueryClientProvider>,
  );
}

// Tests talk to a fake fetch at the HTTP boundary, so the real components,
// hooks and API client all run.
const fetchMock = vi.fn<typeof fetch>();

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock);
  fetchMock.mockReset();
});

describe('Recipe Extractor', () => {
  it('shows recent jobs with their status', async () => {
    fetchMock.mockResolvedValue(
      json([
        job({
          status: 'Failed',
          message: 'Downloading videos is not implemented yet.',
        }),
      ]),
    );

    renderApp();

    expect(
      screen.getByRole('heading', { level: 1, name: 'Recipe Extractor' }),
    ).toBeInTheDocument();
    expect(await screen.findByText('Failed')).toBeVisible();
    expect(
      screen.getByText('Downloading videos is not implemented yet.'),
    ).toBeVisible();
  });

  it('submits a pasted link and clears the field', async () => {
    fetchMock
      .mockResolvedValueOnce(json([]))
      .mockResolvedValueOnce(json(job(), 202))
      .mockResolvedValue(json([job()]));
    const user = userEvent.setup();
    renderApp();

    await user.type(
      screen.getByLabelText('Video link'),
      'https://youtube.com/shorts/abcDEF12345',
    );
    await user.click(screen.getByRole('button', { name: 'Get recipe' }));

    expect(await screen.findByText('Queued')).toBeVisible();
    expect(screen.getByLabelText('Video link')).toHaveValue('');
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/jobs',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ url: 'https://youtube.com/shorts/abcDEF12345' }),
      }),
    );
  });

  it("shows the server's validation message for unsupported links", async () => {
    fetchMock.mockResolvedValueOnce(json([])).mockResolvedValueOnce(
      json(
        {
          errors: {
            url: [
              'Only YouTube video and Shorts links are supported right now.',
            ],
          },
        },
        400,
      ),
    );
    const user = userEvent.setup();
    renderApp();

    await user.type(
      screen.getByLabelText('Video link'),
      'https://facebook.com/reel/1',
    );
    await user.click(screen.getByRole('button', { name: 'Get recipe' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Only YouTube video and Shorts links are supported right now.',
    );
  });
});
