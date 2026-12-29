export class ApiError extends Error {
  constructor(
    public status: number,
    public code: string,
    message: string,
    public current?: unknown,
  ) {
    super(message);
  }

  static async from(response: Response): Promise<ApiError> {
    const body = await response.json().catch(() => ({}));
    const fallback =
      response.status === 429 ? "Muitas tentativas. Aguarde um minuto." : response.statusText;

    return new ApiError(
      response.status,
      body.code ?? "unknown",
      body.message ?? fallback,
      body.current,
    );
  }
}
